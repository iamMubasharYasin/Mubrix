
namespace Mubrix.Compiler
{
    public enum TargetOpCode
    {
        // Memory operations
        DECL,
        MOV,

        // Arithmetic operations
        ADD,
        SUB,
        MUL,
        DIV,
        MOD,

        // Comparison operations
        CMP_GT,
        CMP_LT,
        CMP_GE,
        CMP_LE,
        CMP_EQ,
        CMP_NE,

        // Logical operations
        AND,
        OR,
        NOT,

        // Type conversion
        I2F,

        // Control flow
        LABEL,
        JMP,
        JZ,

        // Output
        PRINT,

        // Program termination
        HALT
    }
}
