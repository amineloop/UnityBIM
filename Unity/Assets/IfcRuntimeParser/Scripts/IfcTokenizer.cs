using System;
using System.Text;

namespace IfcRuntimeParser
{
    public enum IfcTokenType
    {
        End,
        Hash,
        Identifier,
        String,
        Number,
        Comma,
        Equals,
        Semicolon,
        OpenParen,
        CloseParen,
        OpenList,
        CloseList,
        Dollar,
        Enum,
        Boolean
    }

    public struct IfcToken
    {
        public IfcToken(IfcTokenType type, string lexeme)
        {
            Type = type;
            Lexeme = lexeme;
        }

        public IfcTokenType Type { get; }
        public string Lexeme { get; }
    }

    public sealed class IfcTokenizer
    {
        private readonly string _text;
        private int _index;

        public IfcTokenizer(string text)
        {
            _text = text ?? string.Empty;
            _index = 0;
        }

        public IfcToken NextToken()
        {
            SkipWhitespace();

            if (_index >= _text.Length)
            {
                return new IfcToken(IfcTokenType.End, string.Empty);
            }

            char c = _text[_index];
            if (c == '#')
            {
                _index++;
                return new IfcToken(IfcTokenType.Hash, "#");
            }

            if (c == '=')
            {
                _index++;
                return new IfcToken(IfcTokenType.Equals, "=");
            }

            if (c == ';')
            {
                _index++;
                return new IfcToken(IfcTokenType.Semicolon, ";");
            }

            if (c == ',')
            {
                _index++;
                return new IfcToken(IfcTokenType.Comma, ",");
            }

            if (c == '(')
            {
                _index++;
                return new IfcToken(IfcTokenType.OpenParen, "(");
            }

            if (c == ')')
            {
                _index++;
                return new IfcToken(IfcTokenType.CloseParen, ")");
            }

            if (c == '[')
            {
                _index++;
                return new IfcToken(IfcTokenType.OpenList, "[");
            }

            if (c == ']')
            {
                _index++;
                return new IfcToken(IfcTokenType.CloseList, "]");
            }

            if (c == '$')
            {
                _index++;
                return new IfcToken(IfcTokenType.Dollar, "$");
            }

            if (c == '.')
            {
                return ReadEnum();
            }

            if (c == '\' && PeekChar(1) == 'X')
            {
                return ReadIdentifier();
            }

            if (c == '\' || char.IsLetter(c) || c == '_')
            {
                return ReadIdentifier();
            }

            if (c == '\'' )
            {
                return ReadString();
            }

            if (char.IsDigit(c) || c == '-' || c == '+')
            {
                return ReadNumberOrBoolean();
            }

            throw new FormatException($"Unexpected character '{c}' at {_index}.");
        }

        private void SkipWhitespace()
        {
            while (_index < _text.Length)
            {
                char c = _text[_index];
                if (char.IsWhiteSpace(c))
                {
                    _index++;
                    continue;
                }

                if (c == '/' && PeekChar(1) == '*')
                {
                    _index += 2;
                    while (_index < _text.Length && !(_text[_index] == '*' && PeekChar(1) == '/'))
                    {
                        _index++;
                    }

                    if (_index < _text.Length)
                    {
                        _index += 2;
                    }

                    continue;
                }

                if (c == '/' && PeekChar(1) == '/')
                {
                    _index += 2;
                    while (_index < _text.Length && _text[_index] != '\n')
                    {
                        _index++;
                    }

                    continue;
                }

                break;
            }
        }

        private IfcToken ReadIdentifier()
        {
            int start = _index;
            while (_index < _text.Length)
            {
                char c = _text[_index];
                if (char.IsLetterOrDigit(c) || c == '_' || c == '-' || c == '\\')
                {
                    _index++;
                }
                else
                {
                    break;
                }
            }

            string lexeme = _text.Substring(start, _index - start);
            if (string.Equals(lexeme, "TRUE", StringComparison.OrdinalIgnoreCase))
            {
                return new IfcToken(IfcTokenType.Boolean, "TRUE");
            }

            if (string.Equals(lexeme, "FALSE", StringComparison.OrdinalIgnoreCase))
            {
                return new IfcToken(IfcTokenType.Boolean, "FALSE");
            }

            return new IfcToken(IfcTokenType.Identifier, lexeme);
        }

        private IfcToken ReadString()
        {
            _index++;
            var builder = new StringBuilder();
            while (_index < _text.Length)
            {
                char c = _text[_index++];
                if (c == '\'')
                {
                    if (_index < _text.Length && _text[_index] == '\'')
                    {
                        builder.Append('\'');
                        _index++;
                        continue;
                    }

                    break;
                }

                builder.Append(c);
            }

            return new IfcToken(IfcTokenType.String, builder.ToString());
        }

        private IfcToken ReadEnum()
        {
            int start = _index;
            _index++;
            while (_index < _text.Length && _text[_index] != '.')
            {
                _index++;
            }

            if (_index < _text.Length)
            {
                _index++;
            }

            string lexeme = _text.Substring(start + 1, _index - start - 2);
            return new IfcToken(IfcTokenType.Enum, lexeme);
        }

        private IfcToken ReadNumberOrBoolean()
        {
            int start = _index;
            while (_index < _text.Length)
            {
                char c = _text[_index];
                if (char.IsDigit(c) || c == '.' || c == '-' || c == '+' || c == 'E' || c == 'e')
                {
                    _index++;
                    continue;
                }

                break;
            }

            string lexeme = _text.Substring(start, _index - start);
            return new IfcToken(IfcTokenType.Number, lexeme);
        }

        private char PeekChar(int offset)
        {
            int index = _index + offset;
            return index >= 0 && index < _text.Length ? _text[index] : '\0';
        }
    }
}
