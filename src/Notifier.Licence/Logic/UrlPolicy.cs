namespace Notifier.Licence.Logic;

/// <summary>
/// Validacija URL-ova koji dolaze iz podešavanja, API odgovora i toast aktivacije.
/// </summary>
public static class UrlPolicy
{
    public static bool TryValidateServiceUrl(string? value, out Uri? uri, out string? error)
    {
        uri = null;
        error = null;

        var text = value?.Trim();
        if (!Uri.TryCreate(text, UriKind.Absolute, out var parsed) ||
            (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps))
        {
            error = "Adresa servisa mora biti validan http ili https URL.";
            return false;
        }

        if (!string.IsNullOrEmpty(parsed.UserInfo))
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

        if (string.IsNullOrWhiteSpace(value))
            return false;

        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var parsed))
            return false;

        if (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps)
            return false;

        uri = parsed;
        return true;
    }
}
