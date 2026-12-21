
using System.Collections.Generic;

namespace Mubrix.Compiler
{
    // ==========================================
    // BASE AST NODE
    // ==========================================

    public abstract record AstNode;

    // ==========================================
    // BASE STATEMENT AND EXPRESSION
    // ==========================================

    public abstract record StatementNode : AstNode;

    public abstract record ExpressionNode : AstNode;

    // ==========================================
    // PROGRAM NODE
    // ==========================================

    public record ProgramNode(
        List<StatementNode> Statements
    ) : AstNode;

    // ==========================================
    // VARIABLE DECLARATION
    // number x = 10;
    // ==========================================

    public record DeclarationNode(
        Token DataType,
        Token Identifier,
        ExpressionNode Value
    ) : StatementNode;

    // ==========================================
    // VARIABLE ASSIGNMENT
    // x = 20;
    // ==========================================

    public record AssignmentNode(
        Token Identifier,
        ExpressionNode Value
    ) : StatementNode;

    // ==========================================
    // OUTPUT STATEMENT
    // show(x);
    // ==========================================

    public record OutputNode(
        Token Keyword,
        ExpressionNode Value
    ) : StatementNode;

    // ==========================================
    // BLOCK OF STATEMENTS
    // ==========================================

    public record BlockNode(
        List<StatementNode> Statements
    ) : AstNode;

    // ==========================================
    // CONDITIONAL STATEMENT
    // check (...) { ... } otherwise { ... }
    // ==========================================

    public record ConditionalNode(
        Token Keyword,
        ExpressionNode Condition,
        BlockNode ThenBlock,
        BlockNode? ElseBlock
    ) : StatementNode;

    // ==========================================
    // REPEAT LOOP
    // repeat (...) { ... }
    // ==========================================

    public record LoopNode(
        Token Keyword,
        ExpressionNode Condition,
        BlockNode Body
    ) : StatementNode;

    // ==========================================
    // BINARY EXPRESSION
    // x + y, x >= y, x and y
    // ==========================================

    public record BinaryExpressionNode(
        ExpressionNode Left,
        Token Operator,
        ExpressionNode Right
    ) : ExpressionNode;

    // ==========================================
    // UNARY EXPRESSION
    // not yes
    // ==========================================

    public record UnaryExpressionNode(
        Token Operator,
        ExpressionNode Operand
    ) : ExpressionNode;

    // ==========================================
    // LITERAL EXPRESSION
    // 10, 99.50, "Hello", yes, no
    // ==========================================

    public record LiteralNode(
        Token Literal
    ) : ExpressionNode;

    // ==========================================
    // IDENTIFIER EXPRESSION
    // x, age, marks
    // ==========================================

    public record IdentifierNode(
        Token Identifier
    ) : ExpressionNode;
}


