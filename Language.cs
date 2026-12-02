using System.Reflection;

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
    private static readonly Dictionary<string, Language> _languagesByInfoString;

    static LanguageExtensions() {
        _languagesByInfoString = new(StringComparer.OrdinalIgnoreCase);

        foreach (Language language in Enum.GetValues<Language>()) {
            var field = typeof(Language).GetField(language.ToString())!;
            foreach (InfoStringAttribute attribute in field.GetCustomAttributes<InfoStringAttribute>()) {
                foreach (string infoString in attribute.InfoStrings) {
                    _languagesByInfoString.TryAdd(infoString, language);
                }
            }
        }
    }

    extension(Language) {
        public static Language? FromInfoString(string infoString) =>
            _languagesByInfoString.TryGetValue(infoString, out Language language) ? language : null;

        public static Language? FromInfoString(ReadOnlySpan<char> infoString) =>
            _languagesByInfoString.GetAlternateLookup<ReadOnlySpan<char>>()
                .TryGetValue(infoString, out Language language) ? language : null;
    }
}