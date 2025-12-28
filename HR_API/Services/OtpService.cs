using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace HR_API.Services
{
    public class OtpService
    {
        private static readonly ConcurrentDictionary<string, (string Otp, DateTime Expiry)> _otpStore = new();

        // OTP valid for 5 minutes
        private static readonly TimeSpan OtpValidity = TimeSpan.FromMinutes(5);

        public string GenerateOtp(string email)
        {
            var bytes = new byte[4];
            RandomNumberGenerator.Fill(bytes);
            uint value = BitConverter.ToUInt32(bytes, 0) % 900000u + 100000u;
            var otp = value.ToString("D6");
            var expiry = DateTime.UtcNow.Add(OtpValidity);
            _otpStore[email] = (otp, expiry);
            return otp;
        }

        public bool ValidateOtp(string email, string otp)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(otp))
                return false;

            if (_otpStore.TryGetValue(email, out var entry))
            {
                if (entry.Expiry < DateTime.UtcNow)
                {
                    _otpStore.TryRemove(email, out _);
                    return false;
                }

                if (entry.Otp == otp)
                {
                    _otpStore.TryRemove(email, out _); // one-time use
                    return true;
                }
            }

            return false;
        }
    }
}

