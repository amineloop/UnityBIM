using System;
using System.Collections.Generic;
using System.Globalization;

namespace IfcRuntimeParser
{
    public sealed class IfcParser
    {
        private readonly IfcTokenizer _tokenizer;
        private IfcToken _current;

        public IfcParser(string text)
        {
            _tokenizer = new IfcTokenizer(text);
            _current = _tokenizer.NextToken();
        }

        public IfcFile Parse()
        {
            var file = new IfcFile();
            while (_current.Type != IfcTokenType.End)
            {
                if (_current.Type == IfcTokenType.Hash)
                {
                    var entity = ParseEntity();
                    file.AddEntity(entity);
                }
                else
                {
                    Advance();
                }
            }

            return file;
        }

        private IfcEntity ParseEntity()
        {
            Expect(IfcTokenType.Hash);
            int id = ParseIntToken();
            Expect(IfcTokenType.Equals);
            string type = ParseIdentifier();
            Expect(IfcTokenType.OpenParen);
            var args = ParseArgumentList();
            Expect(IfcTokenType.CloseParen);
            Expect(IfcTokenType.Semicolon);
            return new IfcEntity(id, type, args);
        }

        private List<IfcValue> ParseArgumentList()
        {
            var list = new List<IfcValue>();
            if (_current.Type == IfcTokenType.CloseParen)
            {
                return list;
            }

            while (true)
            {
                list.Add(ParseValue());
                if (_current.Type == IfcTokenType.Comma)
                {
                    Advance();
                    continue;
                }

                break;
            }

            return list;
        }

        private IfcValue ParseValue()
        {
            switch (_current.Type)
            {
                case IfcTokenType.Dollar:
                    Advance();
                    return IfcNull.Instance;
                case IfcTokenType.String:
                {
                    string value = _current.Lexeme;
                    Advance();
                    return new IfcString(value);
                }
                case IfcTokenType.Number:
                {
                    double value = double.Parse(_current.Lexeme, CultureInfo.InvariantCulture);
                    Advance();
                    return new IfcNumber(value);
                }
                case IfcTokenType.Boolean:
                {
                    bool value = string.Equals(_current.Lexeme, "TRUE", StringComparison.OrdinalIgnoreCase);
                    Advance();
                    return new IfcBoolean(value);
                }
                case IfcTokenType.Enum:
                {
                    string value = _current.Lexeme;
                    Advance();
                    return new IfcEnum(value);
                }
                case IfcTokenType.Hash:
                {
                    Advance();
                    int id = ParseIntToken();
                    return new IfcEntityRef(id);
                }
                case IfcTokenType.OpenParen:
                case IfcTokenType.OpenList:
                    return ParseList();
                case IfcTokenType.Identifier:
                {
                    string name = _current.Lexeme;
                    Advance();
                    if (_current.Type == IfcTokenType.OpenParen)
                    {
                        Advance();
                        var args = ParseArgumentList();
                        Expect(IfcTokenType.CloseParen);
                        var items = new List<IfcValue>
                        {
                            new IfcString(name),
                            new IfcList(args)
                        };
                        return new IfcList(items);
                    }

                    return new IfcString(name);
                }
                default:
                    throw new FormatException($"Unexpected token {_current.Type}");
            }
        }

        private IfcList ParseList()
        {
            bool isParen = _current.Type == IfcTokenType.OpenParen;
            Advance();
            var items = new List<IfcValue>();
            if ((isParen && _current.Type == IfcTokenType.CloseParen) || (!isParen && _current.Type == IfcTokenType.CloseList))
            {
                Advance();
                return new IfcList(items);
            }

            while (true)
            {
                items.Add(ParseValue());
                if (_current.Type == IfcTokenType.Comma)
                {
                    Advance();
                    continue;
                }

                break;
            }

            Expect(isParen ? IfcTokenType.CloseParen : IfcTokenType.CloseList);
            return new IfcList(items);
        }

        private int ParseIntToken()
        {
            if (_current.Type != IfcTokenType.Number)
            {
                throw new FormatException($"Expected number but got {_current.Type}");
            }

            int id = int.Parse(_current.Lexeme, CultureInfo.InvariantCulture);
            Advance();
            return id;
        }

        private string ParseIdentifier()
        {
            if (_current.Type != IfcTokenType.Identifier)
            {
                throw new FormatException($"Expected identifier but got {_current.Type}");
            }

            string value = _current.Lexeme;
            Advance();
            return value;
        }

        private void Expect(IfcTokenType type)
        {
            if (_current.Type != type)
            {
                throw new FormatException($"Expected {type} but got {_current.Type}");
            }

            Advance();
        }

        private void Advance()
        {
            _current = _tokenizer.NextToken();
        }
    }
}
