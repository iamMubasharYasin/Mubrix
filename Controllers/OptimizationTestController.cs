
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Mubrix.Compiler;

namespace Mubrix.Controllers
{
    public class OptimizationTestController : Controller
    {
        [HttpGet]
        public IActionResult Index(int test = 1)
        {
            string source = test switch
            {
                // Constant folding
                1 => """
                    number x = 10 + 20 * 3;
                    show(x);
                    """,

                // Constant propagation
                2 => """
                    number x = 10;
                    number y = x + 20;
                    number z = y + 30;
                    show(z);
                    """,

                // Algebraic simplification
                3 => """
                    number x = 100;
                    number y = x + 0;
                    number z = y * 1;
                    show(z);
                    """,

                // Dead code elimination
                4 => """
                    check (no) {
                        show("Unreachable");
                    } otherwise {
                        show("Reachable");
                    }
                    """,

                // Copy propagation
                5 => """
                    number a = 10;
                    number b = a;
                    number c = b;
                    show(c);
                    """,

                // Loop safety
                6 => """
                    number i = 1;

                    repeat (i <= 5) {
                        show(i);
                        i = i + 1;
                    }
                    """,

                // Division by zero safety
                7 => """
                    number x = 10 / 0;
                    show(x);
                    """,

                // Integer overflow safety
                8 => """
                    number x = 2147483647 + 1;
                    show(x);
                    """,

                // Decimal optimization
                9 => """
                    fraction x = 10.5 + 20.5;
                    show(x);
                    """,

                // Logical optimization
                10 => """
                    logic result = yes and not no;
                    show(result);
                    """,

                // Text optimization
                11 => """
                    text message = "Hello " + "Mubrix";
                    show(message);
                    """,

                // Variable reassignment safety
                12 => """
                    number x = 10;
                    number y = x;
                    x = 20;
                    show(y);
                    show(x);
                    """,

                // Complete optimization test
                13 => """
                    number x = 10 + 20 * 3;
                    number y = x + 0;
                    number z = y * 1;
                    show(z);

                    check (no) {
                        show("Dead Code");
                    }

                    number i = 1;

                    repeat (i <= 3) {
                        show(i);
                        i = i + 1;
                    }
                    """,

                // Lexical error
                14 => """
                    number x = @10;
                    """,

                // Syntax error
                15 => """
                    number x = 10
                    """,

                // Semantic error
                16 => """
                    number x = "Hello";
                    """,

                // Copy propagation inside loop
                17 => """
                    number i = 1;

                    repeat (i <= 3) {
                        number copy = i;
                        i = i + 1;
                        show(copy);
                    }
                    """,

                _ => string.Empty
            };

            if (test < 1 || test > 17)
            {
                return BadRequest(new
                {
                    Success = false,
                    Message = "Invalid test number. Use 1 to 17."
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
                    Success = false,
                    Phase = "Semantic Analysis",
                    Errors = semanticAnalyzer.Errors
                });
            }

            // =====================================
            // PHASE 4: INTERMEDIATE CODE GENERATION
            // =====================================

            var generator = new TacGenerator();

            var originalInstructions =
                generator.Generate(ast);

            // =====================================
            // PHASE 5: CODE OPTIMIZATION
            // =====================================

            var optimizer = new CodeOptimizer();

            var optimizedInstructions =
                optimizer.Optimize(originalInstructions);

            // =====================================
            // ORIGINAL TAC
            // =====================================

            string originalTac = string.Join(
                "\n",
                originalInstructions.Select(i => i.ToString())
            );

            // =====================================
            // OPTIMIZED TAC
            // =====================================

            string optimizedTac = string.Join(
                "\n",
                optimizedInstructions.Select(i => i.ToString())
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

                Phase = "Code Optimization",

                LexicalAnalysis = "Passed",

                SyntaxAnalysis = "Passed",

                SemanticAnalysis = "Passed",

                IntermediateCodeGeneration = "Passed",

                CodeOptimization = "Completed",

                Statistics = new
                {
                    OriginalInstructions =
                        optimizer.OriginalCount,

                    OptimizedInstructions =
                        optimizer.OptimizedCount,

                    RemovedInstructions =
                        optimizer.RemovedInstructions,

                    ReductionPercentage =
                        optimizer.ReductionPercentage
                },

                OriginalThreeAddressCode = originalTac,

                OptimizedThreeAddressCode = optimizedTac,

                OriginalQuadruples =
                    originalInstructions.Select((i, index) => new
                    {
                        Number = index + 1,
                        Operator = i.OpCode.ToString(),
                        i.Arg1,
                        i.Arg2,
                        i.Result
                    }),

                OptimizedQuadruples =
                    optimizedInstructions.Select((i, index) => new
                    {
                        Number = index + 1,
                        Operator = i.OpCode.ToString(),
                        i.Arg1,
                        i.Arg2,
                        i.Result
                    }),

                TotalErrors = 0
            });
        }
    }
}
