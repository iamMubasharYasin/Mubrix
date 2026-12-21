
namespace Mubrix.Compiler
{
    public enum TacOpCode
    {
        Declare,
        Assign,

        // Arithmetic operations
        Add,
        Subtract,
        Multiply,
        Divide,
        Modulus,

        // Relational operations
        GreaterThan,
        LessThan,
        GreaterThanOrEqual,
        LessThanOrEqual,
        Equal,
        NotEqual,

        // Logical operations
        And,
        Or,
        Not,

        // Type conversion
        ConvertToFraction,

        // Control flow
        Label,
        Goto,
        IfFalse,

        // Output
        Print
    }
}
