
using Microsoft.AspNetCore.Mvc;
using Mubrix.Compiler;

namespace Mubrix.Controllers
{
    public class SemanticTestController : Controller
    {
        [HttpGet]
        public IActionResult Index(int test = 1)
        {
            string source = test switch
            {
                // Valid declarations
                1 => """
                    number age = 20;
                    fraction price = 99.50;
                    text name = "Mubashar";
                    logic active = yes;
                    show(name);
                    """,

                // Duplicate declaration
                2 => """
                    number x = 10;
                    number x = 20;
                    """,

                // Undeclared variable
                3 => """
                    show(salary);
                    """,

                // Type mismatch
                4 => """
                    number marks = "Pass";
                    """,

                // Invalid condition
                5 => """
                    check (100) {
                        show("Hello");
                    }
                    """,

                // Invalid arithmetic
                6 => """
                    number x = "Hello" * 10;
                    """,

                // Invalid comparison
                7 => """
                    logic result = "Ali" > 10;
                    """,

                // Invalid logical expression
                8 => """
                    logic result = 10 and 20;
                    """,

                // Invalid scope access
                9 => """
                    number x = 10;

                    check (yes) {
                        number y = 20;
                        show(x);
                        show(y);
                    }

                    show(y);
                    """,

                // Valid type promotion
                10 => """
                    number x = 10;
                    fraction y = x + 5.5;
                    show(y);
                    """,

                // Multiple semantic errors
                11 => """
                    number age = 20;
                    number marks = "Pass";
                    show(salary);
                    number age = 25;
                    """,

                // Valid complete program
                12 => """
                    number marks = 80;

                    check (marks >= 50) {
                        show("Pass");
                    } otherwise {
                        show("Fail");
                    }

                    number i = 1;

                    repeat (i <= 5) {
                        show(i);
                        i = i + 1;
                    }
                    """,

                // Numeric literal out of range
                13 => """
                    number x = 999999999999;
                    """,

                // Lexical error
                14 => """
                    number x = @10;
                    """,

                // Syntax error
                15 => """
                    number x = 10
                    """,

                // Valid nested scope and shadowing
                16 => """
                    number x = 10;

                    check (yes) {
                        number x = 20;
                        show(x);
                    }

                    show(x);
                    """,

                _ => string.Empty
            };

            // =====================================
            // PHASE 1: LEXICAL ANALYSIS
            // =====================================

            var lexer = new Lexer(source);
            var tokens = lexer.Tokenize();

            if (lexer.Errors.Count > 0)
            {
                return Json(new
                {
                    Language = "Mubrix",
                    TestNumber = test,
                    SourceCode = source,
                    Success = false,
                    Phase = "Lexical Analysis",
                    TotalErrors = lexer.Errors.Count,
                    Errors = lexer.Errors
                });
            }

            // =====================================
            // PHASE 2: SYNTAX ANALYSIS
            // =====================================

            var parser = new Parser(tokens);
            var ast = parser.Parse();

            if (ast == null || parser.Errors.Count > 0)
            {
                return Json(new
                {
                    Language = "Mubrix",
                    TestNumber = test,
                    SourceCode = source,
                    Success = false,
                    Phase = "Syntax Analysis",
                    TotalErrors = parser.Errors.Count,
                    Errors = parser.Errors
                });
            }

            // =====================================
            // PHASE 3: SEMANTIC ANALYSIS
            // =====================================

            var semanticAnalyzer = new SemanticAnalyzer();

            bool success = semanticAnalyzer.Analyze(ast);

            // =====================================
            // AST VISUALIZATION
            // =====================================

            var printer = new AstPrinter();

            string astTree = printer.Print(ast);

            // =====================================
            // FINAL RESULT
            // =====================================

            return Json(new
            {
                Language = "Mubrix",
                TestNumber = test,
                SourceCode = source,

                Success = success,

                Phase = "Semantic Analysis",

                LexicalAnalysis = "Passed",
                SyntaxAnalysis = "Passed",

                SemanticAnalysis =
                    success ? "Passed" : "Failed",

                TotalTokens = tokens.Count,

                TotalStatements = ast.Statements.Count,

                TotalSymbols =
                    semanticAnalyzer.Symbols.Count,

                TotalErrors =
                    semanticAnalyzer.Errors.Count,

                AbstractSyntaxTree = astTree,

                SymbolTable =
                    semanticAnalyzer.Symbols.Select(symbol => new
                    {
                        symbol.Name,
                        Type = symbol.Type.ToString(),
                        symbol.Line,
                        symbol.Column,
                        symbol.ScopeLevel
                    }),

                Errors = semanticAnalyzer.Errors
            });
        }
    }
}
