// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Barbatos Labs | Pham The Hung and Barbatos.Pallas Contributors.
// All Rights Reserved.

using System.Collections.Immutable;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace Barbatos.Pallas.Expressions;

/// <summary>
/// Reads the text of a formula by recursive descent, one token ahead, and stops at the first error (docs/FORMULAS.md §1).
/// </summary>
/// <remarks>
/// A method that fails returns <see langword="null"/> after recording the error, and every caller passes the
/// <see langword="null"/> on: reading allocates no exception, and the first error recorded is the one reported.
/// </remarks>
internal sealed class FormulaReader
{
    private readonly string _text;
    private readonly FormulaSyntax _syntax;
    private int _next;
    private Token _current;
    private int _depth;
    private FormulaDiagnostic? _diagnostic;

    public FormulaReader(string text, FormulaSyntax syntax)
    {
        _text = text;
        _syntax = syntax;
    }

    private enum TokenKind
    {
        End,
        Number,
        Name,
        Plus,
        Minus,
        Times,
        Divide,
        Caret,
        OpenParenthesis,
        CloseParenthesis,
        Comma,
        InvalidNumber,
        InvalidCharacter,
    }

    public FormulaParseResult Read()
    {
        Advance();
        if (_current.Kind == TokenKind.End)
        {
            return new FormulaParseResult(_text, null, new FormulaDiagnostic(FormulaErrorCode.Empty, new SourceSpan(0, _text.Length)));
        }

        FormulaNode? root = Expression();
        if (root is not null && _current.Kind != TokenKind.End)
        {
            root = Fail(Unexpected(_current.Kind), _current.Span);
        }

        return new FormulaParseResult(_text, root, root is null ? _diagnostic : null);
    }

    // Where an operator, a ")" or the end was expected, and something else is found.
    private static FormulaErrorCode Unexpected(TokenKind kind) => kind switch
    {
        TokenKind.End => FormulaErrorCode.MissingClosingParenthesis,
        TokenKind.CloseParenthesis => FormulaErrorCode.UnmatchedClosingParenthesis,
        TokenKind.Comma => FormulaErrorCode.MisplacedComma,
        TokenKind.InvalidNumber => FormulaErrorCode.InvalidNumber,
        _ => FormulaErrorCode.UnexpectedCharacter,
    };

    private static bool IsNameStart(Rune rune) => rune.Value == '_' || Rune.IsLetter(rune);

    // h₀ (subscript digits), A′s (prime) and x̄ (a combining mark) are names as a standard prints them; ² is not, being a power.
    private static bool IsNamePart(Rune rune) =>
        IsNameStart(rune)
        || rune.Value is >= '0' and <= '9'
        || rune.Value is >= 0x2080 and <= 0x2089
        || rune.Value == 0x2032
        || Rune.GetUnicodeCategory(rune) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;

    private FormulaNode? Expression()
    {
        FormulaNode? left = Term();
        while (left is not null && _current.Kind is TokenKind.Plus or TokenKind.Minus)
        {
            Token sign = _current;
            Advance();
            FormulaNode? right = Term();
            left = right is null ? null : Binary(sign.Kind == TokenKind.Plus ? FormulaOperator.Add : FormulaOperator.Subtract, left, right, sign.Span);
        }

        return left;
    }

    private FormulaNode? Term()
    {
        FormulaNode? left = Unary();
        while (left is not null && _current.Kind is TokenKind.Times or TokenKind.Divide)
        {
            Token sign = _current;
            Advance();
            FormulaNode? right = Unary();
            left = right is null ? null : Binary(sign.Kind == TokenKind.Times ? FormulaOperator.Multiply : FormulaOperator.Divide, left, right, sign.Span);
        }

        return left;
    }

    private FormulaNode? Unary()
    {
        if (_current.Kind != TokenKind.Minus)
        {
            return Power();
        }

        Token sign = _current;
        if (!Enter())
        {
            return null;
        }

        Advance();
        FormulaNode? operand = Unary();
        _depth--;
        return operand is null ? null : Checked(new FormulaNegation(operand, SourceSpan.Covering(sign.Span, operand.Span)), sign.Span);
    }

    private FormulaNode? Power()
    {
        FormulaNode? primary = Primary();
        if (primary is null || _current.Kind != TokenKind.Caret)
        {
            return primary;
        }

        Token caret = _current;
        if (!Enter())
        {
            return null;
        }

        // The exponent may carry a sign, 2^-1, and is itself a power, so a^b^c is a^(b^c).
        Advance();
        FormulaNode? exponent = Unary();
        _depth--;
        return exponent is null ? null : Binary(FormulaOperator.Power, primary, exponent, caret.Span);
    }

    private FormulaNode? Primary()
    {
        Token token = _current;
        FormulaNode? operand;
        switch (token.Kind)
        {
            case TokenKind.Number:
                operand = Number(token.Span);
                Advance();
                break;
            case TokenKind.Name:
                operand = NameOrCall(token.Span);
                break;
            case TokenKind.OpenParenthesis:
                operand = Group(token.Span);
                break;
            case TokenKind.InvalidNumber:
                return Fail(FormulaErrorCode.InvalidNumber, token.Span);
            case TokenKind.InvalidCharacter:
                return Fail(FormulaErrorCode.UnexpectedCharacter, token.Span);
            default:
                return Fail(FormulaErrorCode.MissingOperand, token.Span);
        }

        // No implicit multiplication: 2a, 2(a+b) and (a)(b) are refused rather than read as products.
        return operand is not null && _current.Kind is TokenKind.Number or TokenKind.Name or TokenKind.OpenParenthesis
            ? Fail(FormulaErrorCode.MissingOperator, _current.Span)
            : operand;
    }

    private FormulaNumber Number(SourceSpan span)
    {
        string text = _text.Substring(span.Start, span.Length);
        int powerOfTen = text.AsSpan().IndexOfAny('e', 'E');
        string written = powerOfTen < 0 ? text : text[..powerOfTen];
        int? exponent = powerOfTen < 0 ? null : int.Parse(text.AsSpan(powerOfTen + 1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        int point = written.IndexOf('.', StringComparison.Ordinal);
        string whole = (point < 0 ? written : written[..point]).TrimStart('0');
        string significand = (whole.Length == 0 ? "0" : whole) + (point < 0 ? string.Empty : written[point..]);
        return new FormulaNumber(text, significand, point < 0 ? 0 : written.Length - point - 1, exponent, span);
    }

    private FormulaNode? NameOrCall(SourceSpan span)
    {
        string name = _text.Substring(span.Start, span.Length);
        Advance();
        FormulaFunction? function = _syntax.Find(name);
        if (_current.Kind == TokenKind.OpenParenthesis)
        {
            return function is null ? Fail(FormulaErrorCode.UnknownFunction, span) : Call(function, span);
        }

        return function is null ? new FormulaName(name, FormulaNameRole.Number, span) : Fail(FormulaErrorCode.FunctionNotCalled, span);
    }

    private FormulaNode? Call(FormulaFunction function, SourceSpan name)
    {
        if (!Enter())
        {
            return null;
        }

        FormulaNode? call = Arguments(function, name);
        _depth--;
        return call;
    }

    private FormulaNode? Arguments(FormulaFunction function, SourceSpan name)
    {
        ImmutableArray<FormulaNode>.Builder arguments = ImmutableArray.CreateBuilder<FormulaNode>();
        do
        {
            // Past the "(", then past each ",".
            Advance();
            FormulaNode? argument = Argument(function.ArgumentRole(arguments.Count));
            if (argument is null)
            {
                return null;
            }

            arguments.Add(argument);
        }
        while (_current.Kind == TokenKind.Comma);

        if (_current.Kind != TokenKind.CloseParenthesis)
        {
            return Fail(Unexpected(_current.Kind), _current.Span);
        }

        SourceSpan span = SourceSpan.Covering(name, _current.Span);
        Advance();
        return arguments.Count < function.MinimumArguments || arguments.Count > function.MaximumArguments
            ? Fail(FormulaErrorCode.WrongArgumentCount, span)
            : Checked(new FormulaCall(function, arguments.ToImmutable(), span), span);
    }

    // An argument that names a list, a table or a key is a name and nothing more: sum(L), not sum(L+1).
    private FormulaNode? Argument(FormulaNameRole role)
    {
        FormulaNode? argument = Expression();
        if (argument is null || role == FormulaNameRole.Number)
        {
            return argument;
        }

        return argument switch
        {
            FormulaName name => new FormulaName(name.Name, role, name.Span),
            _ => Fail(FormulaErrorCode.NameExpected, argument.Span),
        };
    }

    private FormulaNode? Group(SourceSpan open)
    {
        if (!Enter())
        {
            return null;
        }

        Advance();
        FormulaNode? inner = Expression();
        FormulaNode? group = inner is null ? null : CloseGroup(inner, open);
        _depth--;
        return group;
    }

    private FormulaNode? CloseGroup(FormulaNode inner, SourceSpan open)
    {
        if (_current.Kind != TokenKind.CloseParenthesis)
        {
            return Fail(Unexpected(_current.Kind), _current.Span);
        }

        SourceSpan span = SourceSpan.Covering(open, _current.Span);
        Advance();
        return Checked(new FormulaGroup(inner, span), span);
    }

    private FormulaNode? Binary(FormulaOperator @operator, FormulaNode left, FormulaNode right, SourceSpan operatorSpan) =>
        Checked(new FormulaBinary(@operator, left, right, operatorSpan), operatorSpan);

    // A tree deeper than MaxDepth is refused where it gets too deep, whether by nesting or by a chain of operators.
    private FormulaNode? Checked(FormulaNode node, SourceSpan at) =>
        node.Depth > FormulaParser.MaxDepth ? Fail(FormulaErrorCode.TooDeep, at) : node;

    // Each level of recursion adds a level to the tree, so this guard only ever trips on a tree too deep anyway; the
    // stack check is for a thread with little stack left.
    private bool Enter()
    {
        if (_depth >= FormulaParser.MaxDepth || !RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            Fail(FormulaErrorCode.TooDeep, _current.Span);
            return false;
        }

        _depth++;
        return true;
    }

    private FormulaNode? Fail(FormulaErrorCode code, SourceSpan span)
    {
        _diagnostic ??= new FormulaDiagnostic(code, span);
        return null;
    }

    private void Advance()
    {
        int start = _next;
        while (start < _text.Length && char.IsWhiteSpace(_text[start]))
        {
            start++;
        }

        (TokenKind kind, int end) = start < _text.Length ? Lex(start) : (TokenKind.End, start);
        _current = new Token(kind, new SourceSpan(start, end - start));
        _next = end;
    }

    private (TokenKind Kind, int End) Lex(int start)
    {
        char first = _text[start];
        if (char.IsAsciiDigit(first))
        {
            return NumberEnd(start);
        }

        if (first == '.')
        {
            int digits = Digits(start + 1);
            return digits > start + 1 ? (TokenKind.InvalidNumber, digits) : (TokenKind.InvalidCharacter, start + 1);
        }

        // A lone surrogate is no rune: TryGetRuneAt leaves U+0000, which starts nothing.
        _ = Rune.TryGetRuneAt(_text, start, out Rune rune);
        if (IsNameStart(rune))
        {
            return (TokenKind.Name, NameEnd(start));
        }

        TokenKind kind = first switch
        {
            '+' => TokenKind.Plus,
            '-' or '−' => TokenKind.Minus,
            '*' or '×' or '·' or '⋅' => TokenKind.Times,
            '/' or '÷' => TokenKind.Divide,
            '^' => TokenKind.Caret,
            '(' => TokenKind.OpenParenthesis,
            ')' => TokenKind.CloseParenthesis,
            ',' => TokenKind.Comma,
            _ => TokenKind.InvalidCharacter,
        };

        // An invalid character is reported whole: a symbol beyond the first plane is not cut in half.
        return (kind, start + (kind == TokenKind.InvalidCharacter ? rune.Utf16SequenceLength : 1));
    }

    private (TokenKind Kind, int End) NumberEnd(int start)
    {
        int end = Digits(start);
        if (end < _text.Length && _text[end] == '.')
        {
            int fraction = Digits(end + 1);
            if (fraction == end + 1)
            {
                return (TokenKind.InvalidNumber, fraction);
            }

            end = fraction;
        }

        if (end < _text.Length && _text[end] is 'e' or 'E')
        {
            int sign = end + 1;
            int digits = sign < _text.Length && _text[sign] is '+' or '-' ? sign + 1 : sign;
            int exponentEnd = Digits(digits);
            bool readable = exponentEnd > digits
                && int.TryParse(_text.AsSpan(sign, exponentEnd - sign), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int _);
            return (readable ? TokenKind.Number : TokenKind.InvalidNumber, exponentEnd);
        }

        return (TokenKind.Number, end);
    }

    private int Digits(int start)
    {
        int end = start;
        while (end < _text.Length && char.IsAsciiDigit(_text[end]))
        {
            end++;
        }

        return end;
    }

    private int NameEnd(int start)
    {
        int end = start;
        while (end < _text.Length)
        {
            _ = Rune.TryGetRuneAt(_text, end, out Rune rune);
            if (!IsNamePart(rune))
            {
                break;
            }

            end += rune.Utf16SequenceLength;
        }

        return end;
    }

    private readonly record struct Token(TokenKind Kind, SourceSpan Span);
}
