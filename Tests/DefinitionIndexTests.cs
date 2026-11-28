using Notepad.NeoEdit;
using NotepadAvalonia.Services.Navigation;
using System;
using Xunit;

namespace NotepadAvalonia.Tests;

public sealed class DefinitionIndexTests
{
    [Theory]
    [InlineData(SyntaxLanguage.CSharp, "class Runner { public static void Start() {} void Test() { Start(); } }", "Start")]
    [InlineData(SyntaxLanguage.Java, "class Runner { public static void start() {} void test() { start(); } }", "start")]
    [InlineData(SyntaxLanguage.C, "int run(void) { return 0; }\nint main(void) { return run(); }", "run")]
    [InlineData(SyntaxLanguage.Cpp, "int run() noexcept { return 0; }\nint main() { return run(); }", "run")]
    [InlineData(SyntaxLanguage.JavaScript, "export function greet() {}\ngreet();", "greet")]
    [InlineData(SyntaxLanguage.TypeScript, "const greet = (name: string) => name;\ngreet('there');", "greet")]
    [InlineData(SyntaxLanguage.Python, "async def greet() -> None:\r    pass\r\ngreet()", "greet")]
    [InlineData(SyntaxLanguage.Go, "func (x Worker) Run() {}\nfunc main() { worker.Run() }", "Run")]
    [InlineData(SyntaxLanguage.Rust, "fn run<'a>(s: &'a str) {}\nfn main() { run(\"\"); }", "run")]
    public void Find_GoesFromACallToTheUniqueDeclaration(SyntaxLanguage language, string source, string symbol)
    {
        var index = Assert.IsType<DefinitionIndex>(DefinitionIndex.Build(source, null, language, false, default));
        int call = source.LastIndexOf(symbol, StringComparison.Ordinal);
        var link = Assert.IsType<DefinitionIndex.Link>(index.Find(call + 1));
        Assert.Equal((call, symbol.Length), (link.Start, link.Length));
        Assert.Equal(source.IndexOf(symbol, StringComparison.Ordinal), link.Definition.Offset);
        Assert.Null(index.Find(link.Definition.Offset));
    }

    [Fact]
    public void Find_UsesExplicitConstructorAndRejectsAmbiguousOverloads()
    {
        const string source = """
            class Worker {
                public Worker() {}
                void Run() {}
                void Run(int value) {}
                void Test() { var worker = new Worker(); worker.Run(); }
            }
            """;
        var index = Assert.IsType<DefinitionIndex>(DefinitionIndex.Build(source, null, SyntaxLanguage.CSharp, false, default));
        var target = Assert.IsType<DefinitionIndex.Link>(index.Find(source.LastIndexOf("Worker", StringComparison.Ordinal))).Definition;
        Assert.Equal(DefinitionIndex.Kind.Constructor, target.Kind);
        Assert.Equal(source.IndexOf("Worker()", StringComparison.Ordinal), target.Offset);
        Assert.Null(index.Find(source.LastIndexOf("Run", StringComparison.Ordinal)));
    }

    [Fact]
    public void Find_IgnoresCommentsStringsAndMarksNoFalseDefinitions()
    {
        const string source = """"
            // void Run() {}
            /* void Run() {} */
            class Worker {
                string Sample = """
                    void Run() {}
                    Run()
                    """;
                void Run() {}
                void Test() { Run(); }
            }
            """";
        var index = Assert.IsType<DefinitionIndex>(DefinitionIndex.Build(source, null, SyntaxLanguage.CSharp, false, default));
        int call = source.LastIndexOf("Run", StringComparison.Ordinal);
        Assert.Equal(source.LastIndexOf("void Run", StringComparison.Ordinal) + 5, index.Find(call)?.Definition.Offset);
        Assert.Null(index.Find(source.IndexOf("Run", StringComparison.Ordinal)));
        Assert.Null(index.Find(source.IndexOf("Run()\n", StringComparison.Ordinal)));
    }
}
