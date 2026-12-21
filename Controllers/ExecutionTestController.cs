
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Mubrix.Compiler;

namespace Mubrix.Controllers
{
    public class ExecutionTestController : Controller
    {
        [HttpGet]
        public IActionResult Index(
            int test = 1,
            bool optimize = true)
        {
            string source = test switch
            {
                // Arithmetic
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

                // Arithmetic operators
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

                // Division by zero
                11 => """
                    number x = 10 / 0;
                    show(x);
                    """,

                // Integer overflow
                12 => """
                    number x = 2147483647 + 1;
                    show(x);
                    """,

                // Infinite loop
                13 => """
                    repeat (yes) {
                        number x = 10;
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

                // Empty program
                17 => "",

                // Copy propagation safety
                18 => """
                    number i = 1;

                    repeat (i <= 3) {
                        number copy = i;
                        i = i + 1;
                        show(copy);
                    }
                    """,

                // Dead code elimination
                19 => """
                    check (no) {
                        show("Dead Code");
                    } otherwise {
                        show("Reachable");
                    }
                    """,

                // Complete demonstration program
                20 => """
                    # Mubrix Compiler Demonstration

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

                    fraction price = 100.5;
                    fraction total = price * 2;

                    show(total);

                    logic completed = yes;
                    show(completed);
                    """,

                _ => string.Empty
            };

            if (test < 1 || test > 20)
            {
                return BadRequest(new
                {
                    Success = false,
                    Message = "Invalid test number."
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

            var optimizedTac =
                optimizer.Optimize(originalTac);

            var selectedTac = optimize
                ? optimizedTac
                : originalTac;

            // =====================================
            // PHASE 6: TARGET CODE GENERATION
            // =====================================

            var targetGenerator =
                new TargetCodeGenerator();

            var originalTarget =
                targetGenerator.Generate(originalTac);

            var optimizedTarget =
                targetGenerator.Generate(optimizedTac);

            var selectedTarget = optimize
                ? optimizedTarget
                : originalTarget;

            // =====================================
            // PHASE 7: EXECUTION
            // =====================================

            var originalVm = new VirtualMachine();

            var originalExecution =
                originalVm.Execute(originalTarget);

            var optimizedVm = new VirtualMachine();

            var optimizedExecution =
                optimizedVm.Execute(optimizedTarget);

            var execution = optimize
                ? optimizedExecution
                : originalExecution;

            // =====================================
            // OPTIMIZATION EQUIVALENCE CHECK
            // =====================================

            bool sameOutput =
                originalExecution.Output.SequenceEqual(
                    optimizedExecution.Output
                );

            bool sameStatus =
                originalExecution.Success ==
                optimizedExecution.Success;

            bool sameErrorCodes =
                originalExecution.Errors
                    .Select(e => e.Code)
                    .SequenceEqual(
                        optimizedExecution.Errors
                            .Select(e => e.Code)
                    );

            bool limitReached =
                originalExecution.Errors.Any(
                    e => e.Code == "RUN004" ||
                         e.Code == "RUN008"
                ) ||
                optimizedExecution.Errors.Any(
                    e => e.Code == "RUN004" ||
                         e.Code == "RUN008"
                );

            string comparisonStatus = limitReached
                ? "Inconclusive - resource limit reached"
                : sameOutput && sameStatus && sameErrorCodes
                    ? "Observed results match"
                    : "Mismatch detected";

            // =====================================
            // EXPECTED PROGRAM OUTPUT
            // =====================================

            string[] expectedOutput = test switch
            {
                1 => new[] { "70" },

                2 => new[] { "Pass" },

                3 => new[] { "1", "2", "3", "4", "5" },

                4 => new[] { "15.5" },

                5 => new[] { "yes" },

                6 => new[] { "Hello Mubrix" },

                7 => new[] { "23", "17", "60", "6", "2" },

                8 => new[]
                {
                    "no", "yes", "no",
                    "yes", "no", "yes"
                },

                9 => new[]
                {
                    "Odd", "Even", "Odd",
                    "Even", "Odd"
                },

                10 => new[] { "20", "10" },

                18 => new[] { "1", "2", "3" },

                19 => new[] { "Reachable" },

                20 => new[]
                {
                    "Mubrix",
                    "Pass",
                    "1", "2", "3", "4", "5",
                    "201.0",
                    "yes"
                },

                _ => System.Array.Empty<string>()
            };

            string? expectedError = test switch
            {
                11 => "RUN001",
                12 => "RUN002",
                13 => "RUN004",
                _ => null
            };

            bool MatchesExpected(ExecutionResult result)
            {
                if (expectedError != null)
                {
                    return !result.Success &&
                           result.Errors.Any(
                               e => e.Code == expectedError
                           ) &&
                           result.Output.SequenceEqual(
                               expectedOutput
                           );
                }

                return result.Success &&
                       result.Output.SequenceEqual(
                           expectedOutput
                       );
            }

            bool testPassed =
                MatchesExpected(originalExecution) &&
                MatchesExpected(optimizedExecution);

            // =====================================
            // FINAL RESULT
            // =====================================

            return Json(new
            {
                Language = "Mubrix",

                TestNumber = test,

                SourceCode = source,

                Success = execution.Success,

                TestPassed = testPassed,

                Phase = "Execution",

                OptimizationEnabled = optimize,

                Phases = new
                {
                    LexicalAnalysis = "Passed",

                    SyntaxAnalysis = "Passed",

                    SemanticAnalysis = "Passed",

                    IntermediateCodeGeneration = "Passed",

                    CodeOptimization = optimize
                        ? "Applied"
                        : "Not applied to selected execution",

                    TargetCodeGeneration = "Passed",

                    Execution = execution.Success
                        ? "Passed"
                        : "Failed"
                },

                Statistics = new
                {
                    TotalTokens = tokens.Count,

                    TotalSymbols =
                        semanticAnalyzer.Symbols.Count,

                    OriginalTacInstructions =
                        originalTac.Count,

                    OptimizedTacInstructions =
                        optimizedTac.Count,

                    RemovedInstructions =
                        optimizer.RemovedInstructions,

                    ReductionPercentage =
                        optimizer.ReductionPercentage,

                    TargetInstructions =
                        selectedTarget.Count,

                    execution.ExecutedInstructions,

                    execution.ExecutionTimeMs
                },

                AbstractSyntaxTree =
                    new AstPrinter().Print(ast),

                OriginalThreeAddressCode =
                    string.Join(
                        "\n",
                        originalTac.Select(i => i.ToString())
                    ),

                OptimizedThreeAddressCode =
                    string.Join(
                        "\n",
                        optimizedTac.Select(i => i.ToString())
                    ),

                TargetCode =
                    string.Join(
                        "\n",
                        selectedTarget.Select(i => i.ToString())
                    ),

                ExpectedOutput = expectedOutput,

                ExpectedError = expectedError,

                Output = execution.Output,

                OutputText = execution.OutputText,

                Memory = execution.Memory,

                Errors = execution.Errors,

                execution.Halted,

                OptimizationComparison = new
                {
                    SameOutput = sameOutput,

                    SameExecutionStatus = sameStatus,

                    SameErrorCodes = sameErrorCodes,

                    Status = comparisonStatus,

                    OriginalOutput =
                        originalExecution.Output,

                    OptimizedOutput =
                        optimizedExecution.Output,

                    OriginalExecutedInstructions =
                        originalExecution.ExecutedInstructions,

                    OptimizedExecutedInstructions =
                        optimizedExecution.ExecutedInstructions,

                    OriginalExecutionTimeMs =
                        originalExecution.ExecutionTimeMs,

                    OptimizedExecutionTimeMs =
                        optimizedExecution.ExecutionTimeMs
                }
            });
        }
    }
}
