
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Mubrix.Compiler
{
    public class CodeOptimizer
    {
        private readonly Dictionary<string, string> _constants =
            new(StringComparer.Ordinal);

        private readonly Dictionary<string, string> _copies =
            new(StringComparer.Ordinal);

        public int OriginalCount { get; private set; }

        public int OptimizedCount { get; private set; }

        public int RemovedInstructions =>
            OriginalCount - OptimizedCount;

        public double ReductionPercentage =>
            OriginalCount == 0
                ? 0
                : Math.Round(
                    RemovedInstructions * 100.0 / OriginalCount,
                    2
                );

        // ==========================================
        // MAIN OPTIMIZATION
        // ==========================================

        public List<TacInstruction> Optimize(
            List<TacInstruction> instructions)
        {
            OriginalCount = instructions.Count;

            var result = new List<TacInstruction>(instructions);

            // Repeat until stable or iteration limit reached
            for (int pass = 0; pass < 10; pass++)
            {
                var previous = result;

                result = OptimizePass(result);

                result = RemoveUnreachableCode(result);

                result = RemoveUnusedTemporaries(result);

                if (previous.SequenceEqual(result))
                    break;
            }

            OptimizedCount = result.Count;

            return result;
        }

        // ==========================================
        // OPTIMIZATION PASS
        // ==========================================

        private List<TacInstruction> OptimizePass(
            List<TacInstruction> instructions)
        {
            _constants.Clear();
            _copies.Clear();

            var result = new List<TacInstruction>();

            foreach (var instruction in instructions)
            {
                // Labels may receive control from another path
                if (instruction.OpCode == TacOpCode.Label)
                {
                    ClearKnowledge();

                    result.Add(instruction);
                    continue;
                }

                var current = instruction;

                // Substitute value operands only
                if (current.OpCode != TacOpCode.Declare)
                {
                    current = current with
                    {
                        Arg1 = Resolve(current.Arg1),
                        Arg2 = Resolve(current.Arg2)
                    };
                }

                current = FoldConstants(current);

                current = Simplify(current);

                // Simplify constant conditional jumps
                if (current.OpCode == TacOpCode.IfFalse)
                {
                    if (current.Arg1 == "yes")
                    {
                        // Condition is always true
                        ClearKnowledge();
                        continue;
                    }

                    if (current.Arg1 == "no")
                    {
                        current = new TacInstruction(
                            TacOpCode.Goto,
                            Result: current.Result
                        );
                    }
                }

                UpdateKnowledge(current);

                result.Add(current);

                // Do not propagate facts across branches
                if (current.OpCode == TacOpCode.Goto ||
                    current.OpCode == TacOpCode.IfFalse)
                {
                    ClearKnowledge();
                }
            }

            return result;
        }

        // ==========================================
        // CONSTANT AND COPY PROPAGATION
        // ==========================================

        private string? Resolve(string? operand)
        {
            if (operand == null)
                return null;

            var visited = new HashSet<string>(
                StringComparer.Ordinal
            );

            string current = operand;

            while (visited.Add(current))
            {
                if (_constants.TryGetValue(
                    current, out var constant))
                {
                    return constant;
                }

                if (_copies.TryGetValue(
                    current, out var copy))
                {
                    current = copy;
                    continue;
                }

                break;
            }

            return current;
        }

        private void UpdateKnowledge(
            TacInstruction instruction)
        {
            if (instruction.Result == null)
                return;

            if (instruction.OpCode == TacOpCode.Label ||
                instruction.OpCode == TacOpCode.Goto ||
                instruction.OpCode == TacOpCode.IfFalse)
            {
                return;
            }

            string target = instruction.Result;

            Invalidate(target);

            if (instruction.OpCode != TacOpCode.Assign ||
                instruction.Arg1 == null)
            {
                return;
            }

            string value = instruction.Arg1;

            if (IsLiteral(value))
            {
                _constants[target] = value;
            }
            else if (value != target)
            {
                _copies[target] = value;
            }
        }

        private void Invalidate(string variable)
        {
            var affected = new HashSet<string>(
                StringComparer.Ordinal
            )
            {
                variable
            };

            bool changed;

            do
            {
                changed = false;

                foreach (var copy in _copies)
                {
                    if (affected.Contains(copy.Value) &&
                        affected.Add(copy.Key))
                    {
                        changed = true;
                    }
                }
            }
            while (changed);

            foreach (string name in affected)
            {
                _constants.Remove(name);
                _copies.Remove(name);
            }
        }

        private void ClearKnowledge()
        {
            _constants.Clear();
            _copies.Clear();
        }

        // ==========================================
        // CONSTANT FOLDING
        // ==========================================

        private TacInstruction FoldConstants(
            TacInstruction instruction)
        {
            string? a = instruction.Arg1;
            string? b = instruction.Arg2;

            if (a == null || instruction.Result == null)
                return instruction;

            try
            {
                // Unary logical NOT
                if (instruction.OpCode == TacOpCode.Not &&
                    TryLogic(a, out bool unary))
                {
                    return AsAssignment(
                        instruction,
                        unary ? "no" : "yes"
                    );
                }

                // Integer-to-fraction conversion
                if (instruction.OpCode ==
                    TacOpCode.ConvertToFraction &&
                    TryInteger(a, out int integer))
                {
                    return AsAssignment(
                        instruction,
                        FormatFraction(integer)
                    );
                }

                if (b == null)
                    return instruction;

                // Boolean operations
                if (TryLogic(a, out bool leftLogic) &&
                    TryLogic(b, out bool rightLogic))
                {
                    bool? value = instruction.OpCode switch
                    {
                        TacOpCode.And =>
                            leftLogic && rightLogic,

                        TacOpCode.Or =>
                            leftLogic || rightLogic,

                        TacOpCode.Equal =>
                            leftLogic == rightLogic,

                        TacOpCode.NotEqual =>
                            leftLogic != rightLogic,

                        _ => null
                    };

                    if (value.HasValue)
                    {
                        return AsAssignment(
                            instruction,
                            value.Value ? "yes" : "no"
                        );
                    }
                }

                // Text operations
                if (IsText(a) && IsText(b))
                {
                    string left = a[1..^1];
                    string right = b[1..^1];

                    string? value = instruction.OpCode switch
                    {
                        TacOpCode.Add =>
                            "\"" + left + right + "\"",

                        TacOpCode.Equal =>
                            left == right ? "yes" : "no",

                        TacOpCode.NotEqual =>
                            left != right ? "yes" : "no",

                        _ => null
                    };

                    if (value != null)
                    {
                        return AsAssignment(
                            instruction,
                            value
                        );
                    }
                }

                // Integer arithmetic
                if (TryInteger(a, out int x) &&
                    TryInteger(b, out int y))
                {
                    string? value = FoldIntegers(
                        instruction.OpCode,
                        x,
                        y
                    );

                    if (value != null)
                    {
                        return AsAssignment(
                            instruction,
                            value
                        );
                    }
                }

                // Decimal arithmetic and comparisons
                else if (TryNumeric(a, out decimal p) &&
                         TryNumeric(b, out decimal q))
                {
                    string? value = FoldFractions(
                        instruction.OpCode,
                        p,
                        q
                    );

                    if (value != null)
                    {
                        return AsAssignment(
                            instruction,
                            value
                        );
                    }
                }
            }
            catch (ArithmeticException)
            {
                // Preserve operations that may produce
                // runtime overflow or division-by-zero errors.
                return instruction;
            }

            return instruction;
        }

        // ==========================================
        // INTEGER CONSTANT EVALUATION
        // ==========================================

        private string? FoldIntegers(
            TacOpCode op,
            int a,
            int b)
        {
            return op switch
            {
                TacOpCode.Add =>
                    FormatInteger(checked(a + b)),

                TacOpCode.Subtract =>
                    FormatInteger(checked(a - b)),

                TacOpCode.Multiply =>
                    FormatInteger(checked(a * b)),

                TacOpCode.Divide =>
                    FormatInteger(checked(a / b)),

                TacOpCode.Modulus =>
                    FormatInteger(a % b),

                TacOpCode.GreaterThan =>
                    FormatLogic(a > b),

                TacOpCode.LessThan =>
                    FormatLogic(a < b),

                TacOpCode.GreaterThanOrEqual =>
                    FormatLogic(a >= b),

                TacOpCode.LessThanOrEqual =>
                    FormatLogic(a <= b),

                TacOpCode.Equal =>
                    FormatLogic(a == b),

                TacOpCode.NotEqual =>
                    FormatLogic(a != b),

                _ => null
            };
        }

        // ==========================================
        // FRACTION CONSTANT EVALUATION
        // ==========================================

        private string? FoldFractions(
            TacOpCode op,
            decimal a,
            decimal b)
        {
            return op switch
            {
                TacOpCode.Add =>
                    FormatFraction(a + b),

                TacOpCode.Subtract =>
                    FormatFraction(a - b),

                TacOpCode.Multiply =>
                    FormatFraction(a * b),

                TacOpCode.Divide =>
                    FormatFraction(a / b),

                TacOpCode.Modulus =>
                    FormatFraction(a % b),

                TacOpCode.GreaterThan =>
                    FormatLogic(a > b),

                TacOpCode.LessThan =>
                    FormatLogic(a < b),

                TacOpCode.GreaterThanOrEqual =>
                    FormatLogic(a >= b),

                TacOpCode.LessThanOrEqual =>
                    FormatLogic(a <= b),

                TacOpCode.Equal =>
                    FormatLogic(a == b),

                TacOpCode.NotEqual =>
                    FormatLogic(a != b),

                _ => null
            };
        }

        // ==========================================
        // ALGEBRAIC SIMPLIFICATION
        // ==========================================

        private TacInstruction Simplify(
            TacInstruction instruction)
        {
            string? a = instruction.Arg1;
            string? b = instruction.Arg2;

            if (a == null || b == null)
                return instruction;

            // Use integer identities only.
            // Mixed numeric expressions already contain
            // explicit fraction conversions in generated TAC.

            switch (instruction.OpCode)
            {
                case TacOpCode.Add:

                    if (b == "0")
                        return AsAssignment(instruction, a);

                    if (a == "0")
                        return AsAssignment(instruction, b);

                    break;

                case TacOpCode.Subtract:

                    if (b == "0")
                        return AsAssignment(instruction, a);

                    break;

                case TacOpCode.Multiply:

                    if (b == "1")
                        return AsAssignment(instruction, a);

                    if (a == "1")
                        return AsAssignment(instruction, b);

                    break;

                case TacOpCode.Divide:

                    if (b == "1")
                        return AsAssignment(instruction, a);

                    break;
            }

            return instruction;
        }

        // ==========================================
        // UNREACHABLE CODE ELIMINATION
        // ==========================================

        private List<TacInstruction> RemoveUnreachableCode(
            List<TacInstruction> instructions)
        {
            var labels = new Dictionary<string, int>(
                StringComparer.Ordinal
            );

            for (int i = 0; i < instructions.Count; i++)
            {
                if (instructions[i].OpCode == TacOpCode.Label &&
                    instructions[i].Result != null)
                {
                    labels[instructions[i].Result!] = i;
                }
            }

            var reachable = new HashSet<int>();
            var pending = new Stack<int>();

            if (instructions.Count > 0)
                pending.Push(0);

            while (pending.Count > 0)
            {
                int index = pending.Pop();

                if (index < 0 ||
                    index >= instructions.Count ||
                    !reachable.Add(index))
                {
                    continue;
                }

                var instruction = instructions[index];

                if (instruction.OpCode == TacOpCode.Goto ||
                    instruction.OpCode == TacOpCode.IfFalse)
                {
                    if (instruction.Result != null &&
                        labels.TryGetValue(
                            instruction.Result,
                            out int destination))
                    {
                        pending.Push(destination);
                    }
                }

                if (instruction.OpCode != TacOpCode.Goto)
                {
                    pending.Push(index + 1);
                }
            }

            return instructions
                .Where((instruction, index) =>
                    reachable.Contains(index))
                .ToList();
        }

        // ==========================================
        // UNUSED TEMPORARY ELIMINATION
        // ==========================================

        private List<TacInstruction> RemoveUnusedTemporaries(
            List<TacInstruction> instructions)
        {
            var used = new HashSet<string>(
                StringComparer.Ordinal
            );

            foreach (var instruction in instructions)
            {
                if (instruction.Arg1 != null &&
                    instruction.Arg1.StartsWith("$t"))
                {
                    used.Add(instruction.Arg1);
                }

                if (instruction.Arg2 != null &&
                    instruction.Arg2.StartsWith("$t"))
                {
                    used.Add(instruction.Arg2);
                }
            }

            return instructions.Where(instruction =>
            {
                bool isUnusedTemp =
                    instruction.Result != null &&
                    instruction.Result.StartsWith("$t") &&
                    !used.Contains(instruction.Result);

                // Remove only safe temporary assignments.
                // Keep potentially failing arithmetic operations.

                if (isUnusedTemp &&
                    instruction.OpCode == TacOpCode.Assign)
                {
                    return false;
                }

                return true;

            }).ToList();
        }

        // ==========================================
        // HELPER FUNCTIONS
        // ==========================================

        private TacInstruction AsAssignment(
            TacInstruction instruction,
            string value)
        {
            return new TacInstruction(
                TacOpCode.Assign,
                Arg1: value,
                Result: instruction.Result
            );
        }

        private bool TryInteger(string value, out int result)
        {
            return int.TryParse(
                value,
                NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture,
                out result
            );
        }

        private bool TryNumeric(
            string value,
            out decimal result)
        {
            return decimal.TryParse(
                value,
                NumberStyles.AllowLeadingSign |
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out result
            );
        }

        private bool TryLogic(string value, out bool result)
        {
            result = value == "yes";

            return value == "yes" || value == "no";
        }

        private bool IsText(string value)
        {
            return value.Length >= 2 &&
                   value.StartsWith("\"") &&
                   value.EndsWith("\"");
        }

        private bool IsLiteral(string value)
        {
            return IsText(value) ||
                   TryLogic(value, out _) ||
                   TryNumeric(value, out _);
        }

        private string FormatInteger(int value)
        {
            return value.ToString(
                CultureInfo.InvariantCulture
            );
        }

        private string FormatFraction(decimal value)
        {
            string result = value.ToString(
                "0.0###########################",
                CultureInfo.InvariantCulture
            );

            return result;
        }

        private string FormatLogic(bool value)
        {
            return value ? "yes" : "no";
        }
    }
}
