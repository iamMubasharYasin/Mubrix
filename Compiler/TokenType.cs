
namespace Mubrix.Compiler
{
    public enum TokenType
    {
        // 1. Data Type Keywords
        Number,
        Fraction,
        Text,
        Logic,

        // 2. Boolean Keywords
        Yes,
        No,

        // 3. Control Flow Keywords
        Check,
        Otherwise,
        Repeat,

        // 4. Output Keyword
        Show,

        // 5. Logical Operators
        And,
        Or,
        Not,

        // 6. Arithmetic Operators
        Plus,
        Minus,
        Multiply,
        Divide,
        Modulus,

        // 7. Relational Operators
        GreaterThan,
        LessThan,
        GreaterThanOrEqual,
        LessThanOrEqual,
        EqualEqual,
        NotEqual,

        // 8. Assignment Operator
        Assign,

        // 9. Delimiters
        Semicolon,
        LeftParenthesis,
        RightParenthesis,
        LeftBrace,
        RightBrace,

        // 10. Identifiers
        Identifier,

        // 11. Literals
        IntegerLiteral,
        DecimalLiteral,
        TextLiteral,

        // 12. Special Tokens
        EndOfFile,
        Invalid
    }
}

