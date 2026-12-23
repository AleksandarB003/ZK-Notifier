namespace Notifier.Zk.Logic;

public static class UrlPolicy
{
    public static bool TryValidateServiceUrl(string? value, out Uri? uri, out string? error)
    {
        uri = null;
        error = null;

        if (!TryCreateSafeBrowserUri(value, out var parsed))
        {
            error = "Adresa servisa mora biti validan http ili https URL.";
            return false;
        }

        if (!string.IsNullOrEmpty(parsed!.UserInfo))
        {
            error = "Adresa servisa ne sme da sadrži korisničko ime i lozinku.";
            return false;
        }

        if (!string.IsNullOrEmpty(parsed.Query) || !string.IsNullOrEmpty(parsed.Fragment))
        {
            error = "Adresa servisa ne sme da sadrži query ili fragment (#).";
            return false;
        }

        uri = parsed;
        return true;
    }

    public static bool TryCreateSafeBrowserUri(string? value, out Uri? uri)
    {
        uri = null;

        if (!Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var parsed))
            return false;

        if (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps)
            return false;

        uri = parsed;
        return true;
    }
}