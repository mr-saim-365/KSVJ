using System;
using System.Configuration;
using System.Security.Cryptography;
using System.Text;

// Password storage.
//   Old format : XOR 13 of the password (cls_Database.Encrypt) - reversible, anyone who can read
//                the table can read every password.
//   New format : "$KSVJ1$<iterations>$<salt>$<hash>"  (PBKDF2-HMAC-SHA256, random salt per password).
//
// Rollout is safe in both directions:
//   - Verify() understands BOTH formats, so login works whatever is stored.
//   - New hashes are only WRITTEN when Web.config has  <add key="PasswordHashing" value="1" />.
//     With it off (the default) the application stores passwords exactly as before.
//   - When it is on, an old-format password is upgraded to the new format the next time its owner
//     logs in successfully. Turning it off later does not lock anyone out.
public static class PasswordHasher
{
    private const string Prefix = "$KSVJ1$";
    private const int Iterations = 100000;
    private const int SaltBytes = 16;
    private const int HashBytes = 32;

    public static bool Enabled
    {
        get { return ConfigurationManager.AppSettings["PasswordHashing"] == "1"; }
    }

    public static bool IsHashed(string stored)
    {
        return stored != null && stored.StartsWith(Prefix, StringComparison.Ordinal);
    }

    public static string Hash(string password)
    {
        byte[] salt = new byte[SaltBytes];

        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(salt);
        }

        byte[] hash = Derive(password ?? "", salt, Iterations);

        return Prefix + Iterations + "$" + Convert.ToBase64String(salt) + "$" + Convert.ToBase64String(hash);
    }

    // What to put in the database for a new / changed password
    public static string ForStorage(string password)
    {
        return Enabled ? Hash(password) : cls_Database.Encrypt(password);
    }

    // True when the typed password matches the stored value (either format)
    public static bool Verify(string password, string stored)
    {
        if (string.IsNullOrEmpty(stored) || password == null)
            return false;

        if (!IsHashed(stored))
        {
            // Old format. The database compared this case-insensitively, so keep doing that
            // until the password has been upgraded.
            return string.Equals(cls_Database.Encrypt(password), stored, StringComparison.OrdinalIgnoreCase);
        }

        try
        {
            string[] parts = stored.Split('$');   // "", "KSVJ1", iterations, salt, hash

            if (parts.Length != 5)
                return false;

            int iterations = int.Parse(parts[2]);
            byte[] salt = Convert.FromBase64String(parts[3]);
            byte[] expected = Convert.FromBase64String(parts[4]);
            byte[] actual = Derive(password, salt, iterations);

            return SlowEquals(expected, actual);
        }
        catch
        {
            return false;
        }
    }

    private static byte[] Derive(string password, byte[] salt, int iterations)
    {
        using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
        {
            return pbkdf2.GetBytes(HashBytes);
        }
    }

    // constant-time comparison
    private static bool SlowEquals(byte[] a, byte[] b)
    {
        if (a == null || b == null || a.Length != b.Length)
            return false;

        int diff = 0;

        for (int i = 0; i < a.Length; i++)
            diff |= a[i] ^ b[i];

        return diff == 0;
    }
}
