
using System;
using System.Collections.Generic;

namespace Mubrix.Compiler
{
    public class Lexer
    {
        private readonly string _source;
        private readonly List<Token> _tokens = new();

        // Lexical error storage
        private readonly List<CompilerError> _errors = new();

        public IReadOnlyList<CompilerError> Errors =>
            _errors.AsReadOnly();

        private int _position = 0;
        private int _line = 1;
        private int _column = 1;

        // Mubrix reserved keywords
        private static readonly Dictionary<string, TokenType> Keywords =
            new(StringComparer.Ordinal)
        {
            { "number", TokenType.Number },
            { "fraction", TokenType.Fraction },
            { "text", TokenType.Text },
            { "logic", TokenType.Logic },

            { "yes", TokenType.Yes },
            { "no", TokenType.No },

            { "check", TokenType.Check },
            { "otherwise", TokenType.Otherwise },
            { "repeat", TokenType.Repeat },

            { "show", TokenType.Show },

            { "and", TokenType.And },
            { "or", TokenType.Or },
            { "not", TokenType.Not }
        };

        public Lexer(string source)
        {
            _source = source ?? string.Empty;
        }

        private bool IsAtEnd =>
            _position >= _source.Length;

        private char Current =>
            IsAtEnd ? '\0' : _source[_position];

        private char Peek()
        {
            return _position + 1 < _source.Length
                ? _source[_position + 1]
                : '\0';
        }

        private void Advance()
        {
            if (IsAtEnd)
                return;

            char character = Current;
            _position++;

            if (character == '\r')
            {
                if (Current == '\n')
                    _position++;

                _line++;
                _column = 1;
            }
            else if (character == '\n')
            {
                _line++;
                _column = 1;
            }
            else
            {
                _column++;
            }
        }

        private static bool IsDigit(char c)
        {
            return c >= '0' && c <= '9';
        }

        private static bool IsLetter(char c)
        {
            return (c >= 'a' && c <= 'z') ||
                   (c >= 'A' && c <= 'Z');
        }

        // Main token generation function
        public List<Token> Tokenize()
        {
            // Reset previous tokens and errors
            _tokens.Clear();
            _errors.Clear();

            _position = 0;
            _line = 1;
            _column = 1;

            while (!IsAtEnd)
            {
                char current = Current;

                // Ignore whitespace
                if (char.IsWhiteSpace(current))
                {
                    Advance();
                    continue;
                }

                // Ignore comments
                if (current == '#')
                {
                    SkipComment();
                    continue;
                }

                // Keywords and identifiers
                if (IsLetter(current) || current == '_')
                {
                    ReadIdentifier();
                    continue;
                }

                // Integer and decimal literals
                if (IsDigit(current))
                {
                    ReadNumber();
                    continue;
                }

                // Text literals
                if (current == '"')
                {
                    ReadText();
                    continue;
                }

                // Operators and delimiters
                ReadSymbol();
            }

            // End of source code
            _tokens.Add(new Token(
                TokenType.EndOfFile,
                string.Empty,
                _line,
                _column
            ));

            return new List<Token>(_tokens);
        }

        // Ignore single-line comments
        private void SkipComment()
        {
            while (!IsAtEnd &&
                   Current != '\n' &&
                   Current != '\r')
            {
                Advance();
            }
        }

        // Recognize keywords and identifiers
        private void ReadIdentifier()
        {
            int start = _position;
            int line = _line;
            int column = _column;

            while (!IsAtEnd &&
                   (IsLetter(Current) ||
                    IsDigit(Current) ||
                    Current == '_'))
            {
                Advance();
            }

            string lexeme = _source.Substring(
                start, _position - start);

            TokenType type = Keywords.TryGetValue(
                lexeme, out TokenType keywordType)
                ? keywordType
                : TokenType.Identifier;

            _tokens.Add(new Token(
                type, lexeme, line, column));
        }

        // Recognize integer and decimal literals
        private void ReadNumber()
        {
            int start = _position;
            int line = _line;
            int column = _column;

            while (IsDigit(Current))
            {
                Advance();
            }

            TokenType type = TokenType.IntegerLiteral;

            if (Current == '.' && IsDigit(Peek()))
            {
                type = TokenType.DecimalLiteral;

                Advance();

                while (IsDigit(Current))
                {
                    Advance();
                }
            }

            string lexeme = _source.Substring(
                start, _position - start);

            _tokens.Add(new Token(
                type, lexeme, line, column));
        }

        // Recognize text literals
        private void ReadText()
        {
            int start = _position;
            int line = _line;
            int column = _column;

            // Skip opening quotation mark
            Advance();

            while (!IsAtEnd &&
                   Current != '"' &&
                   Current != '\n' &&
                   Current != '\r')
            {
                Advance();
            }

            TokenType type;

            if (Current == '"')
            {
                Advance();
                type = TokenType.TextLiteral;
            }
            else
            {
                // Unterminated text literal
                type = TokenType.Invalid;

                ReportError(
                    "LEX002",
                    "Unterminated text literal. Expected closing quotation mark.",
                    line,
                    column
                );
            }

            string lexeme = _source.Substring(
                start, _position - start);

            _tokens.Add(new Token(
                type, lexeme, line, column));
        }

        // Recognize operators and delimiters
        private void ReadSymbol()
        {
            int line = _line;
            int column = _column;

            char current = Current;

            Advance();

            TokenType type;
            string lexeme = current.ToString();

            switch (current)
            {
                case '+':
                    type = TokenType.Plus;
                    break;

                case '-':
                    type = TokenType.Minus;
                    break;

                case '*':
                    type = TokenType.Multiply;
                    break;

                case '/':
                    type = TokenType.Divide;
                    break;

                case '%':
                    type = TokenType.Modulus;
                    break;

                case '=':
                    if (Current == '=')
                    {
                        Advance();
                        lexeme = "==";
                        type = TokenType.EqualEqual;
                    }
                    else
                    {
                        type = TokenType.Assign;
                    }
                    break;

                case '!':
                    if (Current == '=')
                    {
                        Advance();
                        lexeme = "!=";
                        type = TokenType.NotEqual;
                    }
                    else
                    {
                        type = TokenType.Invalid;
                    }
                    break;

                case '>':
                    if (Current == '=')
                    {
                        Advance();
                        lexeme = ">=";
                        type = TokenType.GreaterThanOrEqual;
                    }
                    else
                    {
                        type = TokenType.GreaterThan;
                    }
                    break;

                case '<':
                    if (Current == '=')
                    {
                        Advance();
                        lexeme = "<=";
                        type = TokenType.LessThanOrEqual;
                    }
                    else
                    {
                        type = TokenType.LessThan;
                    }
                    break;

                case ';':
                    type = TokenType.Semicolon;
                    break;

                case '(':
                    type = TokenType.LeftParenthesis;
                    break;

                case ')':
                    type = TokenType.RightParenthesis;
                    break;

                case '{':
                    type = TokenType.LeftBrace;
                    break;

                case '}':
                    type = TokenType.RightBrace;
                    break;

                default:
                    type = TokenType.Invalid;
                    break;
            }

            // Report invalid characters
            if (type == TokenType.Invalid)
            {
                ReportError(
                    "LEX001",
                    $"Unexpected character '{lexeme}'.",
                    line,
                    column
                );
            }

            _tokens.Add(new Token(
                type, lexeme, line, column));
        }

        // Store lexical errors with source position
        private void ReportError(
            string code,
            string message,
            int line,
            int column)
        {
            _errors.Add(new CompilerError(
                code,
                "Lexical Analysis",
                message,
                line,
                column
            ));
        }
    }
}
