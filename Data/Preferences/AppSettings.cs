using Microsoft.Windows.Storage;

public static class AppSettings
{
    private static readonly ApplicationDataContainer _settings = ApplicationData.GetDefault().LocalSettings;

    private const string LangPrimary = "PrimaryLanguage";
    private const string LangSecondary = "SecondaryLanguage";
    private const string DarkMode = "IsDarkMode";

    public static string PrimaryLanguage
    {
        get => _settings.Values[LangPrimary]?.ToString() ?? "Romaji";
        set => _settings.Values[LangPrimary] = value;
    }

    public static string SecondaryLanguage
    {
        get => _settings.Values[LangSecondary]?.ToString() ?? "English";
        set => _settings.Values[LangSecondary] = value;
    }

    public static bool IsDarkMode
    {
        get => _settings.Values[DarkMode] is bool storedValue ? storedValue : true;
        set => _settings.Values[DarkMode] = value;
    }
}