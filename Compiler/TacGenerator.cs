
using System;
using System.Collections.Generic;

namespace Mubrix.Compiler
{
    public class TacGenerator
    {
        private readonly List<TacInstruction> _instructions = new();

        private readonly Stack<Dictionary<string, VariableInfo>>
            _scopes = new();

        private int _tempCounter;
        private int _labelCounter;
        private int _variableCounter;

        private record VariableInfo(
            string Name,
            DataType Type
        );

        private record ExpressionResult(
            string Address,
            DataType Type
        );

        // ==========================================
        // MAIN TAC GENERATION
        // ==========================================

        public List<TacInstruction> Generate(ProgramNode program)
        {
            _instructions.Clear();
            _scopes.Clear();

            _tempCounter = 0;
            _labelCounter = 0;
            _variableCounter = 0;

            EnterScope();

            foreach (var statement in program.Statements)
            {
                GenerateStatement(statement);
            }

            ExitScope();

            return new List<TacInstruction>(_instructions);
        }

        // ==========================================
        // TEMPORARY VARIABLES AND LABELS
        // ==========================================

        private string NewTemp()
        {
            return $"$t{++_tempCounter}";
        }

        private string NewLabel()
        {
            return $"L{++_labelCounter}";
        }

        // ==========================================
        // EMIT TAC INSTRUCTION
        // ==========================================

        private void Emit(
            TacOpCode opCode,
            string? arg1 = null,
            string? arg2 = null,
            string? result = null)
        {
            _instructions.Add(
                new TacInstruction(
                    opCode,
                    arg1,
                    arg2,
                    result
                )
            );
        }

        // ==========================================
        // SCOPE MANAGEMENT
        // ==========================================

        private void EnterScope()
        {
            _scopes.Push(
                new Dictionary<string, VariableInfo>(
                    StringComparer.Ordinal
                )
            );
        }

        private void ExitScope()
        {
            _scopes.Pop();
        }

        private VariableInfo RegisterVariable(
            string name,
            DataType type)
        {
            string internalName = _scopes.Count == 1
                ? name
                : $"{name}${++_variableCounter}";

            var variable = new VariableInfo(
                internalName,
                type
            );

            _scopes.Peek().Add(name, variable);

            return variable;
        }

        private VariableInfo ResolveVariable(string name)
        {
            foreach (var scope in _scopes)
            {
                if (scope.TryGetValue(name, out var variable))
                {
                    return variable;
                }
            }

            throw new InvalidOperationException(
                $"Unresolved variable: {name}"
            );
        }

        // ==========================================
        // STATEMENT GENERATION
        // ==========================================

        private void GenerateStatement(
            StatementNode statement)
        {
            switch (statement)
            {
                case DeclarationNode declaration:
                    GenerateDeclaration(declaration);
                    break;

                case AssignmentNode assignment:
                    GenerateAssignment(assignment);
                    break;

                case OutputNode output:
                    GenerateOutput(output);
                    break;

                case ConditionalNode conditional:
                    GenerateConditional(conditional);
                    break;

                case LoopNode loop:
                    GenerateLoop(loop);
                    break;

                default:
                    throw new InvalidOperationException(
                        "Unsupported statement."
                    );
            }
        }

        // ==========================================
        // VARIABLE DECLARATION
        // ==========================================

        private void GenerateDeclaration(
            DeclarationNode declaration)
        {
            DataType type =
                GetDeclaredType(declaration.DataType.Type);

            // Evaluate initializer before registering variable
            var value = GenerateExpression(declaration.Value);

            var variable = RegisterVariable(
                declaration.Identifier.Lexeme,
                type
            );

            value = ConvertIfRequired(value, type);

            Emit(
                TacOpCode.Declare,
                arg1: declaration.DataType.Lexeme,
                result: variable.Name
            );

            Emit(
                TacOpCode.Assign,
                arg1: value.Address,
                result: variable.Name
            );
        }

        // ==========================================
        // VARIABLE ASSIGNMENT
        // ==========================================

        private void GenerateAssignment(
            AssignmentNode assignment)
        {
            var variable = ResolveVariable(
                assignment.Identifier.Lexeme
            );

            var value = GenerateExpression(
                assignment.Value
            );

            value = ConvertIfRequired(
                value,
                variable.Type
            );

            Emit(
                TacOpCode.Assign,
                arg1: value.Address,
                result: variable.Name
            );
        }

        // ==========================================
        // OUTPUT STATEMENT
        // ==========================================

        private void GenerateOutput(OutputNode output)
        {
            var value = GenerateExpression(output.Value);

            Emit(
                TacOpCode.Print,
                arg1: value.Address
            );
        }

        // ==========================================
        // CONDITIONAL STATEMENT
        // ==========================================

        private void GenerateConditional(
            ConditionalNode conditional)
        {
            var condition = GenerateExpression(
                conditional.Condition
            );

            string falseLabel = NewLabel();

            Emit(
                TacOpCode.IfFalse,
                arg1: condition.Address,
                result: falseLabel
            );

            GenerateBlock(conditional.ThenBlock);

            if (conditional.ElseBlock != null)
            {
                string endLabel = NewLabel();

                Emit(
                    TacOpCode.Goto,
                    result: endLabel
                );

                Emit(
                    TacOpCode.Label,
                    result: falseLabel
                );

                GenerateBlock(conditional.ElseBlock);

                Emit(
                    TacOpCode.Label,
                    result: endLabel
                );
            }
            else
            {
                Emit(
                    TacOpCode.Label,
                    result: falseLabel
                );
            }
        }

        // ==========================================
        // REPEAT LOOP
        // ==========================================

        private void GenerateLoop(LoopNode loop)
        {
            string startLabel = NewLabel();
            string endLabel = NewLabel();

            Emit(
                TacOpCode.Label,
                result: startLabel
            );

            var condition = GenerateExpression(
                loop.Condition
            );

            Emit(
                TacOpCode.IfFalse,
                arg1: condition.Address,
                result: endLabel
            );

            GenerateBlock(loop.Body);

            Emit(
                TacOpCode.Goto,
                result: startLabel
            );

            Emit(
                TacOpCode.Label,
                result: endLabel
            );
        }

        // ==========================================
        // BLOCK GENERATION
        // ==========================================

        private void GenerateBlock(BlockNode block)
        {
            EnterScope();

            try
            {
                foreach (var statement in block.Statements)
                {
                    GenerateStatement(statement);
                }
            }
            finally
            {
                ExitScope();
            }
        }

        // ==========================================
        // EXPRESSION GENERATION
        // ==========================================

        private ExpressionResult GenerateExpression(
            ExpressionNode expression)
        {
            return expression switch
            {
                LiteralNode literal =>
                    GenerateLiteral(literal),

                IdentifierNode identifier =>
                    GenerateIdentifier(identifier),

                BinaryExpressionNode binary =>
                    GenerateBinary(binary),

                UnaryExpressionNode unary =>
                    GenerateUnary(unary),

                _ => throw new InvalidOperationException(
                    "Unsupported expression."
                )
            };
        }

        // ==========================================
        // LITERAL GENERATION
        // ==========================================

        private ExpressionResult GenerateLiteral(
            LiteralNode literal)
        {
            Token token = literal.Literal;

            DataType type = token.Type switch
            {
                TokenType.IntegerLiteral => DataType.Number,

                TokenType.DecimalLiteral => DataType.Fraction,

                TokenType.TextLiteral => DataType.Text,

                TokenType.Yes or TokenType.No => DataType.Logic,

                _ => throw new InvalidOperationException(
                    "Unsupported literal."
                )
            };

            return new ExpressionResult(
                token.Lexeme,
                type
            );
        }

        // ==========================================
        // IDENTIFIER GENERATION
        // ==========================================

        private ExpressionResult GenerateIdentifier(
            IdentifierNode identifier)
        {
            var variable = ResolveVariable(
                identifier.Identifier.Lexeme
            );

            return new ExpressionResult(
                variable.Name,
                variable.Type
            );
        }

        // ==========================================
        // BINARY EXPRESSION
        // ==========================================

        private ExpressionResult GenerateBinary(
            BinaryExpressionNode binary)
        {
            var left = GenerateExpression(binary.Left);
            var right = GenerateExpression(binary.Right);

            TacOpCode opCode = GetBinaryOpCode(
                binary.Operator.Type
            );

            DataType resultType = GetBinaryResultType(
                binary.Operator.Type,
                left.Type,
                right.Type
            );

            // Promote mixed numeric operands
            if (IsNumeric(left.Type) &&
                IsNumeric(right.Type) &&
                (left.Type == DataType.Fraction ||
                 right.Type == DataType.Fraction))
            {
                left = ConvertIfRequired(
                    left,
                    DataType.Fraction
                );

                right = ConvertIfRequired(
                    right,
                    DataType.Fraction
                );
            }

            string temp = NewTemp();

            Emit(
                opCode,
                arg1: left.Address,
                arg2: right.Address,
                result: temp
            );

            return new ExpressionResult(
                temp,
                resultType
            );
        }

        // ==========================================
        // UNARY EXPRESSION
        // ==========================================

        private ExpressionResult GenerateUnary(
            UnaryExpressionNode unary)
        {
            var operand = GenerateExpression(
                unary.Operand
            );

            if (unary.Operator.Type != TokenType.Not)
            {
                throw new InvalidOperationException(
                    "Unsupported unary operator."
                );
            }

            string temp = NewTemp();

            Emit(
                TacOpCode.Not,
                arg1: operand.Address,
                result: temp
            );

            return new ExpressionResult(
                temp,
                DataType.Logic
            );
        }

        // ==========================================
        // TYPE CONVERSION
        // ==========================================

        private ExpressionResult ConvertIfRequired(
            ExpressionResult value,
            DataType targetType)
        {
            if (value.Type == DataType.Number &&
                targetType == DataType.Fraction)
            {
                string temp = NewTemp();

                Emit(
                    TacOpCode.ConvertToFraction,
                    arg1: value.Address,
                    result: temp
                );

                return new ExpressionResult(
                    temp,
                    DataType.Fraction
                );
            }

            return value;
        }

        // ==========================================
        // OPERATOR MAPPING
        // ==========================================

        private TacOpCode GetBinaryOpCode(TokenType type)
        {
            return type switch
            {
                TokenType.Plus => TacOpCode.Add,

                TokenType.Minus => TacOpCode.Subtract,

                TokenType.Multiply => TacOpCode.Multiply,

                TokenType.Divide => TacOpCode.Divide,

                TokenType.Modulus => TacOpCode.Modulus,

                TokenType.GreaterThan =>
                    TacOpCode.GreaterThan,

                TokenType.LessThan =>
                    TacOpCode.LessThan,

                TokenType.GreaterThanOrEqual =>
                    TacOpCode.GreaterThanOrEqual,

                TokenType.LessThanOrEqual =>
                    TacOpCode.LessThanOrEqual,

                TokenType.EqualEqual => TacOpCode.Equal,

                TokenType.NotEqual => TacOpCode.NotEqual,

                TokenType.And => TacOpCode.And,

                TokenType.Or => TacOpCode.Or,

                _ => throw new InvalidOperationException(
                    $"Unsupported operator: {type}"
                )
            };
        }

        // ==========================================
        // RESULT TYPE
        // ==========================================

        private DataType GetBinaryResultType(
            TokenType op,
            DataType left,
            DataType right)
        {
            if (op is
                TokenType.GreaterThan or
                TokenType.LessThan or
                TokenType.GreaterThanOrEqual or
                TokenType.LessThanOrEqual or
                TokenType.EqualEqual or
                TokenType.NotEqual or
                TokenType.And or
                TokenType.Or)
            {
                return DataType.Logic;
            }

            if (op == TokenType.Plus &&
                left == DataType.Text &&
                right == DataType.Text)
            {
                return DataType.Text;
            }

            if (left == DataType.Fraction ||
                right == DataType.Fraction)
            {
                return DataType.Fraction;
            }

            return DataType.Number;
        }

        // ==========================================
        // DATA TYPE HELPERS
        // ==========================================

        private DataType GetDeclaredType(TokenType type)
        {
            return type switch
            {
                TokenType.Number => DataType.Number,

                TokenType.Fraction => DataType.Fraction,

                TokenType.Text => DataType.Text,

                TokenType.Logic => DataType.Logic,

                _ => throw new InvalidOperationException(
                    "Unsupported data type."
                )
            };
        }

        private bool IsNumeric(DataType type)
        {
            return type == DataType.Number ||
                   type == DataType.Fraction;
        }
    }
}
