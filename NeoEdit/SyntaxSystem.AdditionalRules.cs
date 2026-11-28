using System;

namespace Notepad.NeoEdit;

internal static partial class SyntaxMatcher
{
    private static Highlighter? GetAdditionalRules(SyntaxLanguage language) => language switch
    {
        SyntaxLanguage.R => R.Value,
        SyntaxLanguage.VisualBasic => VisualBasic.Value,
        SyntaxLanguage.Php => Php.Value,
        SyntaxLanguage.Fortran => Fortran.Value,
        SyntaxLanguage.FortranFixed => FortranFixed.Value,
        SyntaxLanguage.Perl => Perl.Value,
        SyntaxLanguage.Matlab => Matlab.Value,
        SyntaxLanguage.Assembly => Assembly.Value,
        SyntaxLanguage.Swift => Swift.Value,
        SyntaxLanguage.Pascal => Pascal.Value,
        SyntaxLanguage.Hcl => Hcl.Value,
        SyntaxLanguage.Dart => Dart.Value,
        SyntaxLanguage.Julia => Julia.Value,
        SyntaxLanguage.Mojo => Mojo.Value,
        SyntaxLanguage.Zig => Zig.Value,
        SyntaxLanguage.Ruby => Ruby.Value,
        SyntaxLanguage.Lua => Lua.Value,
        SyntaxLanguage.Scala => Scala.Value,
        SyntaxLanguage.ObjectiveC => ObjectiveC.Value,
        SyntaxLanguage.Nim => Nim.Value,
        SyntaxLanguage.Elm => Elm.Value,
        SyntaxLanguage.Crystal => Crystal.Value,
        SyntaxLanguage.Scss => Scss.Value,
        SyntaxLanguage.Less => Less.Value,
        SyntaxLanguage.DotEnv => DotEnv.Value,
        SyntaxLanguage.Makefile => Makefile.Value,
        SyntaxLanguage.GraphQL => GraphQL.Value,
        SyntaxLanguage.Regex => RegularExpression.Value,
        SyntaxLanguage.WindowsResource => WindowsResource.Value,
        SyntaxLanguage.ModuleDefinition => ModuleDefinition.Value,
        SyntaxLanguage.GitIgnore => GitIgnore.Value,
        SyntaxLanguage.Qml => Qml.Value,
        SyntaxLanguage.Slint => Slint.Value,
        SyntaxLanguage.Astro => Astro.Value,
        SyntaxLanguage.Jinja => Jinja.Value,
        SyntaxLanguage.Solution => Solution.Value,
        SyntaxLanguage.Diff => Diff.Value,
        SyntaxLanguage.Svelte => Svelte.Value,
        SyntaxLanguage.Vue => Vue.Value,
        _ => null
    };

    private static string IgnoreCaseWords(string alternatives) => "(?i:" + Words(alternatives) + ")";

    private static readonly Lazy<Highlighter> R = new(() => Build(
        (Token.Comment, "#.*$"), (Token.String, Quoted + "|" + Backtick),
        (Token.Keyword, Words("function|if|else|repeat|while|for|in|next|break")),
        (Token.Type, Words("TRUE|FALSE|NULL|Inf|NaN|NA|NA_integer_|NA_real_|NA_complex_|NA_character_")),
        (Token.Number, @"\b(?:0[xX][0-9A-Fa-f]+|\d+(?:\.\d*)?(?:[eE][+-]?\d+)?)[Li]?\b")));

    private static readonly Lazy<Highlighter> VisualBasic = new(() => Build(
        (Token.Comment, @"'.*$|(?i:\bREM(?=[ \t]|$).*$)"),
        (Token.String, @"\x22(?:\x22\x22|[^\x22])*\x22"),
        (Token.Keyword, IgnoreCaseWords("dim|redim|as|sub|function|property|end|class|module|namespace|imports|public|private|friend|protected|shared|byref|byval|call|if|then|else|elseif|select|case|for|each|in|next|do|loop|while|wend|until|exit|return|try|catch|finally|throw|on|error|goto|with|set|let|new|option|explicit|attribute|const")),
        (Token.Type, IgnoreCaseWords("boolean|byte|char|date|decimal|double|integer|long|object|short|single|string|variant")),
        (Token.Number, @"(?i:&[HOB][0-9A-F]+)\b|" + Number + "|" + IgnoreCaseWords("true|false|nothing|empty|null"))));

    private static readonly Lazy<Highlighter> Php = new(() => Build(
        (Token.Comment, @"#(?!\[).*$|" + SlashComment), (Token.String, Quoted + "|" + Backtick),
        (Token.Keyword, @"<\?(?:php\b|=)?|\?>|" +
            IgnoreCaseWords("function|fn|class|interface|trait|enum|extends|implements|namespace|use|public|private|protected|static|readonly|abstract|final|new|const|return|echo|print|if|else|elseif|foreach|for|while|match|switch|case|default|try|catch|finally|throw|require|require_once|include|include_once|yield")),
        (Token.Type, ScriptVariable + "|" + IgnoreCaseWords("int|float|string|bool|array|object|callable|iterable|mixed|never|void")),
        (Token.Number, Number + "|" + IgnoreCaseWords("true|false|null"))));

    private static readonly Lazy<Highlighter> Fortran = new(() => FortranRules("!.*$"));
    private static readonly Lazy<Highlighter> FortranFixed = new(() => FortranRules(@"^[cC*].*$|!.*$"));

    private static Highlighter FortranRules(string comments) => Build(
        (Token.Comment, comments),
        (Token.String, @"'(?:''|[^'])*'|\x22(?:\x22\x22|[^\x22])*\x22"),
        (Token.Keyword, IgnoreCaseWords("program|module|submodule|subroutine|function|contains|end|enddo|endif|endprogram|endfunction|endsubroutine|endselect|use|only|implicit|none|parameter|intent|dimension|allocate|deallocate|call|result|return|if|then|else|select|case|do|while|exit|cycle|stop|print|read|write|format|interface|procedure|pure|elemental")),
        (Token.Type, IgnoreCaseWords("integer|real|double precision|complex|logical|character|type|class")),
        (Token.Number, @"(?i:\.(?:true|false)\.)|\b\d+(?:\.\d*)?(?:[eEdD][+-]?\d+)?(?:_[A-Za-z0-9_]+)?(?!\w)"));

    private static readonly Lazy<Highlighter> Perl = new(() => Build(
        (Token.Comment, "#.*$"), (Token.String, Quoted + "|" + Backtick),
        (Token.Keyword, Words("package|sub|my|our|local|state|use|no|require|if|elsif|else|unless|while|until|for|foreach|given|when|return|next|last|redo|die|warn|print|say|undef")),
        (Token.Type, @"[$@%](?:\{[^}]*\}|[A-Za-z_]\w*(?:::\w+)*|\d+|[!?_])"), (Token.Number, Number)));

    private static readonly Lazy<Highlighter> Matlab = new(() => Build(
        (Token.Comment, "%.*$"), (Token.String, @"(?<![\w)\].])'(?:''|[^'])*'|\x22(?:\x22\x22|[^\x22])*\x22"),
        (Token.Keyword, Words("function|classdef|properties|methods|events|enumeration|arguments|if|elseif|else|switch|case|otherwise|for|parfor|while|break|continue|end|return|try|catch|global|persistent|spmd|import")),
        (Token.Type, Words("true|false|Inf|NaN")), (Token.Number, Number)));

    private static readonly Lazy<Highlighter> Assembly = new(() => Build(
        (Token.Comment, @"//.*$|;.*$|^[ \t]*#(?:[ \t].*|$)"),
        (Token.String, Quoted),
        (Token.Type, @"(?<!\w)[.@]?[A-Za-z_.$][\w.$]*(?=:)"),
        (Token.Keyword, @"[.%][A-Za-z_]\w*|\#[A-Za-z_]\w*|" +
            IgnoreCaseWords("section|segment|global|extern|bits|align|equ|db|dw|dd|dq|proc|endp|mov|movq|movl|movzx|lea|push|pop|add|sub|mul|imul|div|idiv|inc|dec|neg|cmp|test|xor|and|or|nop|call|ret|jmp|je|jne|jz|jnz|ldr|str|adr|adrp|ldp|stp|bl|bx|svc|ecall|jal|jalr|addi|lui")),
        (Token.Type, IgnoreCaseWords("rax|rbx|rcx|rdx|rsi|rdi|rsp|rbp|eax|ebx|ecx|edx|esi|edi|esp|ebp|ax|bx|cx|dx|sp|lr|pc") +
            @"|(?i:\b(?:[rxwv][0-9]{1,2}|[xyz]mm[0-9]{1,2})\b)"),
        (Token.Number, @"(?:#|\$)?\b(?:0[xX][0-9A-Fa-f]+|[0-9][0-9A-Fa-f]*[hH]|\d+)\b")));

    private static readonly Lazy<Highlighter> Swift = new(() => CLike(
        "import|let|var|func|struct|class|actor|enum|protocol|extension|associatedtype|typealias|init|deinit|subscript|if|else|guard|switch|case|where|default|for|in|while|repeat|break|continue|return|throw|throws|rethrows|try|catch|do|async|await|some|any|as|is|inout|private|public|internal|open|final|override|static|mutating|self|super|nil",
        "Bool|Int|Int32|Int64|UInt|Double|Float|String|Character|Array|Dictionary|Set|Optional|Result|Void",
        @"[@#][A-Za-z_]\w*"));

    private static readonly Lazy<Highlighter> Pascal = new(() => Build(
        (Token.Type, @"\{\$[^}]*\}|\(\*\$.*?\*\)"),
        (Token.Comment, @"//.*$|\{[^}]*\}|\(\*.*?\*\)"), (Token.String, @"'(?:''|[^'])*'"),
        (Token.Keyword, IgnoreCaseWords("program|unit|uses|interface|implementation|begin|end|var|const|type|record|array|class|object|procedure|function|constructor|destructor|property|public|private|protected|published|inherited|if|then|else|case|of|for|to|downto|while|do|repeat|until|with|try|except|finally|raise|exit|result|and|or|not")),
        (Token.Type, IgnoreCaseWords("integer|int64|cardinal|string|ansistring|widestring|boolean|char|byte|word|real|double|single|pointer")),
        (Token.Number, @"\$[0-9A-Fa-f]+\b|" + Number + "|" + IgnoreCaseWords("true|false|nil"))));

    private static readonly Lazy<Highlighter> Hcl = new(() => Build(
        (Token.Comment, "#.*$|" + SlashComment), (Token.String, DoubleQuoted),
        (Token.Keyword, Words("resource|data|variable|output|locals|module|provider|terraform|moved|removed|import|check|dynamic|for|in|if") +
            @"|\b[A-Za-z_][\w-]*(?=[ \t]*=(?!=))"),
        (Token.Type, Words("string|number|bool|list|set|map|object|tuple|any") + @"|<<-?[A-Za-z_]\w*"),
        (Token.Number, Number + "|" + Words("true|false|null"))));

    private static readonly Lazy<Highlighter> Dart = new(() => CLike(
        "abstract|as|assert|async|await|break|case|catch|class|const|continue|default|deferred|do|else|enum|export|extends|extension|external|factory|final|for|if|implements|import|in|interface|is|late|library|mixin|new|on|part|required|return|sealed|static|super|switch|sync|this|throw|try|typedef|var|while|with|yield",
        "bool|int|double|num|String|Object|dynamic|void|Never|List|Set|Map|Future|Stream", @"@[A-Za-z_]\w*"));

    private static readonly Lazy<Highlighter> Julia = new(() => Build(
        (Token.Comment, @"#=.*?=#|#.*$"), (Token.String, DoubleQuoted + "|" + Backtick + @"|'(?:\\.|[^'\\])'"),
        (Token.Keyword, Words("function|macro|struct|mutable|abstract|primitive|type|module|baremodule|using|import|export|public|begin|end|let|quote|do|if|elseif|else|for|while|break|continue|return|try|catch|finally|where|const|global|local")),
        (Token.Type, @"@[A-Za-z_]\w*|" + Words("Int|Int64|UInt|Float64|Float32|Bool|String|Char|Vector|Array|Matrix|Any|Nothing")),
        (Token.Number, Number + "|" + Words("true|false|nothing|missing|Inf|NaN"))));

    private static readonly Lazy<Highlighter> Mojo = new(() => PythonLike(PythonKeywords +
        "|fn|var|let|alias|comptime|struct|trait|raises|mut|read|ref|out|deinit|owned|borrowed|inout"));

    private static readonly Lazy<Highlighter> Zig = new(() => Build(
        (Token.Comment, "//.*$"), (Token.String, Quoted + @"|\\\\.*$"),
        (Token.Keyword, Words("const|var|fn|pub|struct|enum|union|opaque|comptime|inline|extern|export|test|usingnamespace|if|else|switch|while|for|break|continue|return|try|catch|defer|errdefer|error|unreachable|orelse|and|or|asm|noalias")),
        (Token.Type, @"@[A-Za-z_]\w*|\b[ui]\d+\b|" + Words("bool|void|usize|isize|f16|f32|f64|f128|anytype|anyopaque|type")),
        (Token.Number, @"\b0[xob][0-9A-Fa-f_]+\b|" + Number + "|" + Words("true|false|null|undefined"))));

    private const string RubyKeywords = "def|class|module|end|do|begin|rescue|ensure|raise|return|yield|if|elsif|else|unless|case|when|while|until|for|in|break|next|redo|retry|self|super|require|include|extend|alias|and|or|not";
    private static readonly Lazy<Highlighter> Ruby = new(() => RubyLike(RubyKeywords));
    private static readonly Lazy<Highlighter> Crystal = new(() => RubyLike(RubyKeywords +
        "|struct|lib|fun|macro|abstract|annotation|enum|union|type|of|out|pointerof|sizeof|typeof|as|is_a|nil"));

    private static Highlighter RubyLike(string keywords) => Build(
        (Token.Comment, "#.*$"), (Token.String, Quoted),
        (Token.Keyword, Words(keywords)),
        (Token.Type, @"(?:@@?|\$)[A-Za-z_]\w*|(?<![\w:]):[A-Za-z_]\w*[!?]?|\b[A-Z]\w*\b"),
        (Token.Number, Number + "|" + Words("true|false|nil")));

    private static readonly Lazy<Highlighter> Lua = new(() => Build(
        (Token.Comment, @"--\[=*\[.*?\]=*\]|--.*$"),
        (Token.String, Quoted + @"|\[=*\[.*?\]=*\]"),
        (Token.Keyword, Words("local|function|end|if|then|elseif|else|for|in|while|do|repeat|until|return|break|goto|and|or|not")),
        (Token.Type, Words("require|pairs|ipairs|type|tonumber|tostring|print|table|string|math|coroutine")),
        (Token.Number, @"\b0[xX][0-9A-Fa-f]+\b|" + Number + "|" + Words("true|false|nil"))));

    private static readonly Lazy<Highlighter> Scala = new(() => CLike(
        "package|import|export|class|object|trait|enum|case|def|val|var|type|opaque|extends|with|derives|given|using|implicit|extension|override|private|protected|final|sealed|abstract|lazy|inline|if|then|else|match|for|yield|while|do|return|try|catch|finally|throw|new|this|super|end",
        "Boolean|Byte|Char|Short|Int|Long|Float|Double|String|Unit|Any|AnyRef|Nothing", @"@[A-Za-z_]\w*"));

    private static readonly Lazy<Highlighter> ObjectiveC = new(() => Build(
        (Token.Comment, SlashComment), (Token.String, "@?" + DoubleQuoted + "|" + SingleQuoted),
        (Token.Keyword, @"@[A-Za-z_]\w*|^[ \t]*#[ \t]*\w+|" + Words(CKeywords + "|class|namespace|template|using|public|private|protected|self|super|nil")),
        (Token.Type, Words(CTypes + "|id|Class|SEL|BOOL|NSInteger|NSUInteger|CGFloat")),
        (Token.Number, Number + "|" + Words("YES|NO|NULL|true|false|nullptr"))));

    private static readonly Lazy<Highlighter> Nim = new(() => Build(
        (Token.Comment, @"#\[.*?\]#|#.*$"), (Token.String, Quoted),
        (Token.Keyword, Words("proc|func|method|iterator|template|macro|converter|type|object|tuple|enum|distinct|ref|ptr|var|let|const|import|from|include|export|when|if|elif|else|case|of|for|while|in|break|continue|return|yield|discard|try|except|finally|raise|block|defer|static|mixin|using")),
        (Token.Type, @"\{\.[^}]*\.\}|" + Words("int|int32|int64|uint|float|float32|float64|bool|char|string|cstring|seq|array")),
        (Token.Number, Number + "|" + Words("true|false|nil"))));

    private static readonly Lazy<Highlighter> Elm = new(() => Build(
        (Token.Comment, @"--.*$|\{-.*?-\}"),
        (Token.String, DoubleQuoted + @"|'(?:\\.|[^'\\])'"),
        (Token.Keyword, Words("module|port|exposing|import|as|type|alias|let|in|if|then|else|case|of")),
        (Token.Type, @"\b[A-Z]\w*\b"), (Token.Number, Number)));

    private static readonly Lazy<Highlighter> DotEnv = new(() => Build(
        (Token.Comment, "#.*$"), (Token.String, Quoted),
        (Token.Keyword, @"^[ \t]*(?:export[ \t]+)?[A-Za-z_][\w.-]*(?=[ \t]*=)"),
        (Token.Type, ScriptVariable), (Token.Number, Number + "|" + Words("true|false"))));

    private static readonly Lazy<Highlighter> Makefile = new(() => Build(
        (Token.Comment, @"(?<!\\)#.*$"), (Token.String, Quoted),
        (Token.Keyword, @"^(?!\t)[ ]*(?:(?:-?include|sinclude|define|endef|ifeq|ifneq|ifdef|ifndef|else|endif|export|unexport|override|vpath)\b|[^\s:#=]+(?=[ \t]*(?::+(?!=)|[+?!]?=)))"),
        (Token.Type, @"\$(?:\([^)]*\)|\{[^}]*\}|[@<^+?%*|])"), (Token.Number, Number)));

    private static readonly Lazy<Highlighter> GraphQL = new(() => Build(
        (Token.Comment, "#.*$"), (Token.String, @"\x22{3}.*?\x22{3}|" + DoubleQuoted),
        (Token.Keyword, Words("query|mutation|subscription|fragment|on|schema|scalar|type|interface|union|enum|input|extend|directive|implements|repeatable")),
        (Token.Type, @"[$@][A-Za-z_]\w*|\b[A-Z]\w*\b"),
        (Token.Number, Number + "|" + Words("true|false|null"))));

    private static readonly Lazy<Highlighter> RegularExpression = new(() => Build(
        (Token.Comment, @"\(\?#[^)]*\)"),
        (Token.String, @"\[(?:\\.|[^\]\\])*\]"),
        (Token.Type, @"\\(?:[pP]\{[^}]+\}|[xX][0-9A-Fa-f]{2}|u[0-9A-Fa-f]{4}|.)"),
        (Token.Keyword, @"\(\?(?:[:=!>]|<[=!]|<[A-Za-z_]\w*>|'[A-Za-z_]\w*'|[imnsx-]+[:)])|[()^$.*+?|]|\{\d+(?:,\d*)?\}")));

    private static readonly Lazy<Highlighter> WindowsResource = new(() => Build(
        (Token.Comment, SlashComment), (Token.String, Quoted),
        (Token.Keyword, IgnoreCaseWords("accelerators|bitmap|cursor|dialog|dialogex|icon|menu|menuex|messagetable|rcdata|stringtable|versioninfo|language|begin|end|block|value|popup|menuitem|separator|caption|style|exstyle|font|control|defpushbutton|pushbutton|edittext|ltext|ctext|rtext|listbox|combobox|groupbox|checkbox") +
            @"|^[ \t]*#[ \t]*\w+"),
        (Token.Type, @"\b(?:ID[CDMR]?_|LANG_|SUBLANG_|WS_|DS_|VK_)\w+\b"),
        (Token.Number, @"\b0[xX][0-9A-Fa-f]+\b|" + Number)));

    private static readonly Lazy<Highlighter> ModuleDefinition = new(() => Build(
        (Token.Comment, ";.*$"), (Token.String, DoubleQuoted),
        (Token.Keyword, IgnoreCaseWords("library|name|exports|description|stacksize|heapsize|sections|base|noname|private|data")),
        (Token.Number, @"@\d+\b|\b0[xX][0-9A-Fa-f]+\b|" + Number)));

    private static readonly Lazy<Highlighter> GitIgnore = new(() => Build(
        (Token.Comment, "^#.*$"), (Token.Keyword, "^!"),
        (Token.String, @"\\.|\[[^\]]+\]"), (Token.Type, @"\*+|\?")));

    private static readonly Lazy<Highlighter> Qml = new(() => Build(
        (Token.Comment, SlashComment), (Token.String, Quoted + "|" + Backtick),
        (Token.Keyword, Words("import|as|pragma|component|property|required|readonly|default|alias|signal|function|enum|let|const|var|if|else|return")),
        (Token.Type, @"\b[A-Z]\w*\b|(?<!\w)[a-z_]\w*(?=[ \t]*:)|" + Words("int|real|bool|string|url|color|list|var")),
        (Token.Number, Number + "|" + Words("true|false|null|undefined"))));

    private static readonly Lazy<Highlighter> Slint = new(() => Build(
        (Token.Comment, SlashComment), (Token.String, DoubleQuoted),
        (Token.Keyword, Words("import|from|as|export|component|global|inherits|property|callback|function|pure|public|private|in|out|in-out|struct|enum|for|if|animate|states|transitions|when|self|root|parent|return")),
        (Token.Type, @"\b[A-Z]\w*\b|(?<![\w-])[a-z_][\w-]*(?=[ \t]*:)|" +
            Words("int|float|bool|string|color|brush|image|length|duration|angle|percent")),
        (Token.Number, @"#[0-9A-Fa-f]{3,8}\b|(?:\d*\.)?\d+(?:%|[A-Za-z]+)?|" + Words("true|false"))));

    private const string TemplateValue = @"\{[A-Za-z_$][\w.$]*\}";
    private static readonly Lazy<Highlighter> Astro = new(() => WebComponentRules(
        @"^[ \t]*---[ \t]*$", @"\b(?:client|class|set|define|is):[\w-]+|" + TemplateValue));
    private static readonly Lazy<Highlighter> Svelte = new(() => WebComponentRules(
        @"\{[#:/@](?:if|else|each|await|then|catch|key|snippet|render|html|const|debug)(?=[ \t}])",
        @"\b(?:on|bind|class|use|transition|in|out|animate|let):[\w-]+|\$(?:state|derived|effect|props|bindable|inspect|host)\b|" +
        TemplateValue));
    private static readonly Lazy<Highlighter> Vue = new(() => WebComponentRules(
        @"(?<=[ \t])(?:v-[\w-]+(?::[\w-]+)?|[:@#][\w-]+)(?:\.[\w-]+)*(?=[ \t]*=)",
        @"\{\{.*?\}\}"));

    private static Highlighter WebComponentRules(string directives, string expressions) => Build(
        (Token.Comment, MarkupComment + @"|^[ \t]*//.*$|/\*.*?\*/"),
        (Token.String, Quoted + "|" + Backtick), (Token.Type, expressions),
        (Token.Keyword, directives + "|" + MarkupTag + "|" +
            Words("import|export|from|const|let|interface|type|async|await") + @"(?=[ \t])"));

    private static readonly Lazy<Highlighter> Jinja = new(() => Build(
        (Token.Comment, @"\{#.*?#\}|" + MarkupComment),
        (Token.Keyword, @"\{%.*?%\}|</?[A-Za-z][\w:.-]*"),
        (Token.Type, @"\{\{.*?\}\}"), (Token.String, Quoted)));

    private static readonly Lazy<Highlighter> Solution = new(() => Build(
        (Token.Comment, @"^[ \t]*#.*$"), (Token.String, DoubleQuoted),
        (Token.Keyword, Words("Microsoft Visual Studio Solution File|Project|EndProject|ProjectSection|EndProjectSection|Global|EndGlobal|GlobalSection|EndGlobalSection|VisualStudioVersion|MinimumVisualStudioVersion")),
        (Token.Type, @"\{[0-9A-Fa-f-]{36}\}"), (Token.Number, Number)));

    private static readonly Lazy<Highlighter> Diff = new(() => Build(
        (Token.Type, @"^(?:diff[ \t]|index[ \t]|---[ \t]|\+\+\+[ \t]|Index:|rename (?:from|to)[ \t]).*$"),
        (Token.Keyword, @"^@@.*$"), (Token.String, @"^\+.*$"), (Token.Number, @"^-.*$"),
        (Token.Comment, @"^\\ No newline at end of file.*$")));
}
