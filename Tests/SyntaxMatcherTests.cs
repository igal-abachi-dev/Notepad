using Avalonia.Media;
using Notepad.NeoEdit;
using System.Linq;
using Xunit;

namespace Notepad.Tests;

public class SyntaxMatcherTests
{
    [Theory]
    [InlineData("settings.INI", SyntaxLanguage.Ini, "[server]")]
    [InlineData(".editorconfig", SyntaxLanguage.Ini, "indent_size = 4")]
    [InlineData("Cargo.lock", SyntaxLanguage.Toml, "[[package]]")]
    [InlineData("compose.yml", SyntaxLanguage.Yaml, "  image: app")]
    [InlineData("README.md", SyntaxLanguage.Markdown, "# Getting started")]
    [InlineData("app.log.1", SyntaxLanguage.Log, "2026-11-28T12:01:03.123Z INFO 192.168.1.1")]
    [InlineData("sample.csx", SyntaxLanguage.CSharp, "public int count = 1;")]
    [InlineData("sample.pyi", SyntaxLanguage.Python, "def run() -> None:")]
    [InlineData("worker.mjs", SyntaxLanguage.JavaScript, "const fn = x => x;")]
    [InlineData("sample.tsx", SyntaxLanguage.TypeScript, "interface Options { value: string }")]
    [InlineData("main.go", SyntaxLanguage.Go, "package main")]
    [InlineData("main.c", SyntaxLanguage.C, "int main(void)")]
    [InlineData("api.hpp", SyntaxLanguage.Cpp, "template<class T>")]
    [InlineData("lib.rs", SyntaxLanguage.Rust, "pub fn run() -> usize {")]
    [InlineData("Main.java", SyntaxLanguage.Java, "public record Item(int id) {}")]
    [InlineData("build.gradle.kts", SyntaxLanguage.Kotlin, "val name = 1")]
    [InlineData("app.exs", SyntaxLanguage.Elixir, "defmodule App do")]
    [InlineData("site.xhtml", SyntaxLanguage.Html, "<p class=\"entry\">")]
    [InlineData("Editor.axaml", SyntaxLanguage.Xml, "<Window Width=\"100\">")]
    [InlineData("site.css", SyntaxLanguage.Css, "color: #123456;")]
    [InlineData("query.sql", SyntaxLanguage.Sql, "select 1")]
    [InlineData("Dockerfile.dev", SyntaxLanguage.Dockerfile, "FROM debian:12")]
    [InlineData("CMakeLists.txt", SyntaxLanguage.CMake, "add_library(app STATIC app.c)")]
    [InlineData(".zshrc", SyntaxLanguage.Shell, "export TMPDIR=\"/tmp\"")]
    [InlineData("setup.psm1", SyntaxLanguage.PowerShell, "$name = Get-Date")]
    [InlineData("script.PS1", SyntaxLanguage.PowerShell, "pwsh -NoProfile -File $script")]
    [InlineData("build.cmd", SyntaxLanguage.Batch, "echo %PATH%")]
    [InlineData("build.BAT", SyntaxLanguage.Batch, "echo %PATH%")]
    [InlineData("paper.tex", SyntaxLanguage.TeX, "\\section{Intro}")]
    public void LanguageDetection_UsesFilenameAndBuildsRulesForThatLanguage(string path, SyntaxLanguage language, string line)
    {
        Assert.Equal(language, SyntaxMatcher.DetectLanguage(path));
        Assert.NotEmpty(SyntaxMatcher.GetOverrides(line, language, Typeface.Default, EditorFontFeatures.ForLigatures(true), 16, dark: false)!);
    }

    [Theory]
    [InlineData(".Rprofile", SyntaxLanguage.R, "options(useFancyQuotes = FALSE)", "FALSE")]
    [InlineData("Module.bas", SyntaxLanguage.VisualBasic, "pRiVaTe sUb Start()", "sUb")]
    [InlineData("index.phtml", SyntaxLanguage.Php, "<?php echo $name;", "$name")]
    [InlineData("fixed.FOR", SyntaxLanguage.FortranFixed, "c contents", "c contents")]
    [InlineData("free.F90", SyntaxLanguage.Fortran, "contains ! details", "! details")]
    [InlineData("Data.pm", SyntaxLanguage.Perl, "my $name = 'value';", "$name")]
    [InlineData("plot.m", SyntaxLanguage.Matlab, "M = A' + B; % transpose", "% transpose")]
    [InlineData("boot.S", SyntaxLanguage.Assembly, "  mov x0, #42", "#42")]
    [InlineData("view.swift", SyntaxLanguage.Swift, "  var title: String", "String")]
    [InlineData("Project.dpr", SyntaxLanguage.Pascal, "  WRITELN($FE);", "$FE")]
    [InlineData("prod.auto.tfvars", SyntaxLanguage.Hcl, "instance-type = \"standard\"", "instance-type")]
    [InlineData("app.dart", SyntaxLanguage.Dart, "late final String name;", "String")]
    [InlineData("signal.jl", SyntaxLanguage.Julia, "@time compute()", "@time")]
    [InlineData("main.mojo", SyntaxLanguage.Mojo, "fn example() raises:", "raises")]
    [InlineData("main.🔥", SyntaxLanguage.Mojo, "var count = 1", "var")]
    [InlineData("main.zig", SyntaxLanguage.Zig, "const x: u32 = 42;", "u32")]
    [InlineData("Gemfile", SyntaxLanguage.Ruby, "  gem 'rails'", "'rails'")]
    [InlineData("component.luau", SyntaxLanguage.Lua, "local value = nil", "nil")]
    [InlineData("build.sbt", SyntaxLanguage.Scala, "val label: String", "String")]
    [InlineData("View.mm", SyntaxLanguage.ObjectiveC, "  NSLog(@\"object\");", "@\"object\"")]
    [InlineData("build.nims", SyntaxLanguage.Nim, "proc example() {.inline.} =", "{.inline.}")]
    [InlineData("App.elm", SyntaxLanguage.Elm, "module App exposing (main)", "exposing")]
    [InlineData("app.cr", SyntaxLanguage.Crystal, "struct Data", "struct")]
    [InlineData("styles.scss", SyntaxLanguage.Scss, "$brand: #123456;", "$brand")]
    [InlineData("styles.less", SyntaxLanguage.Less, ".btn { color: @{variant}; }", "@{variant}")]
    [InlineData(".env.production.local", SyntaxLanguage.DotEnv, "URL=https://example.org", "URL")]
    [InlineData("GNUmakefile", SyntaxLanguage.Makefile, "all: $(OBJECTS)", "$(OBJECTS)")]
    [InlineData("schema.graphqls", SyntaxLanguage.GraphQL, "type User { id: ID! }", "ID")]
    [InlineData("search.regexp", SyntaxLanguage.Regex, @"^\p{L}+$", @"\p{L}")]
    [InlineData("notepad.rc", SyntaxLanguage.WindowsResource, "ID_MENUBAR MENU", "MENU")]
    [InlineData("nlsfind.def", SyntaxLanguage.ModuleDefinition, "EXPORTS ; entry points", "EXPORTS")]
    [InlineData(".gitignore", SyntaxLanguage.GitIgnore, "!**/[a-z].bin", "[a-z]")]
    [InlineData("Main.qml", SyntaxLanguage.Qml, "property string title: \"Main\"", "property")]
    [InlineData("main.slint", SyntaxLanguage.Slint, "component Main inherits Window", "inherits")]
    [InlineData("Layout.astro", SyntaxLanguage.Astro, "<Page client:load>{title}</Page>", "client:load")]
    [InlineData("Page.astro", SyntaxLanguage.Astro, "const { title } = Astro.props;", "const")]
    [InlineData("Page.svelte", SyntaxLanguage.Svelte, "{#each items as item}", "{#each")]
    [InlineData("Page.svelte", SyntaxLanguage.Svelte, "let selected = $state(0);", "$state")]
    [InlineData("Page.vue", SyntaxLanguage.Vue, "<a :href=\"url\">{{ label }}</a>", ":href")]
    [InlineData("layout.jinja", SyntaxLanguage.Jinja, "{% for item in items %}", "{% for item in items %}")]
    [InlineData("chat.jinja", SyntaxLanguage.Jinja, "<|bos|>{% for item in items %}<|end|>", "{% for item in items %}")]
    [InlineData("Core.sln", SyntaxLanguage.Solution, "    GlobalSection(ProjectConfigurationPlatforms) = postSolution", "GlobalSection")]
    [InlineData("fix.patch", SyntaxLanguage.Diff, "+    return value;", "+    return value;")]
    public void AdditionalRules_HighlightDistinctTokens(string path, SyntaxLanguage language, string line, string token)
    {
        Assert.Equal(language, SyntaxMatcher.DetectLanguage(path));
        var spans = SyntaxMatcher.GetOverrides(line, language, Typeface.Default, EditorFontFeatures.ForLigatures(true),
            16, dark: false)!;
        Assert.Contains(spans, span => line.Substring(span.Start, span.Length) == token);
    }

    [Theory]
    [InlineData("signal.m", "% smooth signal\nx = smooth(y);", SyntaxLanguage.Matlab)]
    [InlineData("signal.m", "%{\n@interface Example\n%}\nx = y;", SyntaxLanguage.Matlab)]
    [InlineData("MyView.M", "\uFEFF// API\r#import <AppKit/AppKit.h>\r@implementation MyView", SyntaxLanguage.ObjectiveC)]
    [InlineData("Plain.m", "\n@interface MyView : NSView", SyntaxLanguage.ObjectiveC)]
    [InlineData("Module.cls", "VERSION 1.0 CLASS\r\nBEGIN\r\nEND", SyntaxLanguage.VisualBasic)]
    [InlineData("paper.cls", "\\ProvidesClass{paper}", SyntaxLanguage.TeX)]
    [InlineData(".metadata", "# This file tracks properties of this Flutter project.\r\nversion:\r\n", SyntaxLanguage.Yaml)]
    public void LanguageDetection_DisambiguatesSharedExtensionsUsingSourceMarkers(
        string file, string prefix, SyntaxLanguage language) =>
        Assert.Equal(language, SyntaxMatcher.DetectLanguage(file, prefix));

    [Theory]
    [InlineData("FolderProfile.pubxml", SyntaxLanguage.Xml)]
    [InlineData("plugin.vcxproj.filters", SyntaxLanguage.Xml)]
    [InlineData("CleanMachine.wsb", SyntaxLanguage.Xml)]
    [InlineData(".npmrc", SyntaxLanguage.Ini)]
    [InlineData(".prettierignore", SyntaxLanguage.GitIgnore)]
    [InlineData("Query.CPPM", SyntaxLanguage.Cpp)]
    [InlineData(".clang-format", SyntaxLanguage.Yaml)]
    [InlineData("SDK.Regular.globalconfig", SyntaxLanguage.Ini)]
    [InlineData("notebook.ipynb", SyntaxLanguage.Json)]
    [InlineData("main.tf.json", SyntaxLanguage.Json)]
    [InlineData("terraform.tfstate.backup", SyntaxLanguage.Json)]
    [InlineData(".envrc", SyntaxLanguage.Shell)]
    [InlineData(".env.js", SyntaxLanguage.JavaScript)]
    [InlineData("go.work.sum", SyntaxLanguage.Go)]
    [InlineData("LICENSE", SyntaxLanguage.Plain)]
    [InlineData("data.txt", SyntaxLanguage.Plain)]
    public void LanguageDetection_RecognizesAliasesAndLeavesUnstructuredTextPlain(string file, SyntaxLanguage language) =>
        Assert.Equal(language, SyntaxMatcher.DetectLanguage(file));

    [Fact]
    public void LogHighlighting_SeparatesTimestampSeverityAddressesAndStackFrames()
    {
        var features = EditorFontFeatures.ForLigatures(true);
        const string line = "2026-11-28T12:01:03.123Z INFO WARN ERROR 192.168.1.1 2001:db8::1";
        var spans = SyntaxMatcher.GetOverrides(line, SyntaxLanguage.Log, Typeface.Default, features, 16, dark: false)!;
        Assert.Equal(new[] { "2026-11-28T12:01:03.123Z", "INFO", "WARN", "ERROR", "192.168.1.1", "2001:db8::1" },
            spans.Select(span => line.Substring(span.Start, span.Length)));
        Assert.Equal(3, spans.Skip(1).Take(3).Select(span => span.Value.ForegroundBrush).Distinct().Count());
        const string frame = "  at App.Server.Run() in Server.cs:line 15";
        Assert.Equal(frame.Length, Assert.Single(SyntaxMatcher.GetOverrides(frame, SyntaxLanguage.Log,
            Typeface.Default, features, 16, dark: false)!).Length);
    }

    [Fact]
    public void StyleRuns_MergeIdenticalNeighborsAndShareTheBaseShapingFeatures()
    {
        var features = EditorFontFeatures.ForLigatures(false);
        var spans = SyntaxMatcher.GetOverrides("<a>text</a><b p=\"1\"/>", SyntaxLanguage.Xml, Typeface.Default,
            features, 16, dark: false)!;
        Assert.Collection(spans,
            span => Assert.Equal((0, 3), (span.Start, span.Length)),
            span => Assert.Equal((7, 6), (span.Start, span.Length)),
            span => Assert.Equal((16, 3), (span.Start, span.Length)),
            span => Assert.Equal((19, 2), (span.Start, span.Length)));
        Assert.All(spans, span => Assert.Same(features, span.Value.FontFeatures));
        Assert.NotSame(spans[2].Value.ForegroundBrush, spans[3].Value.ForegroundBrush);
    }
}
