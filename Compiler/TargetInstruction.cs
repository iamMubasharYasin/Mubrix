
using System;

namespace Mubrix.Compiler
{
    public record TargetInstruction(
        TargetOpCode OpCode,
        string? Operand1 = null,
        string? Operand2 = null,
        string? Operand3 = null
    )
    {
        public override string ToString()
        {
            return OpCode switch
            {
                TargetOpCode.DECL =>
                    $"DECL {Operand1}, {Operand2}",

                TargetOpCode.MOV =>
                    $"MOV {Operand1}, {Operand2}",

                TargetOpCode.ADD or
                TargetOpCode.SUB or
                TargetOpCode.MUL or
                TargetOpCode.DIV or
                TargetOpCode.MOD or
                TargetOpCode.CMP_GT or
                TargetOpCode.CMP_LT or
                TargetOpCode.CMP_GE or
                TargetOpCode.CMP_LE or
                TargetOpCode.CMP_EQ or
                TargetOpCode.CMP_NE or
                TargetOpCode.AND or
                TargetOpCode.OR =>
                    $"{OpCode} {Operand1}, {Operand2}, {Operand3}",

                TargetOpCode.NOT =>
                    $"NOT {Operand1}, {Operand2}",

                TargetOpCode.I2F =>
                    $"I2F {Operand1}, {Operand2}",

                TargetOpCode.LABEL =>
                    $"{Operand1}:",

                TargetOpCode.JMP =>
                    $"JMP {Operand1}",

                TargetOpCode.JZ =>
                    $"JZ {Operand1}, {Operand2}",

                TargetOpCode.PRINT =>
                    $"PRINT {Operand1}",

                TargetOpCode.HALT =>
                    "HALT",

                _ => throw new InvalidOperationException(
                    $"Unsupported target instruction: {OpCode}"
                )
            };
        }
    }
}
