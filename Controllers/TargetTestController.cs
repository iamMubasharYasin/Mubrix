
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Mubrix.Compiler;

namespace Mubrix.Controllers
{
    public class TargetTestController : Controller
    {
        [HttpGet]
        public IActionResult Index(
            int test = 1,
            bool optimize = true)
        {
            string source = test switch
            {
                // Arithmetic operations
                1 => """
                    number x = 10 + 20 * 3;
                    show(x);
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

                // Fraction conversion
                4 => """
                    number x = 10;
                    fraction y = x + 5.5;
                    show(y);
                    """,

                // Logical operations
                5 => """
                    logic result = yes and not no;
                    show(result);
                    """,

                // Text concatenation
                6 => """
                    text message = "Hello " + "Mubrix";
                    show(message);
                    """,

                // All arithmetic operators
                7 => """
                    number a = 20;
                    number b = 3;

                    show(a + b);
                    show(a - b);
                    show(a * b);
                    show(a / b);
                    show(a % b);
                    """,

                // Relational operators
                8 => """
                    number a = 10;
                    number b = 20;

                    show(a > b);
                    show(a < b);
                    show(a >= b);
                    show(a <= b);
                    show(a == b);
                    show(a != b);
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

                // Variable shadowing
                10 => """
                    number x = 10;

                    check (yes) {
                        number x = 20;
                        show(x);
                    }

                    show(x);
                    """,

                // Complete program
                11 => """
                    text language = "Mubrix";
                    show(language);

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

                // Runtime division by zero
                12 => """
                    number x = 10 / 0;
                    show(x);
                    """,

                // Lexical error
                13 => """
                    number x = @10;
                    """,

                // Syntax error
                14 => """
                    number x = 10
                    """,

                // Semantic error
                15 => """
                    number x = "Hello";
                    """,

                // Empty program
                16 => "",

                // Runtime integer overflow
                17 => """
                    number x = 2147483647 + 1;
                    show(x);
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

            var tacGenerator = new TacGenerator();

            var originalTac = tacGenerator.Generate(ast);

            // =====================================
            // PHASE 5: CODE OPTIMIZATION
            // =====================================

            var optimizer = new CodeOptimizer();

            var selectedTac = optimize
                ? optimizer.Optimize(originalTac)
                : originalTac;

            // =====================================
            // PHASE 6: TARGET CODE GENERATION
            // =====================================

            var targetGenerator =
                new TargetCodeGenerator();

            var targetInstructions =
                targetGenerator.Generate(selectedTac);

            string targetCode =
                targetGenerator.GetTargetCode();

            // =====================================
            // AST REPRESENTATION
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

                Success = true,

                Phase = "Target Code Generation",

                LexicalAnalysis = "Passed",

                SyntaxAnalysis = "Passed",

                SemanticAnalysis = "Passed",

                IntermediateCodeGeneration = "Passed",

                CodeOptimization = optimize
                    ? "Completed"
                    : "Skipped",

                TargetCodeGeneration = "Passed",

                OptimizationEnabled = optimize,

                Statistics = new
                {
                    TotalTokens = tokens.Count,

                    TotalStatements =
                        ast.Statements.Count,

                    TotalSymbols =
                        semanticAnalyzer.Symbols.Count,

                    OriginalInstructions =
                        originalTac.Count,

                    SelectedTacInstructions =
                        selectedTac.Count,

                    RemovedInstructions =
                        originalTac.Count - selectedTac.Count,

                    ReductionPercentage = optimize
                        ? optimizer.ReductionPercentage
                        : 0,

                    TargetInstructions =
                        targetInstructions.Count
                },

                AbstractSyntaxTree = astTree,

                OriginalThreeAddressCode =
                    string.Join(
                        "\n",
                        originalTac.Select(i => i.ToString())
                    ),

                SelectedThreeAddressCode =
                    string.Join(
                        "\n",
                        selectedTac.Select(i => i.ToString())
                    ),

                TargetCode = targetCode,

                TargetInstructionTable =
                    targetInstructions.Select(
                        (instruction, index) => new
                        {
                            Number = index + 1,

                            OpCode =
                                instruction.OpCode.ToString(),

                            instruction.Operand1,

                            instruction.Operand2,

                            instruction.Operand3
                        }
                    ),

                TotalErrors = 0
            });
        }
    }
}
