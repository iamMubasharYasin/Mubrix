
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Mubrix.Compiler;

namespace Mubrix.Controllers
{
    public class TacTestController : Controller
    {
        [HttpGet]
        public IActionResult Index(int test = 1)
        {
            string source = test switch
            {
                // Arithmetic expressions
                1 => """
                    number a = 10;
                    number b = 20;
                    number result = a + b * 3;
                    show(result);
                    """,

                // Conditional statement
                2 => """
                    number marks = 80;

                    check (marks >= 50) {
                        show("Pass");
                    } otherwise {
                        show("Fail");
                    }
                    """,

                // Repeat loop
                3 => """
                    number i = 1;

                    repeat (i <= 5) {
                        show(i);
                        i = i + 1;
                    }
                    """,

                // Type conversion
                4 => """
                    number x = 10;
                    fraction y = x + 5.5;
                    show(y);
                    """,

                // Logical expressions
                5 => """
                    logic result = yes and not no;
                    show(result);
                    """,

                // Variable shadowing
                6 => """
                    number x = 10;

                    check (yes) {
                        number x = 20;
                        show(x);
                    }

                    show(x);
                    """,

                // Text concatenation
                7 => """
                    text first = "Hello ";
                    text second = "Mubrix";
                    text message = first + second;
                    show(message);
                    """,

                // Temporary variable collision test
                8 => """
                    number t1 = 100;
                    number result = t1 + 20;
                    show(result);
                    """,

                // Nested control flow
                9 => """
                    number i = 1;

                    repeat (i <= 5) {
                        check (i % 2 == 0) {
                            show("Even");
                        } otherwise {
                            show("Odd");
                        }

                        i = i + 1;
                    }
                    """,

                // Complete Mubrix program
                10 => """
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

                // Lexical error
                11 => """
                    number x = @10;
                    """,

                // Syntax error
                12 => """
                    number x = 10
                    """,

                // Semantic error
                13 => """
                    number x = "Hello";
                    """,

                // Future optimization test
                14 => """
                    number x = 10 + 20 * 3;
                    number y = x + 0;
                    number z = y * 1;
                    show(z);
                    """,

                _ => string.Empty
            };

            if (test < 1 || test > 14)
            {
                return BadRequest(new
                {
                    Success = false,
                    Message = "Invalid test number. Use 1 to 14."
                });
            }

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
                    Errors = parser.Errors
                });
            }

            // =====================================
            // PHASE 3: SEMANTIC ANALYSIS
            // =====================================

            var semanticAnalyzer = new SemanticAnalyzer();

            if (!semanticAnalyzer.Analyze(ast))
            {
                return Json(new
                {
                    Language = "Mubrix",
                    TestNumber = test,
                    SourceCode = source,
                    Success = false,
                    Phase = "Semantic Analysis",
                    Errors = semanticAnalyzer.Errors
                });
            }

            // =====================================
            // PHASE 4: INTERMEDIATE CODE GENERATION
            // =====================================

            var generator = new TacGenerator();

            var instructions = generator.Generate(ast);

            // =====================================
            // AST VISUALIZATION
            // =====================================

            var printer = new AstPrinter();

            string astTree = printer.Print(ast);

            // =====================================
            // TAC TEXT REPRESENTATION
            // =====================================

            string tacCode = string.Join(
                "\n",
                instructions.Select(i => i.ToString())
            );

            // =====================================
            // STATISTICS
            // =====================================

            int temporaryVariables = instructions
                .Where(i => i.Result != null &&
                            i.Result.StartsWith("$t"))
                .Select(i => i.Result)
                .Distinct()
                .Count();

            int labels = instructions.Count(
                i => i.OpCode == TacOpCode.Label
            );

            // =====================================
            // FINAL RESULT
            // =====================================

            return Json(new
            {
                Language = "Mubrix",
                TestNumber = test,
                SourceCode = source,

                Success = true,

                Phase = "Intermediate Code Generation",

                LexicalAnalysis = "Passed",
                SyntaxAnalysis = "Passed",
                SemanticAnalysis = "Passed",
                IntermediateCodeGeneration = "Passed",

                TotalTokens = tokens.Count,

                TotalStatements = ast.Statements.Count,

                TotalSymbols =
                    semanticAnalyzer.Symbols.Count,

                TotalInstructions = instructions.Count,

                TemporaryVariables = temporaryVariables,

                TotalLabels = labels,

                TotalErrors = 0,

                AbstractSyntaxTree = astTree,

                SymbolTable =
                    semanticAnalyzer.Symbols.Select(s => new
                    {
                        s.Name,
                        Type = s.Type.ToString(),
                        s.Line,
                        s.Column,
                        s.ScopeLevel
                    }),

                ThreeAddressCode = tacCode,

                Quadruples =
                    instructions.Select((instruction, index) => new
                    {
                        Number = index + 1,
                        Operator = instruction.OpCode.ToString(),
                        instruction.Arg1,
                        instruction.Arg2,
                        instruction.Result
                    })
            });
        }
    }
}
