using System;
using System.Collections.Generic;

namespace Notepad.NeoEdit;

internal static class EditorTextMatches
{
    private const string Brackets = "()[]{}";
    private static readonly HashSet<string> HtmlVoidTags = new(StringComparer.OrdinalIgnoreCase)
    {
        "area", "base", "br", "col", "embed", "hr", "img", "input", "link", "meta", "param", "source", "track", "wbr"
    };
    internal readonly record struct Pair((int Start, int Length) First, (int Start, int Length) Second);
    private readonly record struct Tag(int Start, int End, int NameStart, string Name);

    internal static IReadOnlyList<(int Start, int Length)> Occurrences(string view, string selected,
        int viewStart, int selectionStart)
    {
        if (selected.Length == 0) return [];
        var result = new List<(int, int)>();
        int position = 0;
        while (result.Count < 256 && (position = view.IndexOf(selected, position, StringComparison.Ordinal)) >= 0)
        {
            int start = viewStart + position;
            int end = start + selected.Length;
            if (end <= selectionStart || start >= selectionStart + selected.Length)
            {
                result.Add((start, selected.Length));
                position += selected.Length;
            }
            else position = Math.Min(view.Length, selectionStart + selected.Length - viewStart);
        }
        return result;
    }

    internal static bool IsNearBracket(ReadOnlySpan<char> text) => text.IndexOfAny("()[]{}") >= 0;

    internal static bool IsMarkup(SyntaxLanguage language) => language is SyntaxLanguage.Html or SyntaxLanguage.Xml;

    internal static Pair? FindPair(string text, int caret, SyntaxLanguage language)
    {
        if (IsMarkup(language))
            return FindTags(text, caret, html: language == SyntaxLanguage.Html);
        return FindBrackets(text, caret, language);
    }

    private static Pair? FindBrackets(string text, int caret, SyntaxLanguage language)
    {
        var stack = new Stack<(int Index, int Kind)>();
        bool code = language is not (SyntaxLanguage.Plain or SyntaxLanguage.Markdown or SyntaxLanguage.Log);
        bool slashComments = language is SyntaxLanguage.C or SyntaxLanguage.Cpp or SyntaxLanguage.CSharp or SyntaxLanguage.JavaScript or
            SyntaxLanguage.TypeScript or SyntaxLanguage.Java or SyntaxLanguage.Go or SyntaxLanguage.Rust or SyntaxLanguage.Kotlin or
            SyntaxLanguage.Swift or SyntaxLanguage.Php or SyntaxLanguage.Dart or SyntaxLanguage.Scala or SyntaxLanguage.ObjectiveC or
            SyntaxLanguage.Qml or SyntaxLanguage.Slint or SyntaxLanguage.Zig or SyntaxLanguage.Hcl;
        bool hashComments = language is SyntaxLanguage.Python or SyntaxLanguage.Shell or SyntaxLanguage.PowerShell or SyntaxLanguage.Ruby or
            SyntaxLanguage.Perl or SyntaxLanguage.R or SyntaxLanguage.Yaml or SyntaxLanguage.Toml or SyntaxLanguage.Nim or SyntaxLanguage.Hcl;
        bool dashComments = language is SyntaxLanguage.Sql or SyntaxLanguage.Lua or SyntaxLanguage.Elm;
        Pair? left = null;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            char next = i + 1 < text.Length ? text[i + 1] : '\0';
            if ((slashComments && c == '/' && next == '/') || (hashComments && c == '#') || (dashComments && c == '-' && next == '-'))
            {
                int end = text.AsSpan(i).IndexOfAny('\r', '\n');
                if (end < 0) break;
                i += end;
                continue;
            }
            if ((slashComments || language is SyntaxLanguage.Css or SyntaxLanguage.Sql) && c == '/' && next == '*')
            {
                i = SkipThrough(text, i + 2, "*/") - 1;
                continue;
            }
            if (code && (c is '"' or '\u0060' || c == '\'' && (i == 0 || !IsNameChar(text[i - 1]))))
            {
                i = FindQuoteEnd(text, i, escapes: true);
                continue;
            }
            int kind = Brackets.IndexOf(c);
            if (kind < 0) continue;
            if ((kind & 1) == 0)
                stack.Push((i, kind));
            else if (stack.TryPop(out var open))
            {
                if (open.Kind + 1 != kind)
                {
                    stack.Clear();
                    continue;
                }
                var pair = new Pair((open.Index, 1), (i, 1));
                if (open.Index == caret || i == caret) return pair;
                if (open.Index == caret - 1 || i == caret - 1) left = pair;
            }
        }
        return left;
    }

    private static Pair? FindTags(string text, int caret, bool html)
    {
        var stack = new Stack<Tag>();
        var comparison = html ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        Pair? adjacent = null;
        for (int i = 0; i < text.Length;)
        {
            if (text[i] != '<' || i + 1 >= text.Length)
            {
                i++;
                continue;
            }
            if (text.AsSpan(i).StartsWith("<!--", StringComparison.Ordinal))
                i = SkipThrough(text, i + 4, "-->");
            else if (text.AsSpan(i).StartsWith("<![CDATA[", StringComparison.Ordinal))
                i = SkipThrough(text, i + 9, "]]>");
            else if (text[i + 1] == '?')
                i = SkipThrough(text, i + 2, "?>");
            else if (text[i + 1] == '!')
                i = FindTagEnd(text, i + 2, declaration: true) + 1;
            else
            {
                bool closing = text[i + 1] == '/';
                int nameStart = i + (closing ? 2 : 1);
                if (nameStart >= text.Length || !(char.IsLetter(text[nameStart]) || text[nameStart] is '_' or ':'))
                {
                    i++;
                    continue;
                }
                int nameEnd = nameStart + 1;
                while (nameEnd < text.Length && IsNameChar(text[nameEnd])) nameEnd++;
                if (nameEnd == text.Length || !(char.IsWhiteSpace(text[nameEnd]) || text[nameEnd] is '>' or '/'))
                {
                    i = nameEnd;
                    continue;
                }
                int end = FindTagEnd(text, nameEnd);
                if (end == text.Length) break;
                if (text[end] != '>')
                {
                    i = end;
                    continue;
                }
                var tag = new Tag(i, end + 1, nameStart, text[nameStart..nameEnd]);
                i = tag.End;
                if (html && HtmlVoidTags.Contains(tag.Name) || text[end - 1] == '/') continue;
                if (!closing)
                {
                    stack.Push(tag);
                    if (html && tag.Name.ToLowerInvariant() is "script" or "style" or "textarea" or "title")
                    {
                        string closer = "</" + tag.Name;
                        while ((i = text.IndexOf(closer, i, comparison)) >= 0 &&
                            i + closer.Length < text.Length && IsNameChar(text[i + closer.Length]))
                            i += closer.Length;
                        if (i < 0) break;
                    }
                    continue;
                }

                while (stack.TryPop(out var open))
                {
                    if (open.Name.Equals(tag.Name, comparison))
                    {
                        var pair = new Pair((open.NameStart, open.Name.Length), (tag.NameStart, tag.Name.Length));
                        if (caret >= open.Start && caret < open.End || caret >= tag.Start && caret < tag.End) return pair;
                        if (caret == open.End || caret == tag.End) adjacent = pair;
                        break;
                    }
                    if (!html)
                    {
                        stack.Clear();
                        break;
                    }
                }
            }
        }
        return adjacent;
    }

    private static bool IsNameChar(char c) => char.IsLetterOrDigit(c) || c is '_' or ':' or '-' or '.';

    private static int FindTagEnd(string text, int start, bool declaration = false)
    {
        int brackets = 0;
        for (int i = start; i < text.Length; i++)
        {
            switch (text[i])
            {
                case '\'' or '"':
                    i = FindQuoteEnd(text, i, escapes: false);
                    break;
                case '[' when declaration: brackets++; break;
                case ']' when declaration && brackets > 0: brackets--; break;
                case '>' when brackets == 0:
                case '<' when !declaration:
                    return i;
            }
        }
        return text.Length;
    }

    private static int FindQuoteEnd(string text, int start, bool escapes)
    {
        char quote = text[start];
        for (int i = start + 1; i < text.Length; i++)
        {
            if (escapes && text[i] == '\\') i++;
            else if (text[i] == quote) return i;
            else if (escapes && quote != '\u0060' && text[i] is '\r' or '\n') return i;
        }
        return text.Length;
    }

    private static int SkipThrough(string text, int start, string terminator)
    {
        int end = text.IndexOf(terminator, start, StringComparison.Ordinal);
        return end < 0 ? text.Length : end + terminator.Length;
    }
}
