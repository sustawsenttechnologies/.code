using System.Globalization;
using System.Text;

namespace Code18.Compiler.Python;

public enum PyTokenType { Name, Number, String, Op, Newline, Indent, Dedent, EndMarker }

public readonly record struct PyToken(PyTokenType Type, string Text, int Line, int Column)
{
    public bool IsWord => Type is PyTokenType.Name or PyTokenType.Number;
    public bool Is(string op) => Type == PyTokenType.Op && Text == op;
    public bool IsName(string name) => Type == PyTokenType.Name && Text == name;
    public override string ToString() => $"{Type} '{Text}' @{Line}:{Column}";
}

public sealed class PySyntaxException(string message, int line, int column) : Exception(message)
{
    public int Line { get; } = line;
    public int Column { get; } = column;
}

/// <summary>
/// Python 3 tokenizer (3.8 – 3.14 syntax, including 3.12 nested f-strings). Comments are not
/// emitted as tokens but collected separately (pragmas such as "# c18: keep" are read from them).
/// </summary>
public sealed class PyTokenizer
{
    private static readonly string[] Ops3 = ["**=", "//=", ">>=", "<<=", "...", "!="];
    private static readonly string[] Ops2 =
    [
        "**", "//", ">>", "<<", "<=", ">=", "==", "!=", "->", "+=", "-=", "*=", "/=", "%=", "&=", "|=", "^=", "@=", ":=",
    ];
    private const string Ops1 = "+-*/%@&|^~<>()[]{},:;.=";

    public static readonly HashSet<string> AllOperators = [.. Ops3, .. Ops2, .. Ops1.Select(c => c.ToString())];

    private readonly string _src;
    private int _pos;
    private int _line = 1;
    private int _lineStart;
    private int _parenDepth;
    private readonly List<PyToken> _tokens = [];
    private readonly Stack<int> _indents = new([0]);

    public Dictionary<int, string> Comments { get; } = [];

    private PyTokenizer(string source)
    {
        _src = source.Length > 0 && source[0] == '﻿' ? source[1..] : source;
    }

    public static List<PyToken> Tokenize(string source) => Tokenize(source, out _);

    public static List<PyToken> Tokenize(string source, out Dictionary<int, string> comments)
    {
        var t = new PyTokenizer(source);
        t.Run();
        comments = t.Comments;
        return t._tokens;
    }

    private char Cur => _pos < _src.Length ? _src[_pos] : '\0';
    private char Peek(int o = 1) => _pos + o < _src.Length ? _src[_pos + o] : '\0';
    private int Col => _pos - _lineStart;

    private void Run()
    {
        bool atLineStart = true;
        while (true)
        {
            if (atLineStart && _parenDepth == 0)
            {
                if (!HandleIndentation()) break; // EOF
                atLineStart = false;
            }

            if (_pos >= _src.Length) break;
            char c = Cur;

            if (c is ' ' or '\t' or '\f') { _pos++; continue; }

            if (c == '#') { ReadComment(); continue; }

            if (c == '\\')
            {
                int p = _pos + 1;
                if (p < _src.Length && (_src[p] == '\n' || _src[p] == '\r'))
                {
                    _pos = p;
                    ConsumeNewline();
                    continue;
                }
                throw Error("unexpected character after line continuation character");
            }

            if (c is '\n' or '\r')
            {
                ConsumeNewline();
                if (_parenDepth == 0)
                {
                    EmitNewlineIfNeeded();
                    atLineStart = true;
                }
                continue;
            }

            if (IsIdentStart(c)) { ReadNameOrPrefixedString(); continue; }
            if (char.IsAsciiDigit(c) || (c == '.' && char.IsAsciiDigit(Peek()))) { ReadNumber(); continue; }
            if (c is '"' or '\'') { ReadString(_pos, ""); continue; }

            ReadOperator();
        }

        if (_parenDepth > 0) throw Error("unexpected EOF: unclosed bracket");
        EmitNewlineIfNeeded();
        while (_indents.Count > 1)
        {
            _indents.Pop();
            _tokens.Add(new PyToken(PyTokenType.Dedent, "", _line, 0));
        }
        _tokens.Add(new PyToken(PyTokenType.EndMarker, "", _line, 0));
    }

    /// <summary>Measures indentation of a new logical line. Skips blank and comment-only lines. Returns false at EOF.</summary>
    private bool HandleIndentation()
    {
        while (true)
        {
            int col = 0;
            while (_pos < _src.Length)
            {
                char c = _src[_pos];
                if (c == ' ') col++;
                else if (c == '\t') col = (col / 8 + 1) * 8;
                else if (c == '\f') col = 0;
                else break;
                _pos++;
            }
            if (_pos >= _src.Length) return false;
            char ch = _src[_pos];
            if (ch == '#') { ReadComment(); }
            if (_pos >= _src.Length) return false;
            ch = _src[_pos];
            if (ch is '\n' or '\r') { ConsumeNewline(); continue; }
            if (ch == '\\' && _pos + 1 < _src.Length && _src[_pos + 1] is '\n' or '\r')
            {
                // A blank line that is only a continuation: treat like whitespace.
                _pos++;
                ConsumeNewline();
                continue;
            }

            int top = _indents.Peek();
            if (col > top)
            {
                _indents.Push(col);
                _tokens.Add(new PyToken(PyTokenType.Indent, "", _line, 0));
            }
            else if (col < top)
            {
                while (_indents.Count > 1 && col < _indents.Peek())
                {
                    _indents.Pop();
                    _tokens.Add(new PyToken(PyTokenType.Dedent, "", _line, 0));
                }
                if (col != _indents.Peek())
                    throw Error("unindent does not match any outer indentation level");
            }
            return true;
        }
    }

    private void ReadComment()
    {
        int start = _pos;
        while (_pos < _src.Length && _src[_pos] is not ('\n' or '\r')) _pos++;
        Comments[_line] = _src[start.._pos];
    }

    private void ConsumeNewline()
    {
        if (Cur == '\r' && Peek() == '\n') _pos += 2;
        else _pos++;
        _line++;
        _lineStart = _pos;
    }

    private void EmitNewlineIfNeeded()
    {
        if (_tokens.Count == 0) return;
        var last = _tokens[^1].Type;
        if (last is PyTokenType.Newline or PyTokenType.Indent or PyTokenType.Dedent) return;
        _tokens.Add(new PyToken(PyTokenType.Newline, "\n", _line, Col));
    }

    private static bool IsIdentStart(char c) =>
        c == '_' || char.IsAsciiLetter(c) ||
        (c > 0x7F && (char.IsLetter(c) || char.IsHighSurrogate(c) || char.GetUnicodeCategory(c) is UnicodeCategory.LetterNumber));

    private static bool IsIdentPart(char c) =>
        IsIdentStart(c) || char.IsAsciiDigit(c) ||
        (c > 0x7F && char.GetUnicodeCategory(c) is UnicodeCategory.DecimalDigitNumber or UnicodeCategory.NonSpacingMark
            or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.ConnectorPunctuation) ||
        char.IsSurrogate(c);

    private static bool IsStringPrefix(string s)
    {
        if (s.Length is 0 or > 2) return false;
        string l = s.ToLowerInvariant();
        return l is "r" or "u" or "b" or "f" or "t" or "br" or "rb" or "fr" or "rf" or "tr" or "rt";
    }

    private void ReadNameOrPrefixedString()
    {
        int start = _pos;
        int line = _line, col = Col;
        _pos++;
        while (_pos < _src.Length && IsIdentPart(_src[_pos])) _pos++;
        string name = _src[start.._pos];
        if (Cur is '"' or '\'' && IsStringPrefix(name))
        {
            ReadString(start, name);
            return;
        }
        _tokens.Add(new PyToken(PyTokenType.Name, name, line, col));
    }

    private void ReadNumber()
    {
        int start = _pos;
        int line = _line, col = Col;
        if (Cur == '0' && Peek() is 'x' or 'X' or 'o' or 'O' or 'b' or 'B')
        {
            _pos += 2;
            while (_pos < _src.Length && (char.IsAsciiHexDigit(_src[_pos]) || (_src[_pos] == '_' && char.IsAsciiHexDigit(Peek())))) _pos++;
        }
        else
        {
            ReadDigits();
            if (Cur == '.')
            {
                _pos++;
                ReadDigits();
            }
            if (Cur is 'e' or 'E' && (char.IsAsciiDigit(Peek()) || (Peek() is '+' or '-' && char.IsAsciiDigit(Peek(2)))))
            {
                _pos += Peek() is '+' or '-' ? 2 : 1;
                ReadDigits();
            }
            if (Cur is 'j' or 'J') _pos++;
        }
        _tokens.Add(new PyToken(PyTokenType.Number, _src[start.._pos], line, col));
    }

    private void ReadDigits()
    {
        while (_pos < _src.Length && (char.IsAsciiDigit(_src[_pos]) || (_src[_pos] == '_' && char.IsAsciiDigit(Peek()))))
            _pos++;
    }

    private void ReadString(int start, string prefix)
    {
        int line = _line, col = start - _lineStart;
        string lp = prefix.ToLowerInvariant();
        bool raw = lp.Contains('r');
        bool formatted = lp.Contains('f') || lp.Contains('t');
        ScanStringBody(raw, formatted);
        _tokens.Add(new PyToken(PyTokenType.String, _src[start.._pos], line, col));
    }

    /// <summary>Scans from the opening quote to just after the closing quote.</summary>
    private void ScanStringBody(bool raw, bool formatted)
    {
        char q = Cur;
        bool triple = Peek() == q && Peek(2) == q;
        _pos += triple ? 3 : 1;
        while (true)
        {
            if (_pos >= _src.Length) throw Error("unterminated string literal");
            char c = _src[_pos];
            if (c == '\\')
            {
                _pos++;
                if (_pos < _src.Length)
                {
                    if (_src[_pos] is '\n' or '\r') ConsumeNewline();
                    else if (formatted && _src[_pos] is '{' or '}') { /* "\{" still opens a field */ }
                    else _pos++;
                }
                continue;
            }
            if (c is '\n' or '\r')
            {
                if (!triple) throw Error("unterminated string literal (missing closing quote)");
                ConsumeNewline();
                continue;
            }
            if (c == q)
            {
                if (!triple) { _pos++; return; }
                if (Peek() == q && Peek(2) == q) { _pos += 3; return; }
                _pos++;
                continue;
            }
            if (formatted && c == '{')
            {
                if (Peek() == '{') { _pos += 2; continue; }
                _pos++;
                ScanFStringExpression(raw);
                continue;
            }
            if (formatted && c == '}')
            {
                // "}}" is an escaped brace; a lone "}" is invalid but we let Python report it.
                _pos += Peek() == '}' ? 2 : 1;
                continue;
            }
            _pos++;
        }
    }

    /// <summary>Scans a replacement field after '{' up to and including the matching '}'.</summary>
    private void ScanFStringExpression(bool raw)
    {
        int depth = 0;
        while (true)
        {
            if (_pos >= _src.Length) throw Error("unterminated f-string replacement field");
            char c = _src[_pos];
            switch (c)
            {
                case '\n' or '\r':
                    ConsumeNewline();
                    continue;
                case '\'' or '"':
                    ScanNestedString();
                    continue;
                case '(' or '[' or '{':
                    depth++;
                    _pos++;
                    continue;
                case ')' or ']':
                    depth--;
                    _pos++;
                    continue;
                case '}':
                    if (depth == 0) { _pos++; return; }
                    depth--;
                    _pos++;
                    continue;
                case '!' when depth == 0 && Peek() != '=':
                    _pos++;
                    continue;
                case ':' when depth == 0:
                    _pos++;
                    ScanFormatSpec(raw);
                    return;
                case '#':
                    while (_pos < _src.Length && _src[_pos] is not ('\n' or '\r')) _pos++;
                    continue;
                default:
                    _pos++;
                    continue;
            }
        }
    }

    /// <summary>Format spec after ':' — literal text with nested replacement fields, ends at '}'.</summary>
    private void ScanFormatSpec(bool raw)
    {
        while (true)
        {
            if (_pos >= _src.Length) throw Error("unterminated f-string format spec");
            char c = _src[_pos];
            if (c == '{')
            {
                _pos++;
                ScanFStringExpression(raw);
                continue;
            }
            if (c == '}') { _pos++; return; }
            if (c is '\n' or '\r') { ConsumeNewline(); continue; }
            _pos++;
        }
    }

    private void ScanNestedString()
    {
        // Nested string inside an f-string expression may itself have a prefix already consumed as part of the
        // expression text (e.g. f"{x + rb'..'}"); we only need the boundaries, so scan it as a plain/f string.
        int p = _pos - 1;
        var prefix = new StringBuilder();
        while (p >= 0 && char.IsAsciiLetter(_src[p]) && prefix.Length < 2) { prefix.Insert(0, _src[p]); p--; }
        string lp = prefix.ToString().ToLowerInvariant();
        bool isPrefix = IsStringPrefix(lp) && (p < 0 || !IsIdentPart(_src[p]));
        bool raw = isPrefix && lp.Contains('r');
        bool formatted = isPrefix && (lp.Contains('f') || lp.Contains('t'));
        ScanStringBody(raw, formatted);
    }

    private void ReadOperator()
    {
        int line = _line, col = Col;
        string? op = null;
        if (_pos + 3 <= _src.Length)
        {
            string s3 = _src.Substring(_pos, 3);
            if (Array.IndexOf(Ops3, s3) >= 0) op = s3;
        }
        if (op is null && _pos + 2 <= _src.Length)
        {
            string s2 = _src.Substring(_pos, 2);
            if (Array.IndexOf(Ops2, s2) >= 0) op = s2;
        }
        if (op is null)
        {
            char c = Cur;
            if (Ops1.IndexOf(c) < 0)
            {
                if (c == '!' || c == '$' || c == '?' || c == '`')
                    throw Error($"invalid character '{c}'");
                throw Error($"invalid character '{c}' (U+{(int)c:X4})");
            }
            op = c.ToString();
        }
        _pos += op.Length;
        if (op is "(" or "[" or "{") _parenDepth++;
        else if (op is ")" or "]" or "}")
        {
            if (_parenDepth == 0) throw Error($"unmatched '{op}'");
            _parenDepth--;
        }
        _tokens.Add(new PyToken(PyTokenType.Op, op, line, col));
    }

    private PySyntaxException Error(string message) => new(message, _line, Col + 1);
}
