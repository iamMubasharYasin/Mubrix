
using System;
using System.Diagnostics;
using System.Linq;
using Mubrix.Compiler;
using Mubrix.Models;

namespace Mubrix.Services
{
    public class CompilerService
    {
        public const int MaxSourceLength = 20_000;

        public const int MaxTokens = 5_000;

        public const int MaxNestingDepth = 64;

        // ==========================================
        // MAIN COMPILER PIPELINE
        // ==========================================

        public CompilerResponse Compile(
            CompilerRequest request)
        {
            var response = new CompilerResponse
            {
                OptimizationEnabled = request.Optimize
            };

            var stopwatch = Stopwatch.StartNew();

            try
            {
                // ==================================
                // SOURCE VALIDATION
                // ==================================

                string source =
                    request.SourceCode ?? string.Empty;

                response.CurrentPhase = "Validation";

                if (source.Length > MaxSourceLength)
                {
                    response.Errors.Add(
                        new CompilerError(
                            "SYS001",
                            "Validation",
                            $"Source code exceeds " +
                            $"{MaxSourceLength} characters.",
                            0,
                            0
                        )
                    );

                    return response;
                }

                // ==================================
                // PHASE 1: LEXICAL ANALYSIS
                // ==================================

                response.CurrentPhase =
                    "Lexical Analysis";

                var lexer = new Lexer(source);

                var tokens = lexer.Tokenize();

                response.Tokens = tokens;

                if (lexer.Errors.Count > 0)
                {
                    response.Errors.AddRange(
                        lexer.Errors
                    );

                    response.Phases[
                        "Lexical Analysis"
                    ] = "Failed";

                    return response;
                }

                if (tokens.Count > MaxTokens)
                {
                    response.Errors.Add(
                        new CompilerError(
                            "SYS002",
                            "Lexical Analysis",
                            "Token limit exceeded.",
                            0,
                            0
                        )
                    );

                    response.Phases[
                        "Lexical Analysis"
                    ] = "Failed";

                    return response;
                }

                response.Phases[
                    "Lexical Analysis"
                ] = "Passed";

                // ==================================
                // PHASE 2: SYNTAX ANALYSIS
                // ==================================

                response.CurrentPhase =
                    "Syntax Analysis";

                // Basic nesting protection

                int nestingDepth = 0;
                int consecutiveNot = 0;

                foreach (var token in tokens)
                {
                    if (token.Type ==
                            TokenType.LeftParenthesis ||
                        token.Type ==
                            TokenType.LeftBrace)
                    {
                        nestingDepth++;
                    }
                    else if (
                        token.Type ==
                            TokenType.RightParenthesis ||
                        token.Type ==
                            TokenType.RightBrace)
                    {
                        nestingDepth = Math.Max(
                            0,
                            nestingDepth - 1
                        );
                    }

                    consecutiveNot =
                        token.Type == TokenType.Not
                            ? consecutiveNot + 1
                            : 0;

                    if (nestingDepth > MaxNestingDepth ||
                        consecutiveNot > MaxNestingDepth)
                    {
                        response.Errors.Add(
                            new CompilerError(
                                "SYS003",
                                "Syntax Analysis",
                                "Maximum nesting depth exceeded.",
                                token.Line,
                                token.Column
                            )
                        );

                        response.Phases[
                            "Syntax Analysis"
                        ] = "Failed";

                        return response;
                    }
                }

                var parser = new Parser(tokens);

                var ast = parser.Parse();

                if (ast == null ||
                    parser.Errors.Count > 0)
                {
                    response.Errors.AddRange(
                        parser.Errors
                    );

                    response.Phases[
                        "Syntax Analysis"
                    ] = "Failed";

                    return response;
                }

                response.TotalStatements =
                    ast.Statements.Count;

                response.AbstractSyntaxTree =
                    new AstPrinter().Print(ast);

                response.Phases[
                    "Syntax Analysis"
                ] = "Passed";

                // ==================================
                // PHASE 3: SEMANTIC ANALYSIS
                // ==================================

                response.CurrentPhase =
                    "Semantic Analysis";

                var semanticAnalyzer =
                    new SemanticAnalyzer();

                bool semanticSuccess =
                    semanticAnalyzer.Analyze(ast);

                response.SymbolTable =
                    semanticAnalyzer.Symbols.ToList();

                if (!semanticSuccess)
                {
                    response.Errors.AddRange(
                        semanticAnalyzer.Errors
                    );

                    response.Phases[
                        "Semantic Analysis"
                    ] = "Failed";

                    return response;
                }

                response.Phases[
                    "Semantic Analysis"
                ] = "Passed";

                // ==================================
                // PHASE 4: INTERMEDIATE CODE
                // ==================================

                response.CurrentPhase =
                    "Intermediate Code Generation";

                var tacGenerator =
                    new TacGenerator();

                var originalTac =
                    tacGenerator.Generate(ast);

                response.OriginalTac =
                    originalTac;

                response.OriginalThreeAddressCode =
                    string.Join(
                        Environment.NewLine,
                        originalTac.Select(
                            instruction =>
                                instruction.ToString()
                        )
                    );

                response.Phases[
                    "Intermediate Code Generation"
                ] = "Passed";

                // ==================================
                // PHASE 5: CODE OPTIMIZATION
                // ==================================

                response.CurrentPhase =
                    "Code Optimization";

                var selectedTac = originalTac;

                if (request.Optimize)
                {
                    var optimizer =
                        new CodeOptimizer();

                    selectedTac =
                        optimizer.Optimize(originalTac);

                    response.RemovedInstructions =
                        optimizer.RemovedInstructions;

                    response.ReductionPercentage =
                        optimizer.ReductionPercentage;

                    response.Phases[
                        "Code Optimization"
                    ] = "Passed";
                }
                else
                {
                    response.Phases[
                        "Code Optimization"
                    ] = "Skipped";
                }

                response.OptimizedTac =
                    selectedTac.ToList();

                response.OptimizedThreeAddressCode =
                    string.Join(
                        Environment.NewLine,
                        selectedTac.Select(
                            instruction =>
                                instruction.ToString()
                        )
                    );

                // ==================================
                // PHASE 6: TARGET CODE GENERATION
                // ==================================

                response.CurrentPhase =
                    "Target Code Generation";

                var targetGenerator =
                    new TargetCodeGenerator();

                var targetInstructions =
                    targetGenerator.Generate(selectedTac);

                response.TargetInstructions =
                    targetInstructions;

                response.TargetCode =
                    targetGenerator.GetTargetCode();

                response.Phases[
                    "Target Code Generation"
                ] = "Passed";

                // Compilation finished

                stopwatch.Stop();

                response.CompilationTimeMs =
                    stopwatch.Elapsed.TotalMilliseconds;

                // ==================================
                // COMPILE-ONLY MODE
                // ==================================

                if (!request.Execute)
                {
                    response.Phases[
                        "Execution"
                    ] = "Skipped";

                    response.Success = true;

                    response.CurrentPhase =
                        "Compilation Completed";

                    return response;
                }

                // ==================================
                // PHASE 7: EXECUTION
                // ==================================

                response.CurrentPhase =
                    "Execution";

                var virtualMachine =
                    new VirtualMachine();

                var execution =
                    virtualMachine.Execute(
                        targetInstructions
                    );

                response.Output =
                    execution.Output;

                response.OutputText =
                    execution.OutputText;

                response.Memory =
                    execution.Memory;

                response.ExecutedInstructions =
                    execution.ExecutedInstructions;

                response.ExecutionTimeMs =
                    execution.ExecutionTimeMs;

                response.Halted =
                    execution.Halted;

                response.Errors.AddRange(
                    execution.Errors
                );

                response.Success =
                    execution.Success;

                response.Phases["Execution"] =
                    execution.Success
                        ? "Passed"
                        : "Failed";

                response.CurrentPhase =
                    execution.Success
                        ? "Completed"
                        : "Execution";

                return response;
            }
            catch (Exception)
            {
                response.Success = false;

                response.Errors.Add(
                    new CompilerError(
                        "SYS500",
                        response.CurrentPhase,
                        "An internal compiler error occurred.",
                        0,
                        0
                    )
                );

                if (response.Phases.ContainsKey(
                    response.CurrentPhase))
                {
                    response.Phases[
                        response.CurrentPhase
                    ] = "Failed";
                }

                return response;
            }
            finally
            {
                if (stopwatch.IsRunning)
                {
                    stopwatch.Stop();

                    response.CompilationTimeMs =
                        stopwatch.Elapsed.TotalMilliseconds;
                }

                // Remaining phases were not executed

                var pendingPhases =
                    response.Phases
                        .Where(p => p.Value == "Pending")
                        .Select(p => p.Key)
                        .ToList();

                foreach (var phase in pendingPhases)
                {
                    response.Phases[phase] =
                        "Not Started";
                }
            }
        }
    }
}
