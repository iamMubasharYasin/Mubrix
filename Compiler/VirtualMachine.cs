
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;

namespace Mubrix.Compiler
{
    public class VirtualMachine
    {
        private readonly Dictionary<string, object> _memory =
            new(StringComparer.Ordinal);

        private readonly Dictionary<string, DataType> _types =
            new(StringComparer.Ordinal);

        private readonly Dictionary<string, int> _labels =
            new(StringComparer.Ordinal);

        private readonly List<string> _output = new();

        private readonly List<CompilerError> _errors = new();

        private int _instructionPointer;

        private int _executedInstructions;

        private bool _halted;

        // Safety limits
        public const int MaxInstructions = 100_000;

        public const int MaxOutputLines = 5_000;

        public const int MaxTextLength = 100_000;

        public const int MaxOutputCharacters = 500_000;

        private int _outputCharacters;

        // ==========================================
        // MAIN EXECUTION METHOD
        // ==========================================

        public ExecutionResult Execute(
            List<TargetInstruction> instructions)
        {
            Reset();

            var stopwatch = Stopwatch.StartNew();

            try
            {
                BuildLabelTable(instructions);

                while (!_halted &&
                       _instructionPointer < instructions.Count)
                {
                    if (_executedInstructions >= MaxInstructions)
                    {
                        throw new RuntimeException(
                            "RUN004",
                            "Execution limit exceeded. " +
                            "Possible infinite loop."
                        );
                    }

                    var instruction =
                        instructions[_instructionPointer];

                    _executedInstructions++;

                    ExecuteInstruction(instruction);
                }

                if (!_halted)
                {
                    throw new RuntimeException(
                        "RUN007",
                        "Program ended without HALT."
                    );
                }
            }
            catch (DivideByZeroException)
            {
                ReportError(
                    "RUN001",
                    "Division or modulus by zero."
                );
            }
            catch (OverflowException)
            {
                ReportError(
                    "RUN002",
                    "Numeric overflow occurred."
                );
            }
            catch (RuntimeException exception)
            {
                ReportError(
                    exception.Code,
                    exception.Message
                );
            }
            catch (InvalidOperationException exception)
            {
                ReportError(
                    "RUN007",
                    exception.Message
                );
            }

            stopwatch.Stop();

            return new ExecutionResult
            {
                Success = _errors.Count == 0 && _halted,

                Output = new List<string>(_output),

                Errors = new List<CompilerError>(_errors),

                Memory = new Dictionary<string, object>(
                    _memory
                ),

                ExecutedInstructions =
                    _executedInstructions,

                ExecutionTimeMs =
                    stopwatch.Elapsed.TotalMilliseconds,

                Halted = _halted
            };
        }

        // ==========================================
        // RESET VIRTUAL MACHINE
        // ==========================================

        private void Reset()
        {
            _memory.Clear();
            _types.Clear();
            _labels.Clear();
            _output.Clear();
            _errors.Clear();

            _instructionPointer = 0;
            _executedInstructions = 0;
            _outputCharacters = 0;
            _halted = false;
        }

        // ==========================================
        // LABEL TABLE
        // ==========================================

        private void BuildLabelTable(
            List<TargetInstruction> instructions)
        {
            for (int i = 0; i < instructions.Count; i++)
            {
                var instruction = instructions[i];

                if (instruction.OpCode == TargetOpCode.LABEL)
                {
                    string label = instruction.Operand1!;

                    if (!_labels.TryAdd(label, i))
                    {
                        throw new RuntimeException(
                            "RUN005",
                            $"Duplicate label: {label}"
                        );
                    }
                }
            }
        }

        // ==========================================
        // EXECUTE TARGET INSTRUCTION
        // ==========================================

        private void ExecuteInstruction(
            TargetInstruction instruction)
        {
            switch (instruction.OpCode)
            {
                // Memory declaration

                case TargetOpCode.DECL:

                    DeclareVariable(
                        instruction.Operand1!,
                        instruction.Operand2!
                    );

                    break;

                // Assignment

                case TargetOpCode.MOV:

                    Store(
                        instruction.Operand1!,
                        Read(instruction.Operand2!)
                    );

                    break;

                // Arithmetic operations

                case TargetOpCode.ADD:
                case TargetOpCode.SUB:
                case TargetOpCode.MUL:
                case TargetOpCode.DIV:
                case TargetOpCode.MOD:

                    ExecuteArithmetic(instruction);

                    break;

                // Relational operations

                case TargetOpCode.CMP_GT:
                case TargetOpCode.CMP_LT:
                case TargetOpCode.CMP_GE:
                case TargetOpCode.CMP_LE:
                case TargetOpCode.CMP_EQ:
                case TargetOpCode.CMP_NE:

                    ExecuteComparison(instruction);

                    break;

                // Logical operations

                case TargetOpCode.AND:
                case TargetOpCode.OR:

                    ExecuteLogical(instruction);

                    break;

                case TargetOpCode.NOT:

                    Store(
                        instruction.Operand1!,
                        !ReadLogic(instruction.Operand2!)
                    );

                    break;

                // Type conversion

                case TargetOpCode.I2F:

                    Store(
                        instruction.Operand1!,
                        ToDecimal(
                            Read(instruction.Operand2!)
                        )
                    );

                    break;

                // Label instruction

                case TargetOpCode.LABEL:

                    break;

                // Unconditional jump

                case TargetOpCode.JMP:

                    Jump(instruction.Operand1!);

                    return;

                // Conditional jump

                case TargetOpCode.JZ:

                    if (!ReadLogic(instruction.Operand1!))
                    {
                        Jump(instruction.Operand2!);

                        return;
                    }

                    break;

                // Output instruction

                case TargetOpCode.PRINT:

                    Print(
                        Read(instruction.Operand1!)
                    );

                    break;

                // Stop program

                case TargetOpCode.HALT:

                    _halted = true;

                    return;

                default:

                    throw new RuntimeException(
                        "RUN007",
                        $"Unsupported instruction: " +
                        $"{instruction.OpCode}"
                    );
            }

            _instructionPointer++;
        }

        // ==========================================
        // VARIABLE DECLARATION
        // ==========================================

        private void DeclareVariable(
            string typeName,
            string name)
        {
            DataType type = typeName switch
            {
                "NUMBER" => DataType.Number,

                "FRACTION" => DataType.Fraction,

                "TEXT" => DataType.Text,

                "LOGIC" => DataType.Logic,

                _ => throw new RuntimeException(
                    "RUN006",
                    $"Unknown data type: {typeName}"
                )
            };

            _types[name] = type;

            // Reset on each declaration.
            // Local declarations can execute repeatedly.

            _memory[name] = type switch
            {
                DataType.Number => (object)0,

                DataType.Fraction => (object)0m,

                DataType.Text => string.Empty,

                DataType.Logic => false,

                _ => throw new InvalidOperationException(
                    "Unsupported variable type."
                )
            };
        }

        // ==========================================
        // READ OPERAND
        // ==========================================

        private object Read(string operand)
        {
            // Text literal

            if (operand.Length >= 2 &&
                operand.StartsWith("\"") &&
                operand.EndsWith("\""))
            {
                string text = operand[1..^1];

                ValidateText(text);

                return text;
            }

            // Logic literals

            if (operand == "yes")
                return true;

            if (operand == "no")
                return false;

            // Integer literal

            if (int.TryParse(
                operand,
                NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture,
                out int integer))
            {
                return integer;
            }

            // Fraction literal

            if (operand.Contains('.') &&
                decimal.TryParse(
                    operand,
                    NumberStyles.AllowLeadingSign |
                    NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture,
                    out decimal fraction))
            {
                return fraction;
            }

            // Variable or temporary address

            if (_memory.TryGetValue(
                operand,
                out object? value))
            {
                return value;
            }

            throw new RuntimeException(
                "RUN003",
                $"Unknown memory address: {operand}"
            );
        }

        // ==========================================
        // STORE VALUE IN MEMORY
        // ==========================================

        private void Store(string name, object value)
        {
            if (_types.TryGetValue(
                name,
                out DataType type))
            {
                value = type switch
                {
                    DataType.Number when value is int =>
                        value,

                    DataType.Fraction when
                        value is int or decimal =>
                        ToDecimal(value),

                    DataType.Text when value is string =>
                        value,

                    DataType.Logic when value is bool =>
                        value,

                    _ => throw new RuntimeException(
                        "RUN006",
                        $"Invalid value for variable '{name}'."
                    )
                };
            }
            else if (!name.StartsWith("$t",
                         StringComparison.Ordinal))
            {
                throw new RuntimeException(
                    "RUN003",
                    $"Undeclared memory address: {name}"
                );
            }

            if (value is string text)
                ValidateText(text);

            _memory[name] = value;
        }

        // ==========================================
        // ARITHMETIC EXECUTION
        // ==========================================

        private void ExecuteArithmetic(
            TargetInstruction instruction)
        {
            object left = Read(instruction.Operand2!);

            object right = Read(instruction.Operand3!);

            object result;

            // Text concatenation

            if (instruction.OpCode == TargetOpCode.ADD &&
                left is string leftText &&
                right is string rightText)
            {
                if ((long)leftText.Length +
                    rightText.Length > MaxTextLength)
                {
                    throw new RuntimeException(
                        "RUN008",
                        "Text length limit exceeded."
                    );
                }

                result = leftText + rightText;
            }

            // Integer arithmetic

            else if (left is int a && right is int b)
            {
                result = instruction.OpCode switch
                {
                    TargetOpCode.ADD =>
                        checked(a + b),

                    TargetOpCode.SUB =>
                        checked(a - b),

                    TargetOpCode.MUL =>
                        checked(a * b),

                    TargetOpCode.DIV =>
                        checked(a / b),

                    TargetOpCode.MOD =>
                        a % b,

                    _ => throw new InvalidOperationException(
                        "Invalid integer operation."
                    )
                };
            }

            // Fraction arithmetic

            else if (IsNumeric(left) &&
                     IsNumeric(right))
            {
                decimal aDecimal = ToDecimal(left);

                decimal bDecimal = ToDecimal(right);

                result = instruction.OpCode switch
                {
                    TargetOpCode.ADD =>
                        aDecimal + bDecimal,

                    TargetOpCode.SUB =>
                        aDecimal - bDecimal,

                    TargetOpCode.MUL =>
                        aDecimal * bDecimal,

                    TargetOpCode.DIV =>
                        aDecimal / bDecimal,

                    TargetOpCode.MOD =>
                        aDecimal % bDecimal,

                    _ => throw new InvalidOperationException(
                        "Invalid fraction operation."
                    )
                };
            }
            else
            {
                throw new RuntimeException(
                    "RUN006",
                    "Invalid arithmetic operands."
                );
            }

            Store(
                instruction.Operand1!,
                result
            );
        }

        // ==========================================
        // COMPARISON EXECUTION
        // ==========================================

        private void ExecuteComparison(
            TargetInstruction instruction)
        {
            object left = Read(instruction.Operand2!);

            object right = Read(instruction.Operand3!);

            bool result;

            if (instruction.OpCode == TargetOpCode.CMP_EQ)
            {
                result = AreEqual(left, right);
            }
            else if (instruction.OpCode ==
                     TargetOpCode.CMP_NE)
            {
                result = !AreEqual(left, right);
            }
            else
            {
                decimal a = ToDecimal(left);

                decimal b = ToDecimal(right);

                result = instruction.OpCode switch
                {
                    TargetOpCode.CMP_GT => a > b,

                    TargetOpCode.CMP_LT => a < b,

                    TargetOpCode.CMP_GE => a >= b,

                    TargetOpCode.CMP_LE => a <= b,

                    _ => throw new InvalidOperationException(
                        "Invalid comparison operation."
                    )
                };
            }

            Store(
                instruction.Operand1!,
                result
            );
        }

        // ==========================================
        // LOGICAL EXECUTION
        // ==========================================

        private void ExecuteLogical(
            TargetInstruction instruction)
        {
            bool left =
                ReadLogic(instruction.Operand2!);

            bool right =
                ReadLogic(instruction.Operand3!);

            bool result = instruction.OpCode switch
            {
                TargetOpCode.AND => left && right,

                TargetOpCode.OR => left || right,

                _ => throw new InvalidOperationException(
                    "Invalid logical operation."
                )
            };

            Store(
                instruction.Operand1!,
                result
            );
        }

        // ==========================================
        // JUMP TO LABEL
        // ==========================================

        private void Jump(string label)
        {
            if (!_labels.TryGetValue(
                label,
                out int destination))
            {
                throw new RuntimeException(
                    "RUN005",
                    $"Unknown label: {label}"
                );
            }

            _instructionPointer = destination;
        }

        // ==========================================
        // PRINT OUTPUT
        // ==========================================

        private void Print(object value)
        {
            string text = FormatValue(value);

            if (_output.Count >= MaxOutputLines ||
                (long)_outputCharacters +
                text.Length > MaxOutputCharacters)
            {
                throw new RuntimeException(
                    "RUN008",
                    "Program output limit exceeded."
                );
            }

            _output.Add(text);

            _outputCharacters += text.Length;
        }

        // ==========================================
        // FORMAT OUTPUT VALUE
        // ==========================================

        private string FormatValue(object value)
        {
            return value switch
            {
                bool boolean =>
                    boolean ? "yes" : "no",

                int integer =>
                    integer.ToString(
                        CultureInfo.InvariantCulture
                    ),

                decimal fraction =>
                    fraction.ToString(
                        "0.0###########################",
                        CultureInfo.InvariantCulture
                    ),

                string text => text,

                _ => throw new InvalidOperationException(
                    "Unsupported output value."
                )
            };
        }

        // ==========================================
        // TYPE HELPERS
        // ==========================================

        private bool ReadLogic(string operand)
        {
            object value = Read(operand);

            if (value is bool boolean)
                return boolean;

            throw new RuntimeException(
                "RUN006",
                "Expected a logic value."
            );
        }

        private bool IsNumeric(object value)
        {
            return value is int or decimal;
        }

        private decimal ToDecimal(object value)
        {
            return value switch
            {
                int integer => integer,

                decimal fraction => fraction,

                _ => throw new RuntimeException(
                    "RUN006",
                    "Expected a numeric value."
                )
            };
        }

        private bool AreEqual(
            object left,
            object right)
        {
            if (IsNumeric(left) && IsNumeric(right))
            {
                return ToDecimal(left) ==
                       ToDecimal(right);
            }

            return object.Equals(left, right);
        }

        private void ValidateText(string text)
        {
            if (text.Length > MaxTextLength)
            {
                throw new RuntimeException(
                    "RUN008",
                    "Text length limit exceeded."
                );
            }
        }

        // ==========================================
        // RUNTIME ERROR REPORTING
        // ==========================================

        private void ReportError(
            string code,
            string message)
        {
            _errors.Add(
                new CompilerError(
                    code,
                    "Execution",
                    $"{message} " +
                    $"(Target instruction " +
                    $"{_instructionPointer + 1})",
                    0,
                    0
                )
            );
        }

        private sealed class RuntimeException : Exception
        {
            public string Code { get; }

            public RuntimeException(
                string code,
                string message)
                : base(message)
            {
                Code = code;
            }
        }
    }
}
