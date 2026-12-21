
using System;
using System.Collections.Generic;

namespace Mubrix.Compiler
{
    public class Parser
    {
        private readonly List<Token> _tokens;
        private readonly List<CompilerError> _errors = new();

        private int _position = 0;

        public IReadOnlyList<CompilerError> Errors =>
            _errors.AsReadOnly();

        public Parser(List<Token> tokens)
        {
            _tokens = new List<Token>(tokens);

            // Ensure EOF token exists
            if (_tokens.Count == 0 ||
                _tokens[^1].Type != TokenType.EndOfFile)
            {
                _tokens.Add(new Token(
                    TokenType.EndOfFile,
                    string.Empty,
                    1,
                    1
                ));
            }
        }

        // ==========================================
        // TOKEN NAVIGATION
        // ==========================================

        private Token Current =>
            _tokens[Math.Min(_position, _tokens.Count - 1)];

        private bool IsAtEnd =>
            Current.Type == TokenType.EndOfFile;

        private Token Advance()
        {
            Token token = Current;

            if (!IsAtEnd)
                _position++;

            return token;
        }

        private bool Check(TokenType type)
        {
            return Current.Type == type;
        }

        private bool Match(params TokenType[] types)
        {
            foreach (TokenType type in types)
            {
                if (Check(type))
                {
                    Advance();
                    return true;
                }
            }

            return false;
        }

        private Token Consume(TokenType type, string message)
        {
            if (Check(type))
                return Advance();

            throw CreateError("SYN001", message, Current);
        }

        // ==========================================
        // SYNTAX ERROR HANDLING
        // ==========================================

        private class ParserException : Exception
        {
        }

        private ParserException CreateError(
            string code,
            string message,
            Token token)
        {
            _errors.Add(new CompilerError(
                code,
                "Syntax Analysis",
                message,
                token.Line,
                token.Column
            ));

            return new ParserException();
        }

        // ==========================================
        // PROGRAM
        // Program -> StatementList EOF
        // ==========================================

        public ProgramNode? Parse()
        {
            _position = 0;
            _errors.Clear();

            try
            {
                var statements = new List<StatementNode>();

                while (!IsAtEnd)
                {
                    statements.Add(ParseStatement());
                }

                Consume(
                    TokenType.EndOfFile,
                    "Expected end of program."
                );

                return new ProgramNode(statements);
            }
            catch (ParserException)
            {
                return null;
            }
        }

        // ==========================================
        // STATEMENT
        // ==========================================

        private StatementNode ParseStatement()
        {
            return Current.Type switch
            {
                TokenType.Number or
                TokenType.Fraction or
                TokenType.Text or
                TokenType.Logic
                    => ParseDeclaration(),

                TokenType.Identifier
                    => ParseAssignment(),

                TokenType.Show
                    => ParseOutput(),

                TokenType.Check
                    => ParseConditional(),

                TokenType.Repeat
                    => ParseLoop(),

                _ => throw CreateError(
                    "SYN002",
                    $"Unexpected token '{Current.Lexeme}'. " +
                    "Expected a valid statement.",
                    Current
                )
            };
        }

        // ==========================================
        // DECLARATION
        // Declaration -> Type id = Expression ;
        // ==========================================

        private DeclarationNode ParseDeclaration()
        {
            Token dataType = Advance();

            Token identifier = Consume(
                TokenType.Identifier,
                "Expected variable name after data type."
            );

            Consume(
                TokenType.Assign,
                "Expected '=' after variable name."
            );

            ExpressionNode value = ParseExpression();

            Consume(
                TokenType.Semicolon,
                "Expected ';' after variable declaration."
            );

            return new DeclarationNode(
                dataType,
                identifier,
                value
            );
        }

        // ==========================================
        // ASSIGNMENT
        // Assignment -> id = Expression ;
        // ==========================================

        private AssignmentNode ParseAssignment()
        {
            Token identifier = Consume(
                TokenType.Identifier,
                "Expected variable name."
            );

            Consume(
                TokenType.Assign,
                "Expected '=' after variable name."
            );

            ExpressionNode value = ParseExpression();

            Consume(
                TokenType.Semicolon,
                "Expected ';' after assignment."
            );

            return new AssignmentNode(identifier, value);
        }

        // ==========================================
        // OUTPUT
        // Output -> show ( Expression ) ;
        // ==========================================

        private OutputNode ParseOutput()
        {
            Token keyword = Advance();

            Consume(
                TokenType.LeftParenthesis,
                "Expected '(' after 'show'."
            );

            ExpressionNode value = ParseExpression();

            Consume(
                TokenType.RightParenthesis,
                "Expected ')' after output expression."
            );

            Consume(
                TokenType.Semicolon,
                "Expected ';' after show statement."
            );

            return new OutputNode(keyword, value);
        }

        // ==========================================
        // CONDITIONAL
        // Conditional -> check ( Expression )
        //                Block ElsePart
        // ==========================================

        private ConditionalNode ParseConditional()
        {
            Token keyword = Advance();

            Consume(
                TokenType.LeftParenthesis,
                "Expected '(' after 'check'."
            );

            ExpressionNode condition = ParseExpression();

            Consume(
                TokenType.RightParenthesis,
                "Expected ')' after condition."
            );

            BlockNode thenBlock = ParseBlock();

            BlockNode? elseBlock = null;

            if (Match(TokenType.Otherwise))
            {
                elseBlock = ParseBlock();
            }

            return new ConditionalNode(
                keyword,
                condition,
                thenBlock,
                elseBlock
            );
        }

        // ==========================================
        // LOOP
        // Loop -> repeat ( Expression ) Block
        // ==========================================

        private LoopNode ParseLoop()
        {
            Token keyword = Advance();

            Consume(
                TokenType.LeftParenthesis,
                "Expected '(' after 'repeat'."
            );

            ExpressionNode condition = ParseExpression();

            Consume(
                TokenType.RightParenthesis,
                "Expected ')' after loop condition."
            );

            BlockNode body = ParseBlock();

            return new LoopNode(
                keyword,
                condition,
                body
            );
        }

        // ==========================================
        // BLOCK
        // Block -> { StatementList }
        // ==========================================

        private BlockNode ParseBlock()
        {
            Consume(
                TokenType.LeftBrace,
                "Expected '{' to start block."
            );

            var statements = new List<StatementNode>();

            while (!Check(TokenType.RightBrace) && !IsAtEnd)
            {
                statements.Add(ParseStatement());
            }

            Consume(
                TokenType.RightBrace,
                "Expected '}' to close block."
            );

            return new BlockNode(statements);
        }

        // ==========================================
        // EXPRESSION
        // Expression -> AndExpr OrTail
        // ==========================================

        private ExpressionNode ParseExpression()
        {
            return ParseOr();
        }

        // ==========================================
        // LOGICAL OR
        // ==========================================

        private ExpressionNode ParseOr()
        {
            ExpressionNode left = ParseAnd();

            while (Check(TokenType.Or))
            {
                Token op = Advance();

                ExpressionNode right = ParseAnd();

                left = new BinaryExpressionNode(
                    left, op, right
                );
            }

            return left;
        }

        // ==========================================
        // LOGICAL AND
        // ==========================================

        private ExpressionNode ParseAnd()
        {
            ExpressionNode left = ParseNot();

            while (Check(TokenType.And))
            {
                Token op = Advance();

                ExpressionNode right = ParseNot();

                left = new BinaryExpressionNode(
                    left, op, right
                );
            }

            return left;
        }

        // ==========================================
        // LOGICAL NOT
        // NotExpr -> not NotExpr | Relation
        // ==========================================

        private ExpressionNode ParseNot()
        {
            if (Check(TokenType.Not))
            {
                Token op = Advance();

                ExpressionNode operand = ParseNot();

                return new UnaryExpressionNode(
                    op, operand
                );
            }

            return ParseRelation();
        }

        // ==========================================
        // RELATIONAL EXPRESSION
        // Relation -> E RelationTail
        // ==========================================

        private ExpressionNode ParseRelation()
        {
            ExpressionNode left = ParseE();

            if (Current.Type is
                TokenType.GreaterThan or
                TokenType.LessThan or
                TokenType.GreaterThanOrEqual or
                TokenType.LessThanOrEqual or
                TokenType.EqualEqual or
                TokenType.NotEqual)
            {
                Token op = Advance();

                ExpressionNode right = ParseE();

                left = new BinaryExpressionNode(
                    left, op, right
                );
            }

            return left;
        }

        // ==========================================
        // ADDITION AND SUBTRACTION
        // E -> T E'
        // ==========================================

        private ExpressionNode ParseE()
        {
            ExpressionNode left = ParseT();

            while (Current.Type is
                   TokenType.Plus or TokenType.Minus)
            {
                Token op = Advance();

                ExpressionNode right = ParseT();

                left = new BinaryExpressionNode(
                    left, op, right
                );
            }

            return left;
        }

        // ==========================================
        // MULTIPLICATION, DIVISION AND MODULUS
        // T -> F T'
        // ==========================================

        private ExpressionNode ParseT()
        {
            ExpressionNode left = ParseF();

            while (Current.Type is
                   TokenType.Multiply or
                   TokenType.Divide or
                   TokenType.Modulus)
            {
                Token op = Advance();

                ExpressionNode right = ParseF();

                left = new BinaryExpressionNode(
                    left, op, right
                );
            }

            return left;
        }

        // ==========================================
        // FACTOR
        // F -> id | literals | yes | no
        //      | ( Expression )
        // ==========================================

        private ExpressionNode ParseF()
        {
            if (Current.Type is
                TokenType.IntegerLiteral or
                TokenType.DecimalLiteral or
                TokenType.TextLiteral or
                TokenType.Yes or
                TokenType.No)
            {
                return new LiteralNode(Advance());
            }

            if (Check(TokenType.Identifier))
            {
                return new IdentifierNode(Advance());
            }

            if (Match(TokenType.LeftParenthesis))
            {
                ExpressionNode expression = ParseExpression();

                Consume(
                    TokenType.RightParenthesis,
                    "Expected ')' after expression."
                );

                return expression;
            }

            throw CreateError(
                "SYN003",
                $"Unexpected token '{Current.Lexeme}'. " +
                "Expected a valid expression.",
                Current
            );
        }
    }
}
