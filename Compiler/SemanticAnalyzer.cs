
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Mubrix.Compiler
{
    public class SemanticAnalyzer
    {
        private readonly SymbolTable _symbolTable = new();

        private readonly List<CompilerError> _errors = new();

        public IReadOnlyList<CompilerError> Errors =>
            _errors.AsReadOnly();

        public IReadOnlyList<Symbol> Symbols =>
            _symbolTable.AllSymbols;

        // ==========================================
        // MAIN SEMANTIC ANALYSIS
        // ==========================================

        public bool Analyze(ProgramNode program)
        {
            _errors.Clear();
            _symbolTable.Reset();

            foreach (var statement in program.Statements)
            {
                AnalyzeStatement(statement);
            }

            return _errors.Count == 0;
        }

        // ==========================================
        // STATEMENT ANALYSIS
        // ==========================================

        private void AnalyzeStatement(StatementNode statement)
        {
            switch (statement)
            {
                case DeclarationNode declaration:
                    AnalyzeDeclaration(declaration);
                    break;

                case AssignmentNode assignment:
                    AnalyzeAssignment(assignment);
                    break;

                case OutputNode output:
                    AnalyzeExpression(output.Value);
                    break;

                case ConditionalNode conditional:
                    AnalyzeConditional(conditional);
                    break;

                case LoopNode loop:
                    AnalyzeLoop(loop);
                    break;

                default:
                    throw new InvalidOperationException(
                        "Unsupported statement node."
                    );
            }
        }

        // ==========================================
        // VARIABLE DECLARATION
        // ==========================================

        private void AnalyzeDeclaration(
            DeclarationNode declaration)
        {
            string name = declaration.Identifier.Lexeme;

            DataType declaredType =
                GetDeclaredType(declaration.DataType.Type);

            DataType valueType =
                AnalyzeExpression(declaration.Value);

            if (_symbolTable.ExistsInCurrentScope(name))
            {
                ReportError(
                    "SEM001",
                    $"Variable '{name}' is already declared in this scope.",
                    declaration.Identifier
                );

                return;
            }

            if (!IsCompatible(declaredType, valueType))
            {
                ReportError(
                    "SEM003",
                    $"Cannot assign {valueType} to {declaredType} variable '{name}'.",
                    declaration.Identifier
                );
            }

            _symbolTable.Declare(
                name,
                declaredType,
                declaration.Identifier.Line,
                declaration.Identifier.Column
            );
        }

        // ==========================================
        // VARIABLE ASSIGNMENT
        // ==========================================

        private void AnalyzeAssignment(
            AssignmentNode assignment)
        {
            string name = assignment.Identifier.Lexeme;

            Symbol? symbol = _symbolTable.Lookup(name);

            DataType valueType =
                AnalyzeExpression(assignment.Value);

            if (symbol == null)
            {
                ReportError(
                    "SEM002",
                    $"Variable '{name}' is not declared.",
                    assignment.Identifier
                );

                return;
            }

            if (!IsCompatible(symbol.Type, valueType))
            {
                ReportError(
                    "SEM003",
                    $"Cannot assign {valueType} to {symbol.Type} variable '{name}'.",
                    assignment.Identifier
                );
            }
        }

        // ==========================================
        // CONDITIONAL STATEMENT
        // ==========================================

        private void AnalyzeConditional(
            ConditionalNode conditional)
        {
            DataType conditionType =
                AnalyzeExpression(conditional.Condition);

            if (conditionType != DataType.Logic &&
                conditionType != DataType.Unknown)
            {
                ReportError(
                    "SEM004",
                    "Check condition must have Logic type.",
                    conditional.Keyword
                );
            }

            AnalyzeBlock(conditional.ThenBlock);

            if (conditional.ElseBlock != null)
            {
                AnalyzeBlock(conditional.ElseBlock);
            }
        }

        // ==========================================
        // REPEAT LOOP
        // ==========================================

        private void AnalyzeLoop(LoopNode loop)
        {
            DataType conditionType =
                AnalyzeExpression(loop.Condition);

            if (conditionType != DataType.Logic &&
                conditionType != DataType.Unknown)
            {
                ReportError(
                    "SEM004",
                    "Repeat condition must have Logic type.",
                    loop.Keyword
                );
            }

            AnalyzeBlock(loop.Body);
        }

        // ==========================================
        // BLOCK AND SCOPE MANAGEMENT
        // ==========================================

        private void AnalyzeBlock(BlockNode block)
        {
            _symbolTable.EnterScope();

            try
            {
                foreach (var statement in block.Statements)
                {
                    AnalyzeStatement(statement);
                }
            }
            finally
            {
                _symbolTable.ExitScope();
            }
        }

        // ==========================================
        // EXPRESSION ANALYSIS
        // ==========================================

        private DataType AnalyzeExpression(
            ExpressionNode expression)
        {
            return expression switch
            {
                LiteralNode literal
                    => AnalyzeLiteral(literal),

                IdentifierNode identifier
                    => AnalyzeIdentifier(identifier),

                BinaryExpressionNode binary
                    => AnalyzeBinary(binary),

                UnaryExpressionNode unary
                    => AnalyzeUnary(unary),

                _ => throw new InvalidOperationException(
                    "Unsupported expression node."
                )
            };
        }

        // ==========================================
        // LITERAL TYPE CHECKING
        // ==========================================

        private DataType AnalyzeLiteral(LiteralNode literal)
        {
            Token token = literal.Literal;

            switch (token.Type)
            {
                case TokenType.IntegerLiteral:

                    if (!int.TryParse(
                        token.Lexeme,
                        NumberStyles.None,
                        CultureInfo.InvariantCulture,
                        out _))
                    {
                        ReportError(
                            "SEM008",
                            "Integer literal is outside the supported range.",
                            token
                        );

                        return DataType.Unknown;
                    }

                    return DataType.Number;

                case TokenType.DecimalLiteral:

                    if (!decimal.TryParse(
                        token.Lexeme,
                        NumberStyles.AllowDecimalPoint,
                        CultureInfo.InvariantCulture,
                        out _))
                    {
                        ReportError(
                            "SEM008",
                            "Decimal literal is outside the supported range.",
                            token
                        );

                        return DataType.Unknown;
                    }

                    return DataType.Fraction;

                case TokenType.TextLiteral:
                    return DataType.Text;

                case TokenType.Yes:
                case TokenType.No:
                    return DataType.Logic;

                default:
                    return DataType.Unknown;
            }
        }

        // ==========================================
        // IDENTIFIER VALIDATION
        // ==========================================

        private DataType AnalyzeIdentifier(
            IdentifierNode identifier)
        {
            string name = identifier.Identifier.Lexeme;

            Symbol? symbol = _symbolTable.Lookup(name);

            if (symbol == null)
            {
                ReportError(
                    "SEM002",
                    $"Variable '{name}' is not declared.",
                    identifier.Identifier
                );

                return DataType.Unknown;
            }

            return symbol.Type;
        }

        // ==========================================
        // BINARY EXPRESSION
        // ==========================================

        private DataType AnalyzeBinary(
            BinaryExpressionNode binary)
        {
            DataType leftType =
                AnalyzeExpression(binary.Left);

            DataType rightType =
                AnalyzeExpression(binary.Right);

            Token op = binary.Operator;

            // Prevent cascading errors
            if (leftType == DataType.Unknown ||
                rightType == DataType.Unknown)
            {
                return DataType.Unknown;
            }

            switch (op.Type)
            {
                // Arithmetic operators
                case TokenType.Plus:
                case TokenType.Minus:
                case TokenType.Multiply:
                case TokenType.Divide:
                case TokenType.Modulus:

                    return AnalyzeArithmetic(
                        leftType,
                        rightType,
                        op
                    );

                // Relational operators
                case TokenType.GreaterThan:
                case TokenType.LessThan:
                case TokenType.GreaterThanOrEqual:
                case TokenType.LessThanOrEqual:

                    if (IsNumeric(leftType) &&
                        IsNumeric(rightType))
                    {
                        return DataType.Logic;
                    }

                    ReportError(
                        "SEM006",
                        $"Operator '{op.Lexeme}' requires numeric operands.",
                        op
                    );

                    return DataType.Unknown;

                // Equality operators
                case TokenType.EqualEqual:
                case TokenType.NotEqual:

                    if (leftType == rightType ||
                        (IsNumeric(leftType) &&
                         IsNumeric(rightType)))
                    {
                        return DataType.Logic;
                    }

                    ReportError(
                        "SEM006",
                        $"Cannot compare {leftType} with {rightType}.",
                        op
                    );

                    return DataType.Unknown;

                // Logical operators
                case TokenType.And:
                case TokenType.Or:

                    if (leftType == DataType.Logic &&
                        rightType == DataType.Logic)
                    {
                        return DataType.Logic;
                    }

                    ReportError(
                        "SEM007",
                        $"Operator '{op.Lexeme}' requires Logic operands.",
                        op
                    );

                    return DataType.Unknown;

                default:
                    return DataType.Unknown;
            }
        }

        // ==========================================
        // ARITHMETIC TYPE CHECKING
        // ==========================================

        private DataType AnalyzeArithmetic(
            DataType left,
            DataType right,
            Token op)
        {
            // Text concatenation
            if (op.Type == TokenType.Plus &&
                left == DataType.Text &&
                right == DataType.Text)
            {
                return DataType.Text;
            }

            if (!IsNumeric(left) || !IsNumeric(right))
            {
                ReportError(
                    "SEM005",
                    $"Invalid operands for '{op.Lexeme}': {left} and {right}.",
                    op
                );

                return DataType.Unknown;
            }

            // Numeric type promotion
            if (left == DataType.Fraction ||
                right == DataType.Fraction)
            {
                return DataType.Fraction;
            }

            return DataType.Number;
        }

        // ==========================================
        // UNARY EXPRESSION
        // ==========================================

        private DataType AnalyzeUnary(
            UnaryExpressionNode unary)
        {
            DataType operandType =
                AnalyzeExpression(unary.Operand);

            if (operandType == DataType.Unknown)
                return DataType.Unknown;

            if (unary.Operator.Type == TokenType.Not)
            {
                if (operandType == DataType.Logic)
                {
                    return DataType.Logic;
                }

                ReportError(
                    "SEM007",
                    "Operator 'not' requires a Logic operand.",
                    unary.Operator
                );
            }

            return DataType.Unknown;
        }

        // ==========================================
        // HELPER FUNCTIONS
        // ==========================================

        private DataType GetDeclaredType(TokenType type)
        {
            return type switch
            {
                TokenType.Number => DataType.Number,
                TokenType.Fraction => DataType.Fraction,
                TokenType.Text => DataType.Text,
                TokenType.Logic => DataType.Logic,
                _ => DataType.Unknown
            };
        }

        private bool IsNumeric(DataType type)
        {
            return type == DataType.Number ||
                   type == DataType.Fraction;
        }

        private bool IsCompatible(
            DataType target,
            DataType source)
        {
            // Prevent cascading errors
            if (target == DataType.Unknown ||
                source == DataType.Unknown)
            {
                return true;
            }

            // Same data type
            if (target == source)
                return true;

            // Implicit integer-to-decimal conversion
            if (target == DataType.Fraction &&
                source == DataType.Number)
            {
                return true;
            }

            return false;
        }

        // ==========================================
        // SEMANTIC ERROR REPORTING
        // ==========================================

        private void ReportError(
            string code,
            string message,
            Token token)
        {
            _errors.Add(new CompilerError(
                code,
                "Semantic Analysis",
                message,
                token.Line,
                token.Column
            ));
        }
    }
}
