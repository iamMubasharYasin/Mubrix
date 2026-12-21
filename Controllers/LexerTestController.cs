
using Microsoft.AspNetCore.Mvc;
using Mubrix.Compiler;

namespace Mubrix.Controllers
{
    public class LexerTestController : Controller
    {
        [HttpGet]
        public IActionResult Index(int test = 1)
        {
            string source = test switch
            {
                1 => """
                    number age = 20;
                    fraction price = 99.50;
                    text name = "Mubashar";
                    logic active = yes;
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
                    number age = @20;
                    text name = "Mubashar;
                    """,

                5 => """
                    # This is a comment
                    number x = 10;
                    number y = 20;
                    logic result = x < y and not no;
                    show(result);
                    """,

                _ => string.Empty
            };

            // Create lexer
            var lexer = new Lexer(source);

            // Generate tokens
            var tokens = lexer.Tokenize();

            // Return testing result
            return Json(new
            {
                Language = "Mubrix",
                Phase = "Lexical Analysis",
                TestNumber = test,
                SourceCode = source,

                Success = lexer.Errors.Count == 0,

                TotalTokens = tokens.Count,
                TotalErrors = lexer.Errors.Count,

                Tokens = tokens.Select(token => new
                {
                    Type = token.Type.ToString(),
                    token.Lexeme,
                    token.Line,
                    token.Column
                }),

                Errors = lexer.Errors
            });
        }
    }
}
