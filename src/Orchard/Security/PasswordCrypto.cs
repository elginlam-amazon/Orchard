using System;
using System.Security.Cryptography;

namespace Orchard.Security
{
    /// <summary>
    /// PBKDF2 password hashing, compatible with the hashes produced by System.Web.Helpers.Crypto
    /// (RFC 2898 with HMAC-SHA1, 1000 iterations, 128 bit salt, 256 bit subkey, format: 0x00 | salt | subkey).
    /// </summary>
    public static class PasswordCrypto
    {
        private const int Pbkdf2IterationCount = 1000;
        private const int Pbkdf2SubkeyLength = 256 / 8;
        private const int SaltSize = 128 / 8;

        public static string HashPassword(string password)
        {
            if (password == null)
                throw new ArgumentNullException(nameof(password));

            var salt = new byte[SaltSize];
            using (var randomNumberGenerator = RandomNumberGenerator.Create())
            {
                randomNumberGenerator.GetBytes(salt);
            }

            var subkey = DeriveSubkey(password, salt);

            var outputBytes = new byte[1 + SaltSize + Pbkdf2SubkeyLength];
            Buffer.BlockCopy(salt, 0, outputBytes, 1, SaltSize);
            Buffer.BlockCopy(subkey, 0, outputBytes, 1 + SaltSize, Pbkdf2SubkeyLength);
            return Convert.ToBase64String(outputBytes);
        }

        public static bool VerifyHashedPassword(string hashedPassword, string password)
        {
            if (hashedPassword == null)
                throw new ArgumentNullException(nameof(hashedPassword));
            if (password == null)
                throw new ArgumentNullException(nameof(password));

            byte[] hashedPasswordBytes;
            try
            {
                hashedPasswordBytes = Convert.FromBase64String(hashedPassword);
            }
            catch (FormatException)
            {
                return false;
            }

            // Wrong length or version header.
            if (hashedPasswordBytes.Length != (1 + SaltSize + Pbkdf2SubkeyLength) || hashedPasswordBytes[0] != 0x00)
                return false;

            var salt = new byte[SaltSize];
            Buffer.BlockCopy(hashedPasswordBytes, 1, salt, 0, SaltSize);
            var storedSubkey = new byte[Pbkdf2SubkeyLength];
            Buffer.BlockCopy(hashedPasswordBytes, 1 + SaltSize, storedSubkey, 0, Pbkdf2SubkeyLength);

            var generatedSubkey = DeriveSubkey(password, salt);
            return CryptographicOperations.FixedTimeEquals(storedSubkey, generatedSubkey);
        }

        private static byte[] DeriveSubkey(string password, byte[] salt)
        {
#if NETSTANDARD2_0
#pragma warning disable CA5379 // The SHA1 based derivation is required to verify the existing hashes.
            using (var deriveBytes = new Rfc2898DeriveBytes(password, salt, Pbkdf2IterationCount))
            {
                return deriveBytes.GetBytes(Pbkdf2SubkeyLength);
            }
#pragma warning restore CA5379
#else
            // The SHA1 based derivation is required to verify the existing hashes.
            return Rfc2898DeriveBytes.Pbkdf2(password, salt, Pbkdf2IterationCount, HashAlgorithmName.SHA1, Pbkdf2SubkeyLength);
#endif
        }
    }
}
