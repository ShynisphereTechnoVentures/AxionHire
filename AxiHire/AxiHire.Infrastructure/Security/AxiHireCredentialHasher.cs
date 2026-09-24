using System.Security.Cryptography;
using System.Text;

namespace AxiHire.Infrastructure.Security;

public static class AxiHireCredentialHasher
{
    private const int Iterations = 600_000;
    private const string Prefix = "pbkdf2-sha256$";

    public static (string Hash, string Salt) HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(32);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
        return (Prefix + Iterations + "$" + Convert.ToBase64String(hash), Convert.ToBase64String(salt));
    }

    public static bool NeedsRehash(string storedHash) => !storedHash.StartsWith(Prefix + Iterations + "$", StringComparison.Ordinal);

    public static bool VerifyPassword(string password, string storedHash, string storedSalt)
    {
        if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(storedHash) ||
            string.IsNullOrWhiteSpace(storedSalt)) return false;
        try
        {
            var salt = Convert.FromBase64String(storedSalt);
            if (salt.Length != 32) return false;
            byte[] computed;
            byte[] expected;
            if (storedHash.StartsWith(Prefix, StringComparison.Ordinal))
            {
                var parts = storedHash.Split('$');
                if (parts.Length != 3 || !int.TryParse(parts[1], out var iterations) ||
                    iterations < 100_000 || iterations > 2_000_000) return false;
                expected = Convert.FromBase64String(parts[2]);
                computed = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, 32);
            }
            else
            {
                // Existing credentials are upgraded only after successful password verification.
                expected = Convert.FromBase64String(storedHash);
                computed = SHA256.HashData(salt.Concat(Encoding.UTF8.GetBytes(password)).ToArray());
            }
            return expected.Length == 32 && CryptographicOperations.FixedTimeEquals(computed, expected);
        }
        catch (FormatException) { return false; }
    }

    public static void SetPassword(AxiHire.Domain.Entities.AxiHireUserCredential credential, string password)
    {
        (credential.PasswordHash, credential.PasswordSalt) = HashPassword(password);
    }
}