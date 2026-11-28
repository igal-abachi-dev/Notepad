using Notepad.NeoEdit;
using System;

namespace NotepadAvalonia.Services.Tools;

internal readonly record struct CommentSyntax(string? Line, string? BlockStart = null, string? BlockEnd = null)
{
    internal static CommentSyntax ForLanguage(SyntaxLanguage language, string filename) => language switch
    {
        SyntaxLanguage.CSharp or SyntaxLanguage.JavaScript or SyntaxLanguage.TypeScript or SyntaxLanguage.Go or SyntaxLanguage.C or
            SyntaxLanguage.Cpp or SyntaxLanguage.Rust or SyntaxLanguage.Java or SyntaxLanguage.Kotlin or SyntaxLanguage.Php or
            SyntaxLanguage.Swift or SyntaxLanguage.Dart or SyntaxLanguage.Scala or SyntaxLanguage.ObjectiveC or SyntaxLanguage.Scss or
            SyntaxLanguage.Less or SyntaxLanguage.WindowsResource or SyntaxLanguage.Qml or SyntaxLanguage.Slint => new("//", "/*", "*/"),
        SyntaxLanguage.Json when filename.EndsWith(".jsonc", StringComparison.OrdinalIgnoreCase) => new("//", "/*", "*/"),
        SyntaxLanguage.Python or SyntaxLanguage.Yaml or SyntaxLanguage.Toml or SyntaxLanguage.Elixir or SyntaxLanguage.Shell or
            SyntaxLanguage.Dockerfile or SyntaxLanguage.R or SyntaxLanguage.Perl or SyntaxLanguage.Mojo or SyntaxLanguage.Ruby or
            SyntaxLanguage.Crystal or SyntaxLanguage.DotEnv or SyntaxLanguage.Makefile or SyntaxLanguage.GraphQL => new("#"),
        SyntaxLanguage.PowerShell => new("#", "<#", "#>"),
        SyntaxLanguage.CMake => new("#", "#[[", "]]"),
        SyntaxLanguage.Css => new(null, "/*", "*/"),
        SyntaxLanguage.Html or SyntaxLanguage.Xml or SyntaxLanguage.Markdown or SyntaxLanguage.Svelte or SyntaxLanguage.Vue =>
            new(null, "<!--", "-->"),
        SyntaxLanguage.Batch => new("REM"),
        SyntaxLanguage.Ini or SyntaxLanguage.ModuleDefinition => new(";"),
        SyntaxLanguage.Sql => new("--", "/*", "*/"),
        SyntaxLanguage.TeX or SyntaxLanguage.Matlab => new("%"),
        SyntaxLanguage.VisualBasic => new("'"),
        SyntaxLanguage.Fortran => new("!"),
        SyntaxLanguage.Pascal => new("//", "(*", "*)"),
        SyntaxLanguage.Hcl => new("#", "/*", "*/"),
        SyntaxLanguage.Julia => new("#", "#=", "=#"),
        SyntaxLanguage.Zig => new("//"),
        SyntaxLanguage.Lua => new("--", "--[[", "]]"),
        SyntaxLanguage.Nim => new("#", "#[", "]#"),
        SyntaxLanguage.Elm => new("--", "{-", "-}"),
        SyntaxLanguage.Jinja => new(null, "{#", "#}"),
        _ => default
    };
}
