# Betty Wallet

A console application that mimics a player wallet: deposits, withdrawals and a simple slot game.

## Run

Requires the .NET 10 SDK.

```
dotnet run --project src/Betty.Wallet.ConsoleApp
```

Enter a username (it is created with a $0.00 balance the first time). Then pick an action with the arrow keys, or
just start typing the command, as in the assignment's example. Choosing an action that needs an amount leaves the
cursor ready to type it; Esc goes back to the menu. With redirected input there is no menu, only typed commands.

| Command | What it does |
|---|---|
| `deposit <amount>` | Adds funds |
| `withdraw <amount>` | Takes funds out |
| `bet <amount>` | Plays one round |
| `balance` | Shows the balance |
| `history` | Shows the last 10 movements |
| `logout` | Goes back to the username prompt |
| `exit` | Leaves the application |

## Test

```
bash scripts/check.sh
git config core.hooksPath .githooks   # once per clone: runs the same check before every commit
```

The check fails if a test fails or line coverage drops below 80%. CI runs the same script.

## Structure

```
Domain          money, usernames, game rules. No dependencies.
Application     wallet use cases and the storage contract.
Infrastructure  SQLite, balance signing, random numbers.
ConsoleApp      commands, the input loop and the composition root.
```

Dependencies point inwards. Each command is its own class, so adding one does not change the loop. Logging wraps the
wallet service as a decorator, so the business rules do not know about it.

## Game rules and the RTP

| Share of rounds | Win |
|---|---|
| 50% | nothing |
| 40% | between x1 and x2 the bet, both included |
| 10% | more than x2, up to x10 |

**With these numbers the return to player is about 120%**: 0.4 × 1.5 + 0.1 × 6 = 1.2. The house loses 20 cents per
dollar wagered, so a real product would need a different pay table. The assignment only says "up to x2"; the floor of
x1 was chosen to match its example output (a $10 bet winning $11.90). Weights, multipliers and bet limits live in
`appsettings.json`, so changing the pay table needs no code change. A test simulates one million rounds and checks
both the 50/40/10 split and the RTP.

## Decisions

- **Money is a whole number of cents.** No floating point, and SQLite has no decimal type. Wins are drawn directly in
  cents, so there is no rounding step.
- **Bets are whole dollars** from $1 to $10. Deposits and withdrawals accept cents, because wins produce them.
- **Each round is independent**, like a real slot: the shares hold in the long run, not in every ten bets.
- **A round is atomic.** Stake, win and new balance are saved in one transaction, or nothing is.
- **Concurrency is optimistic.** Every write checks the account version, so two sessions of the same player cannot both
  spend the same balance. The loser is told to try again.
- **Tampering is detected.** The balance is signed with HMAC-SHA256 and must match the sum of the movements. If either
  check fails the wallet is locked.
- **No password.** The assignment has no authentication; the username only selects a wallet.
- **Synchronous code.** It is a single-user console over a local file, and the SQLite provider has no real async I/O.

## Limitations

The database, the signing key and the application all sit on the player's machine. The signature stops casual edits,
not someone who reads the key, and it cannot detect an old copy of the database being restored. In production the
wallet would live on a server the player cannot touch, with authentication, an idempotency key per request (so a
retried bet is not charged twice), an append-only ledger and responsible-gaming limits.

## Pending

Things deliberately left out, and what would trigger doing them.

- **Pay table with a real house edge.** The current table returns about 120% to the player (see the RTP section), which
  follows the assignment's wording and example but would lose money in production. A real game needs lower
  multipliers or different weights, tuned to a target RTP below 100%. It is only a change in `appsettings.json`, and
  the million-round test would be updated to the new target.
- **Entity Framework Core instead of raw SQL.** The storage uses `Microsoft.Data.Sqlite` and hand-written SQL because
  the schema is two tables, the transaction and the version check need exact control, and EF would add migrations and a
  `DbContext` for very little. If the schema or the number of queries grows, EF Core becomes worth it: the change is
  limited to `SqliteWalletStore`, since the rest of the application only knows `IWalletStore`, and the version check
  would become a concurrency token.
- **A more robust concurrency mechanism.** Today two sessions of the same player are handled with optimistic
  concurrency: each write checks the account version and the loser is told to retry. That is enough for this scope,
  but if the project grows a sturdier mechanism could be worked on.

## Files at run time

Next to the built binaries: `data/wallet.db`, `data/signing.key` (generated on first run) and `logs/`.
Deleting the key locks the existing wallets.
