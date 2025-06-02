using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace IQStorm.Server.Services
{
    public static class PasswordUtils
    {
        public static string GenerateSalt()
        {
            var bytes = new byte[16];
            RandomNumberGenerator.Fill(bytes);
            return Convert.ToHexString(bytes);
        }

        public static string HashPassword(string password, string salt)
        {
            using var sha256 = SHA256.Create();
            var combined = Encoding.UTF8.GetBytes(password + salt);
            var hash = sha256.ComputeHash(combined);
            return Convert.ToHexString(hash);
        }

        public static bool VerifyPassword(string password, string salt, string expectedHash)
        {
            return HashPassword(password, salt) == expectedHash;
        }
    }
}
