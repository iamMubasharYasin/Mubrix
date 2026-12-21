
using System.Collections.Generic;
using Mubrix.Compiler;

namespace Mubrix.Models
{
    public class CompilerResponse
    {
        public string Language { get; set; } = "Mubrix";

        public bool Success { get; set; }

        public string CurrentPhase { get; set; } = string.Empty;

        public bool OptimizationEnabled { get; set; }

        // Phase status

        public Dictionary<string, string> Phases
        {
            get;
            set;
        } = new()
        {
            ["Lexical Analysis"] = "Pending",
            ["Syntax Analysis"] = "Pending",
            ["Semantic Analysis"] = "Pending",
            ["Intermediate Code Generation"] = "Pending",
            ["Code Optimization"] = "Pending",
            ["Target Code Generation"] = "Pending",
            ["Execution"] = "Pending"
        };

        // Phase 1: Tokens

        public List<Token> Tokens { get; set; } = new();

        // Phase 2: Abstract Syntax Tree

        public string AbstractSyntaxTree
        {
            get;
            set;
        } = string.Empty;

        // Phase 3: Symbol Table

        public List<Symbol> SymbolTable
        {
            get;
            set;
        } = new();

        // Phase 4: Intermediate Code

        public List<TacInstruction> OriginalTac
        {
            get;
            set;
        } = new();

        public string OriginalThreeAddressCode
        {
            get;
            set;
        } = string.Empty;

        // Phase 5: Optimized Code

        public List<TacInstruction> OptimizedTac
        {
            get;
            set;
        } = new();

        public string OptimizedThreeAddressCode
        {
            get;
            set;
        } = string.Empty;

        // Phase 6: Target Code

        public List<TargetInstruction> TargetInstructions
        {
            get;
            set;
        } = new();

        public string TargetCode
        {
            get;
            set;
        } = string.Empty;

        // Phase 7: Execution

        public List<string> Output
        {
            get;
            set;
        } = new();

        public string OutputText
        {
            get;
            set;
        } = string.Empty;

        public Dictionary<string, object> Memory
        {
            get;
            set;
        } = new();

        public bool Halted { get; set; }

        // Diagnostics

        public List<CompilerError> Errors
        {
            get;
            set;
        } = new();

        // Statistics

        public int TotalTokens => Tokens.Count;

        public int TotalSymbols => SymbolTable.Count;

        public int TotalStatements { get; set; }

        public int TotalErrors => Errors.Count;

        public int OriginalInstructionCount =>
            OriginalTac.Count;

        public int OptimizedInstructionCount =>
            OptimizedTac.Count;

        public int RemovedInstructions { get; set; }

        public double ReductionPercentage { get; set; }

        public int TargetInstructionCount =>
            TargetInstructions.Count;

        public int ExecutedInstructions { get; set; }

        public double CompilationTimeMs { get; set; }

        public double ExecutionTimeMs { get; set; }
    }
}
