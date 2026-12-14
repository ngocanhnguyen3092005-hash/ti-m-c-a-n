using System.Security.Cryptography;

namespace EnBubbleTea.Services
{
    internal static class PasswordVerifier
    {
        public static byte[] NewSalt()
        {
            var salt = new byte[16];
            using (var random = RandomNumberGenerator.Create())
                random.GetBytes(salt);
            return salt;
        }

        public static byte[] Hash(string password, byte[] salt)
        {
            using (var derivation = new Rfc2898DeriveBytes(password, salt, 100000, HashAlgorithmName.SHA256))
                return derivation.GetBytes(32);
        }

        public static bool Matches(string password, byte[] salt, byte[] expected)
        {
            if (salt == null || salt.Length != 16 || expected == null || expected.Length != 32)
                return false;

            var actual = Hash(password, salt);
            int difference = 0;
            for (int i = 0; i < expected.Length; i++)
                difference |= expected[i] ^ actual[i];
            return difference == 0;
        }
    }
}
