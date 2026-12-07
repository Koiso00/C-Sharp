using System.Net.Mail;
using System.Text.RegularExpressions;

namespace ComputerStore.Services
{
    internal static class ValidationHelper
    {
        public const int MinPasswordLength = 5;
        private static readonly Regex PhoneRegex = new(@"^0\d{8,10}$", RegexOptions.Compiled);

        public static string NormalizePhone(string? phone)
        {
            if (string.IsNullOrWhiteSpace(phone)) return string.Empty;
            return Regex.Replace(phone.Trim(), @"[\s\.\-]+", "");
        }

        public static bool IsValidPhone(string? phone)
        {
            var normalized = NormalizePhone(phone);
            return PhoneRegex.IsMatch(normalized);
        }

        public static bool IsValidEmail(string? email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;
            var trimmed = email.Trim();
            try
            {
                var addr = new MailAddress(trimmed);
                return addr.Address == trimmed && trimmed.Contains('.');
            }
            catch
            {
                return false;
            }
        }

        public static bool IsValidRole(string? role)
        {
            return role == "Admin" || role == "KhachHang";
        }

        public static bool IsValidPaymentMethod(string? method)
        {
            return method == "TienMat" || method == "ChuyenKhoan" || method == "The" || method == "COD";
        }

        public static bool TryParseCodeId(string? keyword, string prefix, out int id)
        {
            id = 0;
            if (string.IsNullOrWhiteSpace(keyword)) return false;
            var clean = keyword.Trim().ToUpperInvariant();
            if (clean.StartsWith("#" + prefix))
                clean = clean.Substring(prefix.Length + 1);
            else if (clean.StartsWith(prefix))
                clean = clean.Substring(prefix.Length);
            else if (clean.StartsWith("#"))
                clean = clean.Substring(1);

            return int.TryParse(clean, out id) && id > 0;
        }
    }
}
