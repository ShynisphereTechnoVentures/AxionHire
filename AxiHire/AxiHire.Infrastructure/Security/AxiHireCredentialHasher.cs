using System.Security.Cryptography;
using System.Text;

namespace AxiHire.Infrastructure.Security;

public static class AxiHireCredentialHasher
{
    /// <summary>
    /// Hashes password for AxiHireCredentialHasher.
    /// </summary>
    public static (string Hash, string Salt) HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(32);
        return (HashPassword(password, salt), Convert.ToBase64String(salt));
    }

    /// <summary>
    /// Verifies password for AxiHireCredentialHasher.
    /// </summary>
    public static bool VerifyPassword(string password, string storedHash, string storedSalt)
    {
        if (string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(storedHash) ||
            string.IsNullOrWhiteSpace(storedSalt))
        {
            return false;
        }

        var salt = Convert.FromBase64String(storedSalt);
        var computedHash = HashPassword(password, salt);
        var computedBytes = Convert.FromBase64String(computedHash);
        var storedBytes = Convert.FromBase64String(storedHash);

        return computedBytes.Length == storedBytes.Length &&
            CryptographicOperations.FixedTimeEquals(computedBytes, storedBytes);
    }

    /// <summary>
    /// Sets password for AxiHireCredentialHasher.
    /// </summary>
    public static void SetPassword(
        AxiHire.Domain.Entities.AxiHireUserCredential credential,
        string password)
    {
        var (hash, salt) = HashPassword(password);
        credential.PasswordHash = hash;
        credential.PasswordSalt = salt;
    }

    /// <summary>
    /// Hashes password for AxiHireCredentialHasher.
    /// </summary>
    private static string HashPassword(string password, byte[] salt)
    {
        var passwordBytes = Encoding.UTF8.GetBytes(password);
        var input = new byte[salt.Length + passwordBytes.Length];

        Buffer.BlockCopy(salt, 0, input, 0, salt.Length);
        Buffer.BlockCopy(passwordBytes, 0, input, salt.Length, passwordBytes.Length);

        return Convert.ToBase64String(SHA256.HashData(input));
    }
}
