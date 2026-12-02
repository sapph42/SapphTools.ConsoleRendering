namespace SapphTools.ConsoleRendering;

internal sealed record LanguageRules(HashSet<string> Keywords, string? LineComment = null,
    (string Open, string Close)? BlockComment = null) {
    private static readonly LanguageRules CSharp = new(Words("""
        abstract as async await base bool break byte by case catch char checked class const continue decimal
        default delegate do double else enum equals event explicit extern false file finally fixed float for
        foreach from get global goto group if implicit in init int interface internal into is join let lock
        long namespace new not null object operator or orderby out override params partial private protected
        public readonly record ref remove required return sbyte scoped sealed select set short sizeof stackalloc
        static string struct switch this throw true try typeof uint ulong unchecked unmanaged unsafe ushort
        using value var virtual void volatile when where while with yield add and ascending descending nameof
        """), "//", ("/*", "*/"));
    private static readonly LanguageRules Css = new(Words("""
        auto block bold border-box currentColor flex grid hidden inherit initial inline inline-block none
        normal relative absolute fixed sticky transparent unset revert important
        """, ignoreCase: true), BlockComment: ("/*", "*/"));
    private static readonly LanguageRules Html = new(Words(""), BlockComment: ("<!--", "-->"));
    private static readonly LanguageRules JavaScript = new(Words("""
        as async await break case catch class const continue debugger default delete do else export extends
        false finally for from function get if import in instanceof let new null of return set static super
        switch this throw true try typeof undefined var void while with yield
        """), "//", ("/*", "*/"));
    private static readonly LanguageRules Json = new(Words("true false null"));
    private static readonly LanguageRules PowerShell = new(Words("""
        begin break catch class clean continue data define do dynamicparam else elseif end enum exit filter
        finally for foreach from function if in param process return switch throw trap try until using var
        while workflow parallel sequence configuration
        """, ignoreCase: true), "#", ("<#", "#>"));
    private static readonly LanguageRules Python = new(Words("""
        False None True and as assert async await break class continue def del elif
        else except finally for from global if import in is lambda nonlocal not or
        pass raise return try while with yield
        """), LineComment: "#");
    private static readonly LanguageRules Spl = new(Words("""
        search index sourcetype source host AND OR NOT IN AS BY from where eval stats eventstats streamstats
        timechart chart table fields rename sort head tail dedup rex regex spath lookup inputlookup outputlookup
        append appendcols join transaction bin top rare makeresults tstats mstats metadata collect fillnull
        filldown mvexpand makemv foreach map rest loadjob return convert addinfo format noop true false null
        """, ignoreCase: true), BlockComment: ("```", "```"));
    private static readonly LanguageRules Sql = new(Words("""
        add all alter and any as asc begin between bigint bit boolean by case cast char check coalesce
        collate column commit constraint convert create cross current_date current_timestamp current_user
        database date decimal declare default delete desc distinct drop else end except exec execute exists
        false fetch filter float following for foreign from full function grant group having if in index inner
        insert int integer intersect into is join key left like limit merge natural not null nullif numeric
        offset on or order outer over partition preceding primary procedure range recursive references return
        returning revoke right rollback row rows select set smallint table text then timestamp top transaction
        trigger true truncate union unique update use using values varchar view when where window with
        """, ignoreCase: true), "--", ("/*", "*/"));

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
