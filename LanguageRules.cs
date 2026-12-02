namespace SapphTools.ConsoleRendering;

internal sealed record LanguageRules(HashSet<string> Keywords, HashSet<string> Types, 
    string? LineComment = null, (string Open, string Close)? BlockComment = null) {
    private static readonly LanguageRules CSharp = new(
        Words("""
        abstract as async await base break by case catch checked const continue 
        default delegate do else enum equals event explicit extern false file finally fixed for
        foreach from get global goto group if implicit in init interface internal into is join let lock
        namespace new not null object operator or orderby out override params partial private protected
        public readonly ref remove required return scoped sealed select set sizeof stackalloc
        static switch this throw true try typeof unchecked unmanaged unsafe 
        using value virtual volatile when where while with yield add and ascending descending nameof
        """), 
        Words("""
            bool byte char class decimal double float int int64 int32 int64 IntPtr long nint nuint record 
            sbyte short string struct uint uint16 uint32 uint64 ulong UIntPtr ushort var void 
        """),
        "//", ("/*", "*/"));
    private static readonly LanguageRules Css = new(
        Words("""
        auto block bold border-box currentColor flex grid hidden inherit initial inline inline-block none
        normal relative absolute fixed sticky transparent unset revert important
        """, ignoreCase: true), 
        Words(""),
        BlockComment: ("/*", "*/"));
    private static readonly LanguageRules Html = new(Words(""), Words(""), BlockComment: ("<!--", "-->"));
    private static readonly LanguageRules JavaScript = new(
        Words("""
        as async await break case catch class const continue debugger default delete do else export extends
        false finally for from function get if import in instanceof let new null of return set static super
        switch this throw true try typeof undefined var void while with yield
        """),
        Words("string number bigint boolean undefined symbol object"), 
        "//", ("/*", "*/"));
    private static readonly LanguageRules Json = new(Words("true false null"), Words(""));
    private static readonly LanguageRules PowerShell = new(
        Words("""
        begin break catch class clean continue data define do dynamicparam else elseif end enum exit filter
        finally for foreach from function if in param process return switch throw trap try until using var
        while workflow parallel sequence configuration
        """, ignoreCase: true),
        Words("""
            bool byte char decimal double float int int64 int32 int64 IntPtr long nint nuint 
            Parameter PSCustomObject sbyte short string uint uint16 uint32 uint64 ulong UIntPtr ushort var 
        """), 
        "#", ("<#", "#>"));
    private static readonly LanguageRules Python = new(
        Words("""
        False None True and as assert async await break class continue def del elif
        else except finally for from global if import in is lambda nonlocal not or
        pass raise return try while with yield
        """),
        Words("int float bool str dict"),
        LineComment: "#");
    private static readonly LanguageRules Spl = new(
        Words("""
        search index sourcetype source host AND OR NOT IN AS BY from where eval stats eventstats streamstats
        timechart chart table fields rename sort head tail dedup rex regex spath lookup inputlookup outputlookup
        append appendcols join transaction bin top rare makeresults tstats mstats metadata collect fillnull
        filldown mvexpand makemv foreach map rest loadjob return convert addinfo format noop true false null
        """, ignoreCase: true),
        Words(""),
        BlockComment: ("```", "```"));
    private static readonly LanguageRules Sql = new(
        Words("""
        add all alter and any as asc begin between by case cast check coalesce
        collate column commit constraint convert create cross current_date current_timestamp current_user
        database declare default delete desc distinct drop else end except exec execute exists
        false fetch filter following for foreign from full function grant group having if in index inner
        insert intersect into is join key left like limit merge natural not null nullif 
        offset on or order outer over partition preceding primary procedure range recursive references return
        returning revoke right rollback row rows select set text then timestamp top transaction
        trigger true truncate union unique update use using values view when where window with
        """, ignoreCase: true),
        Words("""
            bigint bit boolean char date datetime datetime2 decimal float int integer numeric smallint 
            table varbinary varchar 
        """),
        "--", ("/*", "*/"));

    internal static LanguageRules For(Language language) => language switch {
        Language.CSharp => CSharp,
        Language.Css => Css,
        Language.Html => Html,
        Language.JavaScript => JavaScript,
        Language.Json => Json,
        Language.PowerShell => PowerShell,
        Language.Python => Python,
        Language.Spl => Spl,
        Language.Sql => Sql,
        _ => throw new ArgumentOutOfRangeException(nameof(language))
    };

    private static HashSet<string> Words(string text, bool ignoreCase = false) =>
        new(text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries),
            ignoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
}
