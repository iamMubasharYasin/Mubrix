
using System.Text;

namespace Mubrix.Compiler
{
    public class AstPrinter
    {
        private readonly StringBuilder _builder = new();

        public string Print(AstNode node)
        {
            _builder.Clear();
            Visit(node, 0);
            return _builder.ToString();
        }

        private void Write(string text, int depth)
        {
            _builder.AppendLine(
                new string(' ', depth * 4) + text
            );
        }

        private void Visit(AstNode node, int depth)
        {
            switch (node)
            {
                case ProgramNode program:
                    Write("Program", depth);

                    foreach (var statement in program.Statements)
                        Visit(statement, depth + 1);

                    break;

                case DeclarationNode declaration:
                    Write("Declaration", depth);

                    Write(
                        $"Type: {declaration.DataType.Lexeme}",
                        depth + 1
                    );

                    Write(
                        $"Identifier: {declaration.Identifier.Lexeme}",
                        depth + 1
                    );

                    Visit(declaration.Value, depth + 1);
                    break;

                case AssignmentNode assignment:
                    Write("Assignment", depth);

                    Write(
                        $"Identifier: {assignment.Identifier.Lexeme}",
                        depth + 1
                    );

                    Visit(assignment.Value, depth + 1);
                    break;

                case OutputNode output:
                    Write("Show", depth);
                    Visit(output.Value, depth + 1);
                    break;

                case BlockNode block:
                    Write("Block", depth);

                    foreach (var statement in block.Statements)
                        Visit(statement, depth + 1);

                    break;

                case ConditionalNode conditional:
                    Write("Check", depth);

                    Write("Condition", depth + 1);
                    Visit(conditional.Condition, depth + 2);

                    Write("Then", depth + 1);
                    Visit(conditional.ThenBlock, depth + 2);

                    if (conditional.ElseBlock != null)
                    {
                        Write("Otherwise", depth + 1);
                        Visit(conditional.ElseBlock, depth + 2);
                    }

                    break;

                case LoopNode loop:
                    Write("Repeat", depth);

                    Write("Condition", depth + 1);
                    Visit(loop.Condition, depth + 2);

                    Write("Body", depth + 1);
                    Visit(loop.Body, depth + 2);
                    break;

                case BinaryExpressionNode binary:
                    Write(
                        $"Binary Operator: {binary.Operator.Lexeme}",
                        depth
                    );

                    Visit(binary.Left, depth + 1);
                    Visit(binary.Right, depth + 1);
                    break;

                case UnaryExpressionNode unary:
                    Write(
                        $"Unary Operator: {unary.Operator.Lexeme}",
                        depth
                    );

                    Visit(unary.Operand, depth + 1);
                    break;

                case LiteralNode literal:
                    Write(
                        $"Literal: {literal.Literal.Lexeme}",
                        depth
                    );

                    break;

                case IdentifierNode identifier:
                    Write(
                        $"Identifier: {identifier.Identifier.Lexeme}",
                        depth
                    );

                    break;

                default:
                    Write("Unknown AST Node", depth);
                    break;
            }
        }
    }
}
