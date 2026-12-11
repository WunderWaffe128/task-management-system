using System.Security.Cryptography;
using System.Text;

namespace TaskManager.Api.Services;

public sealed class PasswordResetService(IConfiguration configuration)
{
    public string CreateCode() => RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

    public string HashCode(string email, string code)
    {
        var pepper = configuration["PasswordReset:Pepper"]
            ?? throw new InvalidOperationException("PasswordReset:Pepper не настроен.");
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{email}:{code}:{pepper}"));
        return Convert.ToHexString(bytes);
    }

    public bool Verify(string expectedHash, string email, string code)
    {
        var actual = Convert.FromHexString(HashCode(email, code));
        var expected = Convert.FromHexString(expectedHash);
        return actual.Length == expected.Length && CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
