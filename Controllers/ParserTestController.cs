
using Microsoft.AspNetCore.Mvc;
using Mubrix.Compiler;

namespace Mubrix.Controllers
{
    public class ParserTestController : Controller
    {
        [HttpGet]
        public IActionResult Index(int test = 1)
        {
            string source = test switch
            {
                1 => """
                    number x = 10 + 20 * 3;
                    show(x);
                    """,

                2 => """
                    number marks = 80;

                    check (marks >= 50) {
                        show("Pass");
                    } otherwise {
                        show("Fail");
                    }
                    """,

                3 => """
                    number i = 1;

                    repeat (i <= 5) {
                        show(i);
                        i = i + 1;
                    }
                    """,

                4 => """
                    number x = 10
                    show(x);
                    """,

                5 => """
                    number x = 10 + ;
                    """,

                6 => """
                    check (yes) {
                        show("Hello");
                    """,

                7 => """
                    number x = @10;
                    """,

                8 => """
                    logic result = yes and not no;
                    show(result);
                    """,

                _ => string.Empty
            };

            // PHASE 1: LEXICAL ANALYSIS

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

            // PHASE 2: SYNTAX ANALYSIS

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

            // AST VISUALIZATION

            var printer = new AstPrinter();
            string astTree = printer.Print(ast);

            return Json(new
            {
                Language = "Mubrix",
                TestNumber = test,
                SourceCode = source,
                Success = true,
                Phase = "Syntax Analysis",
                TotalTokens = tokens.Count,
                TotalStatements = ast.Statements.Count,
                TotalErrors = 0,
                AbstractSyntaxTree = astTree
            });
        }
    }
}
