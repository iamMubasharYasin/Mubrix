
namespace Mubrix.Compiler
{
    public record TacInstruction(
        TacOpCode OpCode,
        string? Arg1 = null,
        string? Arg2 = null,
        string? Result = null
    )
    {
        public override string ToString()
        {
            return OpCode switch
            {
                TacOpCode.Declare =>
                    $"declare {Arg1} {Result}",

                TacOpCode.Assign =>
                    $"{Result} = {Arg1}",

                // Arithmetic operations

                TacOpCode.Add =>
                    $"{Result} = {Arg1} + {Arg2}",

                TacOpCode.Subtract =>
                    $"{Result} = {Arg1} - {Arg2}",

                TacOpCode.Multiply =>
                    $"{Result} = {Arg1} * {Arg2}",

                TacOpCode.Divide =>
                    $"{Result} = {Arg1} / {Arg2}",

                TacOpCode.Modulus =>
                    $"{Result} = {Arg1} % {Arg2}",

                // Relational operations

                TacOpCode.GreaterThan =>
                    $"{Result} = {Arg1} > {Arg2}",

                TacOpCode.LessThan =>
                    $"{Result} = {Arg1} < {Arg2}",

                TacOpCode.GreaterThanOrEqual =>
                    $"{Result} = {Arg1} >= {Arg2}",

                TacOpCode.LessThanOrEqual =>
                    $"{Result} = {Arg1} <= {Arg2}",

                TacOpCode.Equal =>
                    $"{Result} = {Arg1} == {Arg2}",

                TacOpCode.NotEqual =>
                    $"{Result} = {Arg1} != {Arg2}",

                // Logical operations

                TacOpCode.And =>
                    $"{Result} = {Arg1} and {Arg2}",

                TacOpCode.Or =>
                    $"{Result} = {Arg1} or {Arg2}",

                TacOpCode.Not =>
                    $"{Result} = not {Arg1}",

                // Type conversion

                TacOpCode.ConvertToFraction =>
                    $"{Result} = fraction({Arg1})",

                // Control flow

                TacOpCode.Label =>
                    $"{Result}:",

                TacOpCode.Goto =>
                    $"goto {Result}",

                TacOpCode.IfFalse =>
                    $"ifFalse {Arg1} goto {Result}",

                // Output

                TacOpCode.Print =>
                    $"print {Arg1}",

                _ => throw new System.InvalidOperationException(
                    $"Unsupported TAC operation: {OpCode}"
                )
            };
        }
    }
}
