namespace SapphTools.ConsoleRendering;

internal enum Language {
    [InfoString("powershell", "pwsh", "ps", "ps1")]
    PowerShell,
    [InfoString("csharp", "cs", "c#")]
    CSharp,
    [InfoString("sql", "tsql", "t-sql", "pgsql", "postgresql", "mysql", "sqlite")]
    Sql,
    [InfoString("css")]
    Css,
    [InfoString("html", "htm")]
    Html,
    [InfoString("javascript", "js", "mjs")]
    JavaScript,
    [InfoString("spl", "splunk")]
    Spl,
    [InfoString("json")]
    Json,
    [InfoString("python", "py")]
    Python
}
internal static class LanguageExtensions {
    private static Dictionary<Language, string[]> _infoStringsCacheByLanguage = [];
    private static Dictionary<string, Language> _infoStringsCacheByInfoString = [];

    extension(Language) {
        public static Language? FromInfoString(string infoString) {
            infoString = infoString.ToLowerInvariant();
            if (_infoStringsCacheByInfoString.TryGetValue(infoString, out Language language)) {
                return language;
            }
            foreach (Language lang in Enum.GetValues<Language>()) {
                if (lang.InfoStrings.Contains(infoString, StringComparer.OrdinalIgnoreCase)) {
                    _infoStringsCacheByInfoString[infoString] = lang;
                    return lang;
                }
            }
            return null;
        }
        public static Language? FromInfoString(ReadOnlySpan<char> infoString) => FromInfoString(infoString.ToString());
    }
    extension(Language language) {
        public string[] InfoStrings {
            get {
                if (!_infoStringsCacheByLanguage.TryGetValue(language, out string[]? infoStrings)) {
                    infoStrings = language.GetType()
                        .GetField(language.ToString())?
                        .GetCustomAttributes(typeof(InfoStringAttribute), false)
                        .OfType<InfoStringAttribute>()
                        .SelectMany(attr => attr.InfoStrings)
                        .ToArray() ?? [];
                    _infoStringsCacheByLanguage[language] = infoStrings;
                }
                return infoStrings;
            }
        }
    }
}