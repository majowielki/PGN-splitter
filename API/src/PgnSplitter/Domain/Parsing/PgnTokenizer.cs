using PgnSplitter.Exceptions;

namespace PgnSplitter.Domain.Parsing;

/// <summary>
/// Zamienia surowy tekst PGN na strumień tokenów. Leniwy (yield), więc nie materializuje
/// wszystkich tokenów naraz — istotne przy dużych plikach. Śledzi linię i kolumnę, żeby
/// błędy składni wskazywały pozycję. Nie zna semantyki szachów — traktuje SAN jako
/// nieprzezroczysty token.
/// </summary>
public sealed class PgnTokenizer(string input, string? sourceName = null)
{
    private static readonly HashSet<char> WordTerminators = ['{', '}', '(', ')', '[', ']', ';', '$'];

    private readonly string _input = StripBom(input);
    private int _pos;
    private int _line = 1;
    private int _col = 1;

    public IEnumerable<PgnToken> Tokenize()
    {
        while (!AtEnd)
        {
            var c = Current;

            if (char.IsWhiteSpace(c))
            {
                Advance();
                continue;
            }

            // Mechanizm escape PGN: znak '%' na początku linii → cała linia ignorowana.
            if (c == '%' && _col == 1)
            {
                SkipToEndOfLine();
                continue;
            }

            switch (c)
            {
                case '[':
                    yield return ReadTag();
                    break;
                case '{':
                    yield return ReadBraceComment();
                    break;
                case ';':
                    yield return ReadLineComment();
                    break;
                case '(':
                    yield return Single(PgnTokenType.VariationStart);
                    break;
                case ')':
                    yield return Single(PgnTokenType.VariationEnd);
                    break;
                case '$':
                    yield return ReadNag();
                    break;
                default:
                    foreach (var token in ReadWord())
                    {
                        yield return token;
                    }

                    break;
            }
        }
    }

    private PgnToken ReadTag()
    {
        var (line, col) = (_line, _col);
        Advance(); // '['
        SkipInlineWhitespace();

        var nameStart = _pos;
        while (!AtEnd && !char.IsWhiteSpace(Current) && Current != '"' && Current != ']')
        {
            Advance();
        }

        var name = _input[nameStart.._pos];
        if (name.Length == 0)
        {
            throw Error(line, col, "brak nazwy tagu.");
        }

        SkipInlineWhitespace();
        if (AtEnd || Current != '"')
        {
            throw Error(_line, _col, $"oczekiwano wartości tagu w cudzysłowie dla „{name}\".");
        }

        Advance(); // opening quote
        var value = ReadQuotedValue(line, col);

        SkipInlineWhitespace();
        if (AtEnd || Current != ']')
        {
            throw Error(_line, _col, $"oczekiwano zamknięcia ] tagu {name}.");
        }

        Advance(); // ']'
        return new PgnToken(PgnTokenType.Tag, value, line, col, name);
    }

    private string ReadQuotedValue(int tagLine, int tagCol)
    {
        var sb = new System.Text.StringBuilder();
        while (!AtEnd && Current != '"')
        {
            if (Current == '\\')
            {
                Advance();
                if (AtEnd)
                {
                    break;
                }

                // W PGN escapowane są tylko \" i \\ ; inne zostawiamy dosłownie z backslashem.
                sb.Append(Current is '"' or '\\' ? Current : '\\');
                if (Current is not ('"' or '\\'))
                {
                    sb.Append(Current);
                }

                Advance();
                continue;
            }

            sb.Append(Current);
            Advance();
        }

        if (AtEnd)
        {
            throw Error(tagLine, tagCol, "niedomknięty cudzysłów wartości tagu.");
        }

        Advance(); // closing quote
        return sb.ToString();
    }

    private PgnToken ReadBraceComment()
    {
        var (line, col) = (_line, _col);
        Advance(); // '{'
        var start = _pos;
        while (!AtEnd && Current != '}')
        {
            Advance();
        }

        if (AtEnd)
        {
            throw Error(line, col, "niedomknięty komentarz (brak zamknięcia }).");
        }

        var text = _input[start.._pos];
        Advance(); // '}'
        return new PgnToken(PgnTokenType.Comment, NormalizeComment(text), line, col);
    }

    private PgnToken ReadLineComment()
    {
        var (line, col) = (_line, _col);
        Advance(); // ';'
        var start = _pos;
        while (!AtEnd && Current is not ('\n' or '\r'))
        {
            Advance();
        }

        var text = _input[start.._pos];
        return new PgnToken(PgnTokenType.Comment, NormalizeComment(text), line, col);
    }

    private PgnToken ReadNag()
    {
        var (line, col) = (_line, _col);
        Advance(); // '$'
        var start = _pos;
        while (!AtEnd && char.IsDigit(Current))
        {
            Advance();
        }

        if (_pos == start)
        {
            throw Error(line, col, "oczekiwano numeru po znaku $ (NAG).");
        }

        return new PgnToken(PgnTokenType.Nag, _input[start.._pos], line, col);
    }

    /// <summary>
    /// Czyta „słowo" (ciąg do białego znaku/znaku specjalnego) i interpretuje je jako wynik
    /// partii, prefiks numeru ruchu (ewentualnie sklejony z ruchem: <c>1.e4</c>) albo ruch SAN.
    /// </summary>
    private IEnumerable<PgnToken> ReadWord()
    {
        var (line, col) = (_line, _col);
        var start = _pos;
        while (!AtEnd && !char.IsWhiteSpace(Current) && !WordTerminators.Contains(Current))
        {
            Advance();
        }

        var word = _input[start.._pos];

        if (IsResult(word))
        {
            yield return new PgnToken(PgnTokenType.Result, word, line, col);
            yield break;
        }

        // Prefiks numeru ruchu = opcjonalne cyfry + co najmniej jedna kropka (np. "1.", "12...").
        var k = 0;
        while (k < word.Length && char.IsDigit(word[k]))
        {
            k++;
        }

        var digitsEnd = k;
        while (k < word.Length && word[k] == '.')
        {
            k++;
        }

        var hasDots = k > digitsEnd;
        if (hasDots)
        {
            yield return new PgnToken(PgnTokenType.MoveNumber, word[..k], line, col);
            var remainder = word[k..];
            if (remainder.Length > 0)
            {
                yield return new PgnToken(PgnTokenType.Move, remainder, line, col + k);
            }

            yield break;
        }

        yield return new PgnToken(PgnTokenType.Move, word, line, col);
    }

    private static bool IsResult(string word) =>
        word is "1-0" or "0-1" or "1/2-1/2" or "*";

    private PgnToken Single(PgnTokenType type)
    {
        var token = new PgnToken(type, Current.ToString(), _line, _col);
        Advance();
        return token;
    }

    private static string NormalizeComment(string text) => text.Trim();

    private void SkipInlineWhitespace()
    {
        while (!AtEnd && char.IsWhiteSpace(Current) && Current is not ('\n' or '\r'))
        {
            Advance();
        }
    }

    private void SkipToEndOfLine()
    {
        while (!AtEnd && Current is not ('\n' or '\r'))
        {
            Advance();
        }
    }

    private bool AtEnd => _pos >= _input.Length;

    private char Current => _input[_pos];

    private void Advance()
    {
        if (_input[_pos] == '\n')
        {
            _line++;
            _col = 1;
        }
        else
        {
            _col++;
        }

        _pos++;
    }

    private PgnParseException Error(int line, int col, string message) => new(message, line, col, sourceName);

    private static string StripBom(string input) =>
        input.Length > 0 && input[0] == '﻿' ? input[1..] : input;
}
