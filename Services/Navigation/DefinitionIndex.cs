using Notepad.NeoEdit;
using NotepadAvalonia.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace NotepadAvalonia.Services.Navigation;

internal sealed class DefinitionIndex(string code, SyntaxLanguage language, Dictionary<string, List<DefinitionIndex.Target>> definitions)
{
    internal const int MaximumSourceSize = 256 * 1024;
    private const int MaximumNeighborFiles = 32;
    private const long MaximumNeighborBytes = 2 * 1024 * 1024;

    internal enum Kind { Function, Type, Constructor }
    internal sealed record Target(string? Path, FileVersion? Version, int Offset, Kind Kind);
    internal readonly record struct Link(int Start, int Length, Target Definition);

    private const string Name = @"(?<name>[\p{L}_$][\p{L}\p{M}\p{Nd}\p{Pc}$]*)";
    private const string TypeRef = @"[\w$]+(?:[.:][\w$]+)*(?:<[^;{}()<>\r\n]{1,120}>)?[\[\]*?&]*";
    private const string MemberStart = @"(?:\A|(?<=[;{}\n\r]))[ \t]*";
    private const string ModifierWords = "public|private|protected|internal|static|final|virtual|override|async|inline|extern|constexpr|const|unsafe|new|abstract|sealed|partial|synchronized|friend|export|default|readonly|volatile";
    private const string Modifiers = @"(?:(?:" + ModifierWords + @"|unsigned|signed|long|short)[ \t]+)*";
    private const string Parameters = @"\s*\((?:[^(){}]|\([^(){}]*\))*\)";
    private const string FunctionBody = @"(?=\s*(?:(?:const|noexcept|override|final)\b\s*)*(?:\{|=>|throws\b))";

    private static readonly Lazy<Regex> Types = Rule(@"\b(?:class|struct|interface|record(?:[ \t]+(?:class|struct))?|enum|trait|union)[ \t]+" + Name);
    private static readonly Lazy<Regex> TypedFunctions = Rule(MemberStart + Modifiers +
        @"(?!(?:" + ModifierWords + @"|return|throw|await|yield|else|case|delete|using|co_return|co_await)\b)" + TypeRef +
        @"[ \t]+" + Name + @"(?:\s*<[^;{}()<>\r\n]{1,120}>)?" + Parameters + FunctionBody);
    private static readonly Lazy<Regex> Constructors = Rule(MemberStart + Modifiers + Name + Parameters +
        @"(?:\s*:\s*(?:base|this|[\w:]+)\s*\([^{};]*\))?" + FunctionBody);
    private static readonly Lazy<Regex> QualifiedConstructor = Rule(@"\b(?<owner>[\w]+)::" + Name + Parameters + FunctionBody);
    private static readonly Lazy<Regex> WebFunctions = Rule(@"\bfunction\s*\*?\s*" + Name +
        @"\s*(?=\(|<)|\b(?:const|let|var)\s+" + Name + @"\s*=\s*(?:async\s+)?(?:function\b|(?:" + Parameters + @"|[\w$]+)\s*=>)");
    private static readonly Lazy<Regex> PythonFunctions = Rule(@"^[ \t]*(?:async[ \t]+)?def[ \t]+" + Name + @"\s*(?=\(|\[)");
    private static readonly Lazy<Regex> GoFunctions = Rule(@"^[ \t]*func\s+(?:\([^()]*\)\s+)?" + Name + @"\s*(?=\(|\[)");
    private static readonly Lazy<Regex> GoTypes = Rule(@"^[ \t]*type\s+" + Name + @"[ \t]+");
    private static readonly Lazy<Regex> RustFunctions = Rule(@"\bfn\s+" + Name + @"\s*(?=\(|<)");

    internal static bool Supports(SyntaxLanguage language) => language is SyntaxLanguage.CSharp or SyntaxLanguage.Java
        or SyntaxLanguage.C or SyntaxLanguage.Cpp or SyntaxLanguage.JavaScript or SyntaxLanguage.TypeScript
        or SyntaxLanguage.Python or SyntaxLanguage.Go or SyntaxLanguage.Rust;

    internal static DefinitionIndex? Build(string text, string? path, SyntaxLanguage language, bool windowsOnly, CancellationToken cancellation)
    {
        if (!Supports(language) || text.Length > MaximumSourceSize) return null;
        var local = new Dictionary<string, List<Target>>(StringComparer.Ordinal);
        try
        {
            string code = IndexSource(text, null, null, language, local);
            if (path != null)
            {
                var neighbors = ReadNeighbors(path, language, windowsOnly, cancellation);
                if (neighbors != null)
                    foreach (var (neighbor, content, version) in neighbors)
                    {
                        cancellation.ThrowIfCancellationRequested();
                        IndexSource(content, neighbor, version, SyntaxMatcher.DetectLanguage(neighbor), local);
                    }
            }
            return new(code, language, local);
        }
        catch (RegexMatchTimeoutException)
        {
            return null;
        }
    }

    internal Link? Find(int offset)
    {
        if ((uint)offset >= (uint)code.Length || !IsNameCharacter(code[offset])) return null;
        int start = offset;
        while (start > 0 && IsNameCharacter(code[start - 1]) && offset - start < 128) start--;
        int end = offset + 1;
        while (end < code.Length && IsNameCharacter(code[end]) && end - start < 129) end++;
        if (end - start > 128 || !definitions.TryGetValue(code[start..end], out var candidates)) return null;
        foreach (var candidate in candidates)
            if (candidate.Path == null && candidate.Offset == start) return null;

        int previous = start;
        while (previous > 0 && char.IsWhiteSpace(code[previous - 1])) previous--;
        int word = previous;
        while (word > 0 && IsNameCharacter(code[word - 1])) word--;
        var prefix = code.AsSpan(word, previous - word);
        var following = code.AsSpan(end).TrimStart();
        if (following.StartsWith("<", StringComparison.Ordinal))
        {
            int close = following[..Math.Min(following.Length, 128)].IndexOf('>');
            if (close > 0) following = following[(close + 1)..].TrimStart();
        }
        bool call = following.StartsWith("(", StringComparison.Ordinal);
        if (prefix.SequenceEqual("new") && call)
            return Has(Kind.Type) && Select(Kind.Type) == null ? null :
                Select(Kind.Constructor) ?? (Has(Kind.Constructor) ? null : Select(Kind.Type));
        if (prefix.SequenceEqual("extends") || prefix.SequenceEqual("implements"))
            return Select(Kind.Type);
        if (!call) return null;
        return Select(Kind.Function) ?? (language is SyntaxLanguage.Python or SyntaxLanguage.Go or SyntaxLanguage.Cpp &&
            !Has(Kind.Function) ? Select(Kind.Type) : null);

        bool Has(Kind kind) => candidates.Exists(candidate => candidate.Kind == kind);
        Link? Select(Kind kind)
        {
            Target? unique = null;
            foreach (var candidate in candidates)
            {
                if (candidate.Kind != kind) continue;
                if (unique != null) return null;
                unique = candidate;
            }
            return unique != null ? new Link(start, end - start, unique) : null;
        }
    }

    private static List<(string Path, string Content, FileVersion Version)>? ReadNeighbors(
        string path, SyntaxLanguage language, bool windowsOnly, CancellationToken cancellation)
    {
        var files = new List<(string, string, FileVersion)>();
        if (Path.GetDirectoryName(path) is not { Length: > 0 } directory) return files;
        try
        {
            var options = new EnumerationOptions
            {
                AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.Offline,
                IgnoreInaccessible = true
            };
            long totalBytes = 0;
            int candidates = 0, entries = 0;
            foreach (var file in new DirectoryInfo(directory).EnumerateFiles("*", options))
            {
                cancellation.ThrowIfCancellationRequested();
                if (++entries > 512) return null;
                if (!DocumentPath.IsValidName(file.Name) ||
                    string.Equals(file.FullName, path, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal) ||
                    !SameFamily(SyntaxMatcher.DetectLanguage(file.Name), language)) continue;
                if (++candidates > MaximumNeighborFiles) return null;
                try
                {
                    if (file.Length is <= 0 or > MaximumSourceSize) continue;
                    using var stream = file.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                    long length = stream.Length;
                    if (length is <= 0 or > MaximumSourceSize) continue;
                    if ((totalBytes += length) > MaximumNeighborBytes) return null;
                    var bytes = new byte[(int)length];
                    stream.ReadExactly(bytes);
                    if (stream.Length != length) continue;
                    int preamble = bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble) ? Encoding.UTF8.Preamble.Length : 0;
                    string content = StrictUtf8.Value.GetString(bytes, preamble, bytes.Length - preamble);
                    if (content.Contains('\0')) continue;
                    if (windowsOnly) content = TextLineEndings.Normalize(content, "\r\n");
                    if (content.Length <= MaximumSourceSize)
                        files.Add((file.FullName, content, new FileVersion(length, Convert.ToHexString(SHA256.HashData(bytes)))));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DecoderFallbackException) { }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
        return files;
    }

    private static readonly Lazy<Encoding> StrictUtf8 = new(() => new UTF8Encoding(false, true));

    private static bool SameFamily(SyntaxLanguage a, SyntaxLanguage b) => a == b ||
        (a is SyntaxLanguage.C or SyntaxLanguage.Cpp && b is SyntaxLanguage.C or SyntaxLanguage.Cpp) ||
        (a is SyntaxLanguage.JavaScript or SyntaxLanguage.TypeScript && b is SyntaxLanguage.JavaScript or SyntaxLanguage.TypeScript);

    private static string IndexSource(string source, string? path, FileVersion? version,
        SyntaxLanguage language, Dictionary<string, List<Target>> definitions)
    {
        string code = MaskLiterals(source, language);
        var types = new HashSet<string>(StringComparer.Ordinal);
        if (language != SyntaxLanguage.C) Add(language == SyntaxLanguage.Go ? GoTypes : Types, Kind.Type);
        switch (language)
        {
            case SyntaxLanguage.Python: Add(PythonFunctions, Kind.Function); break;
            case SyntaxLanguage.Go: Add(GoFunctions, Kind.Function); break;
            case SyntaxLanguage.Rust: Add(RustFunctions, Kind.Function); break;
            case SyntaxLanguage.JavaScript or SyntaxLanguage.TypeScript: Add(WebFunctions, Kind.Function); break;
            default:
                Add(TypedFunctions, Kind.Function);
                if (types.Count > 0) Add(Constructors, Kind.Constructor);
                if (language == SyntaxLanguage.Cpp) Add(QualifiedConstructor, Kind.Constructor);
                break;
        }
        return code;

        void Add(Lazy<Regex> rule, Kind kind)
        {
            foreach (Match match in rule.Value.Matches(code))
            {
                var name = match.Groups["name"];
                if (name.Length > 128) continue;
                if (kind == Kind.Constructor && !types.Contains(name.Value) && match.Groups["owner"].Value != name.Value)
                    continue;
                if (kind == Kind.Type) types.Add(name.Value);
                if (!definitions.TryGetValue(name.Value, out var list)) definitions[name.Value] = list = [];
                if (!list.Exists(target => target.Path == path && target.Offset == name.Index))
                    list.Add(new(path, version, name.Index, kind));
            }
        }
    }

    private static Lazy<Regex> Rule(string pattern) => new(() =>
        new(pattern, RegexOptions.Multiline | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100)));

    private static bool IsNameCharacter(char c) => char.IsLetterOrDigit(c) || c is '_' or '$' ||
        char.GetUnicodeCategory(c) is System.Globalization.UnicodeCategory.NonSpacingMark or
            System.Globalization.UnicodeCategory.SpacingCombiningMark or System.Globalization.UnicodeCategory.ConnectorPunctuation;

    private static string MaskLiterals(string source, SyntaxLanguage language)
    {
        var masked = source.ToCharArray();
        bool python = language == SyntaxLanguage.Python;
        bool web = language is SyntaxLanguage.JavaScript or SyntaxLanguage.TypeScript;
        for (int i = 0; i < source.Length;)
        {
            int start = i++;
            char c = source[start];
            char next = i < source.Length ? source[i] : '\0';
            if ((python && c == '#') || (!python && c == '/' && next == '/'))
            {
                while (i < source.Length && source[i] is not ('\r' or '\n')) i++;
            }
            else if (!python && c == '/' && next == '*')
            {
                int depth = 1;
                i++;
                while (i < source.Length && depth > 0)
                {
                    if (i + 1 < source.Length && source[i] == '*' && source[i + 1] == '/') { depth--; i += 2; }
                    else if (language == SyntaxLanguage.Rust && i + 1 < source.Length &&
                        source[i] == '/' && source[i + 1] == '*') { depth++; i += 2; }
                    else i++;
                }
            }
            else if (c is '"' or '\'' || c == '\u0060' && (web || language == SyntaxLanguage.Go))
            {
                // Rust lifetimes and labels start with an apostrophe and have no closing quote.
                if (language == SyntaxLanguage.Rust && c == '\'' && IsNameCharacter(next) &&
                    (i + 1 >= source.Length || source[i + 1] != '\'')) continue;
                bool verbatim = language == SyntaxLanguage.CSharp && start > 0 && source[start - 1] == '@';
                int quotes = 1;
                if ((python && c != '\u0060') || (!web && c == '"' && language is SyntaxLanguage.CSharp or SyntaxLanguage.Java))
                {
                    while (i < source.Length && source[i] == c) { i++; quotes++; }
                    if (quotes < 3) { i = start + 1; quotes = 1; }
                    else if (python || language == SyntaxLanguage.Java) { i = start + 3; quotes = 3; }
                }
                while (i < source.Length)
                {
                    if (!verbatim && c != '\u0060' && source[i] == '\\') { i = Math.Min(source.Length, i + 2); continue; }
                    if (verbatim && source[i] == c && i + 1 < source.Length && source[i + 1] == c) { i += 2; continue; }
                    if (source[i] == c)
                    {
                        int count = 1;
                        while (count < quotes && i + count < source.Length && source[i + count] == c) count++;
                        i += count;
                        if (count == quotes) break;
                        continue;
                    }
                    if (quotes == 1 && !verbatim && c != '\u0060' && source[i] is '\r' or '\n') break;
                    i++;
                }
            }
            else continue;
            for (int j = start; j < i; j++)
                if (masked[j] is not ('\r' or '\n')) masked[j] = ' ';
        }
        // Keep offsets unchanged while making regex line anchors recognize standalone CR.
        for (int i = 0; i < masked.Length; i++)
            if (masked[i] == '\r' && (i + 1 == masked.Length || masked[i + 1] != '\n')) masked[i] = '\n';
        return new(masked);
    }
}
