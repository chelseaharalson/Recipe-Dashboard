using System;
using System.Configuration;
using System.IO;
using System.Runtime.Caching;
using System.Security.Cryptography;
using System.Threading;

namespace RecipeDashboard.Services
{
    // Checks the single dashboard login. The username and password hash live in a file outside
    // the website and outside git, set by the "LoginFile" app setting. The file is one line:
    //     username:iterations:base64 salt:base64 PBKDF2-SHA1 hash
    public class LoginService
    {
        private const int MaxFailures = 10;
        private static readonly TimeSpan LockoutPeriod = TimeSpan.FromMinutes(15);

        // One password check at a time, so a flood of guesses cannot use up the server's CPU.
        private static readonly SemaphoreSlim CheckGate = new SemaphoreSlim(1, 1);

        public bool IsLockedOut(string clientAddress)
        {
            var failures = MemoryCache.Default.Get(CacheKey(clientAddress)) as FailureCount;
            return failures != null && Volatile.Read(ref failures.Count) >= MaxFailures;
        }

        public bool CheckLogin(string username, string password, string clientAddress)
        {
            if (!CheckGate.Wait(TimeSpan.FromSeconds(10)))
            {
                return false;
            }

            try
            {
                if (IsLockedOut(clientAddress))
                {
                    return false;
                }

                if (Matches(username, password))
                {
                    MemoryCache.Default.Remove(CacheKey(clientAddress));
                    return true;
                }

                RecordFailure(clientAddress);
                return false;
            }
            finally
            {
                CheckGate.Release();
            }
        }

        private static bool Matches(string username, string password)
        {
            var parts = File.ReadAllText(ConfigurationManager.AppSettings["LoginFile"]).Trim().Split(':');
            if (parts.Length != 4)
            {
                throw new InvalidOperationException("The login file is not in the expected format.");
            }

            var salt = Convert.FromBase64String(parts[2]);
            var expected = Convert.FromBase64String(parts[3]);
            byte[] actual;
            using (var pbkdf2 = new Rfc2898DeriveBytes(password ?? "", salt, int.Parse(parts[1])))
            {
                actual = pbkdf2.GetBytes(expected.Length);
            }

            // Compare every byte, so timing does not reveal how much of the hash matched.
            var difference = 0;
            for (var i = 0; i < expected.Length; i++)
            {
                difference |= expected[i] ^ actual[i];
            }

            var usernameMatches = string.Equals(username, parts[0], StringComparison.OrdinalIgnoreCase);
            return expected.Length > 0 && difference == 0 && usernameMatches;
        }

        private static void RecordFailure(string clientAddress)
        {
            var fresh = new FailureCount();
            var existing = MemoryCache.Default.AddOrGetExisting(
                CacheKey(clientAddress), fresh, DateTimeOffset.UtcNow.Add(LockoutPeriod)) as FailureCount;
            Interlocked.Increment(ref (existing ?? fresh).Count);
        }

        private static string CacheKey(string clientAddress)
        {
            return "login-failures:" + clientAddress;
        }

        private class FailureCount
        {
            public int Count;
        }
    }
}
