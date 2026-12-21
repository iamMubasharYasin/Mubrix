
using System;
using System.Collections.Generic;
using System.Linq;

namespace Mubrix.Compiler
{
    public class TargetCodeGenerator
    {
        private readonly List<TargetInstruction>
            _instructions = new();

        public int TotalInstructions =>
            _instructions.Count;

        // ==========================================
        // MAIN TARGET CODE GENERATION
        // ==========================================

        public List<TargetInstruction> Generate(
            List<TacInstruction> tacInstructions)
        {
            _instructions.Clear();

            foreach (var instruction in tacInstructions)
            {
                GenerateInstruction(instruction);
            }

            // Program termination
            Emit(TargetOpCode.HALT);

            return new List<TargetInstruction>(
                _instructions
            );
        }

        // ==========================================
        // EMIT TARGET INSTRUCTION
        // ==========================================

        private void Emit(
            TargetOpCode opCode,
            string? operand1 = null,
            string? operand2 = null,
            string? operand3 = null)
        {
            _instructions.Add(
                new TargetInstruction(
                    opCode,
                    operand1,
                    operand2,
                    operand3
                )
            );
        }

        // ==========================================
        // TAC TO TARGET CODE CONVERSION
        // ==========================================

        private void GenerateInstruction(
            TacInstruction instruction)
        {
            switch (instruction.OpCode)
            {
                // ==============================
                // MEMORY OPERATIONS
                // ==============================

                case TacOpCode.Declare:

                    Emit(
                        TargetOpCode.DECL,
                        instruction.Arg1!.ToUpperInvariant(),
                        instruction.Result
                    );

                    break;

                case TacOpCode.Assign:

                    Emit(
                        TargetOpCode.MOV,
                        instruction.Result,
                        instruction.Arg1
                    );

                    break;

                // ==============================
                // ARITHMETIC OPERATIONS
                // ==============================

                case TacOpCode.Add:

                    GenerateBinary(
                        TargetOpCode.ADD,
                        instruction
                    );

                    break;

                case TacOpCode.Subtract:

                    GenerateBinary(
                        TargetOpCode.SUB,
                        instruction
                    );

                    break;

                case TacOpCode.Multiply:

                    GenerateBinary(
                        TargetOpCode.MUL,
                        instruction
                    );

                    break;

                case TacOpCode.Divide:

                    GenerateBinary(
                        TargetOpCode.DIV,
                        instruction
                    );

                    break;

                case TacOpCode.Modulus:

                    GenerateBinary(
                        TargetOpCode.MOD,
                        instruction
                    );

                    break;

                // ==============================
                // RELATIONAL OPERATIONS
                // ==============================

                case TacOpCode.GreaterThan:

                    GenerateBinary(
                        TargetOpCode.CMP_GT,
                        instruction
                    );

                    break;

                case TacOpCode.LessThan:

                    GenerateBinary(
                        TargetOpCode.CMP_LT,
                        instruction
                    );

                    break;

                case TacOpCode.GreaterThanOrEqual:

                    GenerateBinary(
                        TargetOpCode.CMP_GE,
                        instruction
                    );

                    break;

                case TacOpCode.LessThanOrEqual:

                    GenerateBinary(
                        TargetOpCode.CMP_LE,
                        instruction
                    );

                    break;

                case TacOpCode.Equal:

                    GenerateBinary(
                        TargetOpCode.CMP_EQ,
                        instruction
                    );

                    break;

                case TacOpCode.NotEqual:

                    GenerateBinary(
                        TargetOpCode.CMP_NE,
                        instruction
                    );

                    break;

                // ==============================
                // LOGICAL OPERATIONS
                // ==============================

                case TacOpCode.And:

                    GenerateBinary(
                        TargetOpCode.AND,
                        instruction
                    );

                    break;

                case TacOpCode.Or:

                    GenerateBinary(
                        TargetOpCode.OR,
                        instruction
                    );

                    break;

                case TacOpCode.Not:

                    Emit(
                        TargetOpCode.NOT,
                        instruction.Result,
                        instruction.Arg1
                    );

                    break;

                // ==============================
                // TYPE CONVERSION
                // ==============================

                case TacOpCode.ConvertToFraction:

                    Emit(
                        TargetOpCode.I2F,
                        instruction.Result,
                        instruction.Arg1
                    );

                    break;

                // ==============================
                // CONTROL FLOW
                // ==============================

                case TacOpCode.Label:

                    Emit(
                        TargetOpCode.LABEL,
                        instruction.Result
                    );

                    break;

                case TacOpCode.Goto:

                    Emit(
                        TargetOpCode.JMP,
                        instruction.Result
                    );

                    break;

                case TacOpCode.IfFalse:

                    Emit(
                        TargetOpCode.JZ,
                        instruction.Arg1,
                        instruction.Result
                    );

                    break;

                // ==============================
                // OUTPUT
                // ==============================

                case TacOpCode.Print:

                    Emit(
                        TargetOpCode.PRINT,
                        instruction.Arg1
                    );

                    break;

                default:

                    throw new InvalidOperationException(
                        $"Unsupported TAC operation: " +
                        $"{instruction.OpCode}"
                    );
            }
        }

        // ==========================================
        // BINARY INSTRUCTION GENERATION
        // ==========================================

        private void GenerateBinary(
            TargetOpCode opCode,
            TacInstruction instruction)
        {
            Emit(
                opCode,
                instruction.Result,
                instruction.Arg1,
                instruction.Arg2
            );
        }

        // ==========================================
        // TARGET CODE TEXT REPRESENTATION
        // ==========================================

        public string GetTargetCode()
        {
            return string.Join(
                Environment.NewLine,
                _instructions.Select(
                    instruction => instruction.ToString()
                )
            );
        }
    }
}
