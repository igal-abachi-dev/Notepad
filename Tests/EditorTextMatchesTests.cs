using Notepad.NeoEdit;
using System;
using Xunit;

namespace Notepad.Tests;

public class EditorTextMatchesTests
{
    [Fact]
    public void Brackets_HandleNestingAndIgnoreCommonStringsAndComments()
    {
        const string text = "if (list[0] == \")\") { /* } */ Call(); // }\r\n}";
        int open = text.IndexOf('{'), close = text.LastIndexOf('}');
        var expected = new EditorTextMatches.Pair((open, 1), (close, 1));
        Assert.Equal(expected, EditorTextMatches.FindPair(text, open, SyntaxLanguage.CSharp));
        Assert.Equal(expected, EditorTextMatches.FindPair(text, close + 1, SyntaxLanguage.CSharp));
        Assert.Null(EditorTextMatches.FindPair(text, text.IndexOf("/*", StringComparison.Ordinal) + 3, SyntaxLanguage.CSharp));
        int stringBracket = text.IndexOf("\")\"", StringComparison.Ordinal) + 1;
        Assert.Null(EditorTextMatches.FindPair(text, stringBracket, SyntaxLanguage.CSharp));
        Assert.Null(EditorTextMatches.FindPair("([)]", 0, SyntaxLanguage.Plain));
    }

    [Fact]
    public void XmlTags_MatchNestedNamesAcrossLinesAndSkipCommentsAndSelfClosingTags()
    {
        const string text = "<a:root note=\"1 > 0\">\n<!-- </a:root> -->\n<a:root><item/></a:root>\n</a:root>";
        var outer = new EditorTextMatches.Pair((1, 6), (text.LastIndexOf("</a:root>", StringComparison.Ordinal) + 2, 6));
        Assert.Equal(outer, EditorTextMatches.FindPair(text, text.IndexOf("note", StringComparison.Ordinal), SyntaxLanguage.Xml));
        int innerOpen = text.IndexOf("<a:root><item", StringComparison.Ordinal);
        int innerClose = text.IndexOf("</a:root>\n", StringComparison.Ordinal);
        Assert.Equal(new EditorTextMatches.Pair((innerOpen + 1, 6), (innerClose + 2, 6)),
            EditorTextMatches.FindPair(text, innerClose + 2, SyntaxLanguage.Xml));
        Assert.Null(EditorTextMatches.FindPair(text, text.IndexOf("<item", StringComparison.Ordinal) + 1, SyntaxLanguage.Xml));
        Assert.Null(EditorTextMatches.FindPair("<Item></item>", 1, SyntaxLanguage.Xml));
    }

    [Fact]
    public void HtmlTags_HandleCaseVoidTagsAndRawScriptContents()
    {
        const string text = "<MAIN><img src='a>z'><script>const x = '</main><main>';</script><div/></main>";
        Assert.Equal(new EditorTextMatches.Pair((1, 4), (text.LastIndexOf("</main>", StringComparison.Ordinal) + 2, 4)),
            EditorTextMatches.FindPair(text, 1, SyntaxLanguage.Html));
        Assert.Null(EditorTextMatches.FindPair(text, text.IndexOf("img", StringComparison.Ordinal), SyntaxLanguage.Html));
    }

    [Fact]
    public void Occurrences_UseExactTextAndExcludeTheActiveSelection()
    {
        Assert.Equal(new[] { (12, 3), (20, 3) }, EditorTextMatches.Occurrences("cat Cat cat CAT cat", "cat", 4, 4));
        Assert.Equal(new[] { (3, 2) }, EditorTextMatches.Occurrences("aaaaa", "aa", 0, 1));
        Assert.Equal(new[] { (5, 2) }, EditorTextMatches.Occurrences("a\nb a\nb", "\nb", 0, 1));
    }
}
