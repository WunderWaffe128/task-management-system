namespace TaskManager.Api.Services;

public sealed class EmailNormalizer
{
    public string Normalize(string email)
    {
        var value = email.Trim().ToLowerInvariant();
        var at = value.LastIndexOf('@');
        if (at <= 0) return value;

        var local = value[..at];
        var domain = value[(at + 1)..];
        if (domain is "gmail.com" or "googlemail.com")
        {
            var plus = local.IndexOf('+');
            if (plus >= 0) local = local[..plus];
            local = local.Replace(".", string.Empty);
            domain = "gmail.com";
        }
        return $"{local}@{domain}";
    }
}
