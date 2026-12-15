using System.Security.Cryptography;

namespace Betty.Wallet.Infrastructure;

/// <summary>Keeps the signing key out of the repository: it is generated on first run and reused afterwards.</summary>
public static class SigningKeyFile
{
    public static byte[] LoadOrCreate(string path)
    {
        if (!File.Exists(path))
        {
            Create(path);
        }

        return File.ReadAllBytes(path);
    }

    private static void Create(string path)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(path))!;
        Directory.CreateDirectory(directory);

        // Written aside and then moved, so no other process can ever read a half-written key.
        var temporary = Path.Combine(directory, Path.GetRandomFileName());
        File.WriteAllBytes(temporary, RandomNumberGenerator.GetBytes(HmacAccountSigner.KeySize));
        try
        {
            File.Move(temporary, path, overwrite: false);
        }
        catch (IOException) when (File.Exists(path))
        {
            // Another instance created the key first; theirs wins.
            File.Delete(temporary);
        }
    }
}
