using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Avalonia.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Notepad.NeoEdit;

public enum SyntaxLanguage
{
    Plain, CSharp, Json, Xml, Python, JavaScript, Html, Sql, PowerShell, Batch,
    TypeScript, Go, C, Cpp, Rust, Java, Kotlin, Elixir, Css, Markdown, Dockerfile, CMake, Shell, TeX,
    Ini, Toml, Yaml, Log,
    R, VisualBasic, Php, Fortran, FortranFixed, Perl, Matlab, Assembly, Swift, Pascal,
    Hcl, Dart, Julia, Mojo, Zig, Ruby, Lua, Scala, ObjectiveC, Nim, Elm, Crystal,
    Scss, Less, DotEnv, Makefile, GraphQL, Regex, WindowsResource, ModuleDefinition, GitIgnore,
    Qml, Slint, Astro, Jinja, Solution, Diff, Svelte, Vue
}

internal static partial class SyntaxMatcher
{
    private enum Token { Keyword, String, Comment, Number, Type }
    private static readonly IBrush[] Light = new[] { "#A626A4", "#40791E", "#626875", "#986801", "#925A05" }.Select(Brush.Parse).ToArray();
    private static readonly IBrush[] Dark = new[] { "#DDA5F2", "#9DDC80", "#A3AAB6", "#E6B572", "#F4C591" }.Select(Brush.Parse).ToArray();

    private const string DoubleQuoted = "\\x22(?:\\\\.|[^\\x22\\\\])*\\x22";
    private const string SingleQuoted = @"'(?:\\.|[^'\\])*'";
    private const string Number = @"\b\d+(?:\.\d+)?\b";

    private sealed record Highlighter(Regex Pattern, Token[] Tokens);

    private const string MarkupComment = @"<!--.*?-->";
    private const string MarkupTag = @"</?[\w:.-]+|/?>";
    private static readonly Lazy<Highlighter> CoreXml = new(() => Build(
        (Token.Comment, MarkupComment), (Token.Keyword, MarkupTag),
        (Token.String, DoubleQuoted + "|" + SingleQuoted)));
    private static Highlighter? GetCoreRules(SyntaxLanguage language) => language switch
    {
        SyntaxLanguage.CSharp => CoreCSharp.Value,
        SyntaxLanguage.Json => CoreJson.Value,
        SyntaxLanguage.Python => CorePython.Value,
        SyntaxLanguage.JavaScript => CoreJavaScript.Value,
        SyntaxLanguage.Xml or SyntaxLanguage.Html => CoreXml.Value,
        SyntaxLanguage.PowerShell => CorePowerShell.Value,
        SyntaxLanguage.Batch => CoreBatch.Value,
        SyntaxLanguage.Sql => CoreSql.Value,
        _ => null
    };

    private static readonly Lazy<Highlighter> CoreCSharp = new(() => Build(
            (Token.Comment, "//.*$"),
            (Token.String, DoubleQuoted + "|" + SingleQuoted),
            (Token.Keyword, Words("public|private|protected|internal|class|struct|enum|interface|return|if|else|for|foreach|while|switch|case|break|continue|using|namespace|static|readonly|async|await|new")),
            (Token.Type, Words("void|int|string|bool|double|float|var|object|char|byte|long|decimal") + @"|\b[A-Z]\w+\b"),
            (Token.Number, Number)));
    private static readonly Lazy<Highlighter> CoreJson = new(() => Build(
            (Token.Comment, @"//.*$|/\*.*?\*/"),
            (Token.Keyword, DoubleQuoted + @"(?=\s*:)"),
            (Token.String, DoubleQuoted), (Token.Number, Number + "|" + Words("true|false|null"))));
    private const string PythonKeywords = "def|class|if|elif|else|while|for|in|return|import|from|as|try|except|finally|with|lambda|pass|break|continue|True|False|None|async|await|raise|yield|assert|match|case|and|or|not|is|global|nonlocal|del";
    private static readonly Lazy<Highlighter> CorePython = new(() => PythonLike(PythonKeywords));

    private static Highlighter PythonLike(string keywords) => Build(
        (Token.Comment, "#.*$"), (Token.String, Quoted), (Token.Keyword, Words(keywords)),
        (Token.Type, @"@[A-Za-z_]\w*"), (Token.Number, Number));
    private static readonly Lazy<Highlighter> CoreJavaScript = new(() => Build(
            (Token.Comment, "//.*$"), (Token.String, DoubleQuoted + "|" + SingleQuoted + @"|\x60(?:\\.|[^\\\x60])*\x60"),
            (Token.Keyword, Words("function|const|let|var|if|else|for|while|return|import|export|default|class|extends|new|this|async|await")),
            (Token.Number, Number)));
    private static readonly Lazy<Highlighter> CorePowerShell = new(() => Build(
            (Token.Comment, "#.*$"), (Token.String, DoubleQuoted + "|" + SingleQuoted),
            (Token.Keyword, "(?i:" + Words("param|function|filter|if|elseif|else|switch|foreach|for|while|do|until|return|break|continue|try|catch|finally|throw|class|enum|using|begin|process|end") + ")"),
            (Token.Type, @"\$(?:[a-zA-Z_]\w*(?::[a-zA-Z_]\w*)?)|\b[a-zA-Z]+-[a-zA-Z]\w*\b"),
            (Token.Number, Number)));
    private static readonly Lazy<Highlighter> CoreBatch = new(() => Build(
            (Token.Comment, @"(?i:^\s*(?:rem\b|::).*$)"), (Token.String, DoubleQuoted),
            (Token.Keyword, "(?i:" + Words("echo|set|setlocal|endlocal|if|else|for|in|do|goto|call|exit|pause|shift|start") + ")"),
            (Token.Type, @"%[a-zA-Z_]\w*%|%~?\d|%%[a-zA-Z]"), (Token.Number, Number)));
    private static readonly Lazy<Highlighter> CoreSql = new(() => Build(
            (Token.Comment, @"--.*$|/\*.*?\*/"),
            (Token.String, @"'(?:''|[^'])*'"),
            (Token.Keyword, "(?i:" + Words("select|from|where|as|and|or|not|join|on|distinct|union|all|insert|into|values|update|set|delete|create|alter|drop|table|group|by|order|having|count|case|when|then|else|end|null|limit|offset") + ")"),
            (Token.Number, Number)));

    private static string Words(string alternatives) => @"\b(?:" + alternatives + @")\b";

    private static Highlighter Build(params (Token Token, string Pattern)[] rules)
    {
        var regex = new Regex(string.Join("|", rules.Select(rule => $"(?<{rule.Token}>{rule.Pattern})")),
            RegexOptions.Compiled | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(75));
        return new(regex, regex.GetGroupNames().Skip(1).Select(Enum.Parse<Token>).ToArray());
    }

    public static SyntaxLanguage DetectLanguage(string? filePath, ReadOnlySpan<char> prefix = default)
    {
        if (string.IsNullOrEmpty(filePath) || filePath.Contains('\0')) return SyntaxLanguage.Plain;
        try
        {
            string name = Path.GetFileName(filePath).ToLowerInvariant();
            if (name is "cmakelists.txt") return SyntaxLanguage.CMake;
            if (name is "dockerfile" or "containerfile" || name.StartsWith("dockerfile.", StringComparison.Ordinal) ||
                name.StartsWith("containerfile.", StringComparison.Ordinal)) return SyntaxLanguage.Dockerfile;
            if (name is "cargo.lock" or "poetry.lock" or "pipfile" or "uv.lock") return SyntaxLanguage.Toml;
            if (name is ".bashrc" or ".bash_profile" or ".bash_login" or ".bash_aliases" or ".zshrc" or ".zprofile" or
                ".zshenv" or ".zlogin" or ".zlogout" or ".profile" or ".envrc") return SyntaxLanguage.Shell;
            if (name is "go.mod" or "go.sum" or "go.work" or "go.work.sum") return SyntaxLanguage.Go;
            if (name is "makefile" or "gnumakefile" or "bsdmakefile" or "makefile.am" or "makefile.in")
                return SyntaxLanguage.Makefile;
            if (name is ".rprofile") return SyntaxLanguage.R;
            if (name is ".luacheckrc") return SyntaxLanguage.Lua;
            if (name is "gemfile" or "rakefile" or "guardfile" or "vagrantfile" or "podfile" or "fastfile" or "appfile")
                return SyntaxLanguage.Ruby;
            if (name is "yarn.lock" or "pubspec.lock") return SyntaxLanguage.Yaml;
            if (name is ".npmrc") return SyntaxLanguage.Ini;
            if (name is ".prettierignore" or ".dockerignore") return SyntaxLanguage.GitIgnore;
            if (name is ".metadata" && prefix.StartsWith("# This file tracks properties of this Flutter project.",
                StringComparison.Ordinal)) return SyntaxLanguage.Yaml;
            if (name is "package.resolved" or "pipfile.lock" || name.EndsWith(".code-workspace", StringComparison.Ordinal) ||
                name.EndsWith(".tfstate.backup", StringComparison.Ordinal))
                return SyntaxLanguage.Json;
            string extension = Path.GetExtension(name);
            if (extension.Length > 1 && extension.AsSpan(1).IndexOfAnyExceptInRange('0', '9') < 0 &&
                Path.GetFileNameWithoutExtension(name).EndsWith(".log", StringComparison.Ordinal)) return SyntaxLanguage.Log;
            return extension switch
            {
                ".cs" or ".csx" => SyntaxLanguage.CSharp,
                ".json" or ".jsonc" or ".jsonl" or ".ndjson" or ".geojson" or ".webmanifest" or ".ipynb" or
                    ".sublime-settings" or ".sublime-keymap" or ".tfstate" => SyntaxLanguage.Json,
                ".xml" or ".xaml" or ".axaml" or ".csproj" or ".fsproj" or ".vbproj" or ".vcxproj" or
                    ".props" or ".targets" or ".slnx" or ".svg" or ".resx" or ".nuspec" or ".config" or
                    ".xsd" or ".xsl" or ".xslt" or ".wsdl" or ".plist" or ".rss" or ".atom" or ".xlf" or ".xliff" or
                    ".manifest" or ".pubxml" or ".xproj" or ".wixproj" or ".wxs" or ".wxi" or ".wxl" or
                    ".wsb" or ".ui" or ".qrc" or ".glade" or ".musicxml" or ".mei" => SyntaxLanguage.Xml,
                ".filters" when name.EndsWith(".vcxproj.filters", StringComparison.Ordinal) => SyntaxLanguage.Xml,
                ".html" or ".htm" or ".xhtml" or ".shtml" or ".xht" or ".heex" or
                    ".eex" or ".liquid" => SyntaxLanguage.Html,
                ".js" or ".mjs" or ".cjs" or ".jsx" or ".es6" => SyntaxLanguage.JavaScript,
                ".ts" or ".mts" or ".cts" or ".tsx" => SyntaxLanguage.TypeScript,
                ".py" or ".pyw" or ".pyi" or ".pyx" or ".pxd" or ".pxi" => SyntaxLanguage.Python,
                ".sql" => SyntaxLanguage.Sql,
                ".ps1" or ".psm1" or ".psd1" or ".pssc" or ".psrc" => SyntaxLanguage.PowerShell,
                ".cmd" or ".bat" => SyntaxLanguage.Batch,
                ".go" => SyntaxLanguage.Go,
                ".c" => SyntaxLanguage.C,
                ".h" or ".cc" or ".cpp" or ".cxx" or ".c++" or ".hpp" or ".hh" or ".hxx" or ".h++" or
                    ".ixx" or ".cppm" or ".cxxm" or ".ccm" or ".inl" or ".ipp" or ".tpp" => SyntaxLanguage.Cpp,
                ".rs" => SyntaxLanguage.Rust,
                ".java" => SyntaxLanguage.Java,
                ".kt" or ".kts" or ".ktm" => SyntaxLanguage.Kotlin,
                ".ex" or ".exs" => SyntaxLanguage.Elixir,
                ".css" => SyntaxLanguage.Css,
                ".md" or ".markdown" or ".mdown" or ".mkd" or ".mkdn" or ".mdx" or ".rmd" or ".qmd" => SyntaxLanguage.Markdown,
                ".dockerfile" or ".containerfile" => SyntaxLanguage.Dockerfile,
                ".cmake" => SyntaxLanguage.CMake,
                ".sh" or ".bash" or ".zsh" or ".ksh" or ".fish" => SyntaxLanguage.Shell,
                ".tex" or ".ltx" or ".sty" or ".bib" or ".dtx" or ".ins" => SyntaxLanguage.TeX,
                ".ini" or ".cfg" or ".conf" or ".properties" or ".editorconfig" or ".globalconfig" or ".gitconfig" => SyntaxLanguage.Ini,
                ".toml" => SyntaxLanguage.Toml,
                ".yml" or ".yaml" or ".clang-format" or ".clang-tidy" => SyntaxLanguage.Yaml,
                ".log" or ".trace" => SyntaxLanguage.Log,
                ".r" or ".rsx" => SyntaxLanguage.R,
                ".vb" or ".bas" or ".frm" or ".vba" or ".vbs" => SyntaxLanguage.VisualBasic,
                ".cls" => DetectClassFileLanguage(prefix),
                ".php" or ".php3" or ".php4" or ".php5" or ".phps" or ".phtml" or ".phpt" => SyntaxLanguage.Php,
                ".f" or ".for" or ".ftn" or ".f77" or ".fpp" => SyntaxLanguage.FortranFixed,
                ".f90" or ".f95" or ".f03" or ".f08" or ".f18" => SyntaxLanguage.Fortran,
                ".pl" or ".pm" or ".perl" or ".plx" or ".psgi" => SyntaxLanguage.Perl,
                ".m" => DetectMFileLanguage(prefix),
                ".asm" or ".s" or ".sx" or ".nasm" or ".nas" or ".a51" => SyntaxLanguage.Assembly,
                ".swift" => SyntaxLanguage.Swift,
                ".pas" or ".pp" or ".lpr" or ".dpr" or ".dpk" => SyntaxLanguage.Pascal,
                ".hcl" or ".tf" or ".tfvars" or ".nomad" => SyntaxLanguage.Hcl,
                ".dart" => SyntaxLanguage.Dart,
                ".jl" => SyntaxLanguage.Julia,
                ".mojo" or ".🔥" => SyntaxLanguage.Mojo,
                ".zig" or ".zon" => SyntaxLanguage.Zig,
                ".rb" or ".rake" or ".gemspec" or ".ru" or ".rbi" => SyntaxLanguage.Ruby,
                ".lua" or ".luau" or ".rockspec" => SyntaxLanguage.Lua,
                ".scala" or ".sbt" => SyntaxLanguage.Scala,
                ".mm" => SyntaxLanguage.ObjectiveC,
                ".nim" or ".nims" or ".nimble" => SyntaxLanguage.Nim,
                ".elm" => SyntaxLanguage.Elm,
                ".cr" => SyntaxLanguage.Crystal,
                ".scss" or ".sass" => SyntaxLanguage.Scss,
                ".less" => SyntaxLanguage.Less,
                ".mk" or ".mak" or ".make" => SyntaxLanguage.Makefile,
                ".graphql" or ".graphqls" or ".gql" => SyntaxLanguage.GraphQL,
                ".regex" or ".regexp" => SyntaxLanguage.Regex,
                ".rc" or ".rc2" => SyntaxLanguage.WindowsResource,
                ".def" => SyntaxLanguage.ModuleDefinition,
                ".gitignore" => SyntaxLanguage.GitIgnore,
                ".qml" => SyntaxLanguage.Qml,
                ".slint" => SyntaxLanguage.Slint,
                ".astro" => SyntaxLanguage.Astro,
                ".svelte" => SyntaxLanguage.Svelte,
                ".vue" => SyntaxLanguage.Vue,
                ".jinja" or ".jinja2" or ".j2" => SyntaxLanguage.Jinja,
                ".sln" => SyntaxLanguage.Solution,
                ".diff" or ".patch" or ".rej" => SyntaxLanguage.Diff,
                _ when name is ".env" || name.StartsWith(".env.", StringComparison.Ordinal) => SyntaxLanguage.DotEnv,
                _ => SyntaxLanguage.Plain
            };
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or NotSupportedException)
        {
            return SyntaxLanguage.Plain;
        }
    }

    private static SyntaxLanguage DetectMFileLanguage(ReadOnlySpan<char> prefix)
    {
        // Objective-C and MATLAB share .m. Only switch on constructs specific to C-family source.
        prefix = prefix[..Math.Min(prefix.Length, 4096)].TrimStart('\uFEFF');
        bool matlabComment = false;
        foreach (var range in prefix.SplitAny("\r\n"))
        {
            var line = prefix[range].Trim();
            if (line is "%{") matlabComment = true;
            if (line is "%}") matlabComment = false;
            if (matlabComment) continue;
            int end = line.IndexOfAny(' ', '\t');
            var first = end < 0 ? line : line[..end];
            if (first is "#import" or "#include" or "@interface" or "@implementation" or "@protocol" or "@class" ||
                first is "@autoreleasepool" || line.StartsWith("@autoreleasepool{", StringComparison.Ordinal))
                return SyntaxLanguage.ObjectiveC;
        }

        return SyntaxLanguage.Matlab;
    }

    private static SyntaxLanguage DetectClassFileLanguage(ReadOnlySpan<char> prefix)
    {
        // Preserve TeX for .cls unless the header identifies an exported Visual Basic class.
        prefix = prefix[..Math.Min(prefix.Length, 4096)].TrimStart('\uFEFF');
        foreach (var range in prefix.SplitAny("\r\n"))
        {
            var line = prefix[range].Trim();
            if (line.Equals("VERSION 1.0 CLASS", StringComparison.OrdinalIgnoreCase) ||
                line.StartsWith("Attribute VB_Name ", StringComparison.OrdinalIgnoreCase))
                return SyntaxLanguage.VisualBasic;
        }

        return SyntaxLanguage.TeX;
    }

    internal static SyntaxLanguage DetectUntitledLanguage(ReadOnlySpan<char> prefix)
    {
        while (!prefix.IsEmpty && (char.IsWhiteSpace(prefix[0]) || prefix[0] == '\uFEFF')) prefix = prefix[1..];
        if (prefix.IsEmpty) return SyntaxLanguage.Plain;
        if (prefix[0] == '{') return SyntaxLanguage.Json;
        if (prefix[0] != '<') return SyntaxLanguage.Plain;
        if (prefix.StartsWith("<!doctype html", StringComparison.OrdinalIgnoreCase) ||
            prefix.StartsWith("<html", StringComparison.OrdinalIgnoreCase) &&
                (prefix.Length == 5 || char.IsWhiteSpace(prefix[5]) || prefix[5] == '>')) return SyntaxLanguage.Html;
        return prefix.Length == 1 || char.IsLetter(prefix[1]) || prefix[1] is '?' or '!' or '_'
            ? SyntaxLanguage.Xml : SyntaxLanguage.Plain;
    }

    public static List<ValueSpan<TextRunProperties>>? GetOverrides(string text, SyntaxLanguage language,
        Typeface typeface, FontFeatureCollection fontFeatures, double fontSize, bool dark, EditorPalette? editorPalette = null)
    {
        var highlighter = GetCoreRules(language) ?? GetExtraRules(language) ?? GetAdditionalRules(language);
        if (highlighter == null) return null;

        var styles = new List<ValueSpan<TextRunProperties>>();
        var palette = editorPalette?.SyntaxBrushes ?? (dark ? Dark : Light);
        var properties = new TextRunProperties?[palette.Length];
        int lastToken = -1;
        try
        {
            foreach (Match match in highlighter.Pattern.Matches(text))
            {
                for (int index = 0; index < highlighter.Tokens.Length; index++)
                {
                    if (!match.Groups[index + 1].Success) continue;
                    int token = (int)highlighter.Tokens[index];
                    var style = properties[token] ??= new GenericTextRunProperties(typeface, fontFeatures, fontSize,
                        foregroundBrush: palette[token]);
                    if (lastToken == token && styles[^1] is { } previous && previous.Start + previous.Length == match.Index)
                        styles[^1] = new ValueSpan<TextRunProperties>(previous.Start, previous.Length + match.Length, style);
                    else
                        styles.Add(new ValueSpan<TextRunProperties>(match.Index, match.Length, style));
                    lastToken = token;
                    break;
                }
            }
        }
        catch (RegexMatchTimeoutException)
        {
            // Let an unusually large or malformed line render with the styles already found.
        }
        return styles.Count == 0 ? null : styles;
    }
}
