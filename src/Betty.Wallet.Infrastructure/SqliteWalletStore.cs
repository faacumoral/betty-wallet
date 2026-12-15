using Betty.Wallet.Application;
using Betty.Wallet.Domain.Common;
using Betty.Wallet.Domain.Players;
using Microsoft.Data.Sqlite;

namespace Betty.Wallet.Infrastructure;

/// <summary>
/// SQLite storage. Money is stored as integer cents. Writes use optimistic concurrency on the player's version,
/// and every read checks that the balance is signed and matches the sum of its movements.
/// </summary>
public sealed class SqliteWalletStore : IWalletStore
{
    private const string Schema = """
        CREATE TABLE IF NOT EXISTS players (
            id        INTEGER PRIMARY KEY AUTOINCREMENT,
            username  TEXT    NOT NULL UNIQUE,
            balance   INTEGER NOT NULL CHECK (balance >= 0),
            version   INTEGER NOT NULL,
            signature BLOB    NOT NULL
        );
        CREATE TABLE IF NOT EXISTS transactions (
            id            INTEGER PRIMARY KEY AUTOINCREMENT,
            player_id     INTEGER NOT NULL REFERENCES players (id),
            type          INTEGER NOT NULL,
            amount        INTEGER NOT NULL CHECK (amount > 0),
            balance_after INTEGER NOT NULL,
            created_at    TEXT    NOT NULL
        );
        CREATE INDEX IF NOT EXISTS ix_transactions_player ON transactions (player_id, id);
        """;

    private readonly string _connectionString;
    private readonly IAccountSigner _signer;
    private readonly TimeProvider _clock;

    public SqliteWalletStore(string databasePath, IAccountSigner signer, TimeProvider clock)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(databasePath))!);
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            ForeignKeys = true,
            Pooling = false,
        }.ToString();
        _signer = signer;
        _clock = clock;

        using var connection = Open();
        using var command = Command(connection, null, Schema);
        command.ExecuteNonQuery();
    }

    public Result<Account> GetOrCreate(Username username)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();

        var existing = Find(connection, transaction, username);
        if (existing is not null)
        {
            return existing;
        }

        var created = Insert(connection, transaction, username);
        transaction.Commit();
        return created;
    }

    public Result<Account> Commit(Account account, IReadOnlyList<NewTransaction> transactions)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();

        var balance = account.Balance;
        var createdAt = _clock.GetUtcNow().ToString("O");
        foreach (var movement in transactions)
        {
            balance += movement.SignedAmount;
            using var insert = Command(connection, transaction, """
                INSERT INTO transactions (player_id, type, amount, balance_after, created_at)
                VALUES ($player, $type, $amount, $balance, $createdAt)
                """,
                ("$player", account.PlayerId), ("$type", (int)movement.Type), ("$amount", movement.Amount.Cents),
                ("$balance", balance.Cents), ("$createdAt", createdAt));
            insert.ExecuteNonQuery();
        }

        var updated = account with { Balance = balance, Version = account.Version + 1 };
        using var update = Command(connection, transaction, """
            UPDATE players SET balance = $balance, version = $newVersion, signature = $signature
            WHERE id = $id AND version = $version
            """,
            ("$balance", updated.Balance.Cents), ("$newVersion", updated.Version),
            ("$signature", _signer.Sign(updated)), ("$id", account.PlayerId), ("$version", account.Version));

        if (update.ExecuteNonQuery() != 1)
        {
            // Disposing the transaction rolls back the movements inserted above.
            return new Error(ErrorCode.ConcurrentModification,
                "Your wallet changed in another session. Nothing was charged, please try again.");
        }

        transaction.Commit();
        return updated;
    }

    public IReadOnlyList<Transaction> GetHistory(long playerId, int count)
    {
        using var connection = Open();
        using var command = Command(connection, null, """
            SELECT type, amount, balance_after, created_at FROM transactions
            WHERE player_id = $player ORDER BY id DESC LIMIT $count
            """,
            ("$player", playerId), ("$count", count));

        using var reader = command.ExecuteReader();
        var history = new List<Transaction>();
        while (reader.Read())
        {
            history.Add(new Transaction(
                (TransactionType)reader.GetInt32(0),
                new Money(reader.GetInt64(1)),
                new Money(reader.GetInt64(2)),
                reader.GetDateTimeOffset(3)));
        }

        return history;
    }

    private Result<Account> Found(Account account, byte[] signature, long ledgerCents) =>
        _signer.Verify(account, signature) && account.Balance.Cents == ledgerCents
            ? account
            : new Error(ErrorCode.IntegrityViolation,
                "This wallet failed its integrity check and is locked. Please contact support.");

    private Result<Account>? Find(SqliteConnection connection, SqliteTransaction transaction, Username username)
    {
        using var command = Command(connection, transaction, """
            SELECT p.id, p.balance, p.version, p.signature,
                   (SELECT COALESCE(SUM(CASE WHEN t.type IN ($deposit, $win) THEN t.amount ELSE -t.amount END), 0)
                    FROM transactions t WHERE t.player_id = p.id)
            FROM players p WHERE p.username = $username
            """,
            ("$username", username.Value), ("$deposit", (int)TransactionType.Deposit),
            ("$win", (int)TransactionType.Win));

        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        var account = new Account(reader.GetInt64(0), username, new Money(reader.GetInt64(1)), reader.GetInt64(2));
        return Found(account, reader.GetFieldValue<byte[]>(3), reader.GetInt64(4));
    }

    private Account Insert(SqliteConnection connection, SqliteTransaction transaction, Username username)
    {
        using var insert = Command(connection, transaction, """
            INSERT INTO players (username, balance, version, signature) VALUES ($username, 0, 0, x'')
            RETURNING id
            """,
            ("$username", username.Value));
        var account = new Account((long)insert.ExecuteScalar()!, username, Money.Zero, 0);

        // The signature covers the id, which only exists after the insert.
        using var sign = Command(connection, transaction, "UPDATE players SET signature = $signature WHERE id = $id",
            ("$signature", _signer.Sign(account)), ("$id", account.PlayerId));
        sign.ExecuteNonQuery();

        return account;
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }

    private static SqliteCommand Command(
        SqliteConnection connection,
        SqliteTransaction? transaction,
        string sql,
        params (string Name, object Value)[] parameters)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return command;
    }
}
