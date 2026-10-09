namespace BuildQuest.Core.Lang;

public enum TokenKind
{
    Keyword,
    Identifier,
    Number,
    String,
    Punctuation,
    Comment,
    Whitespace,
}

public sealed record Token(TokenKind Kind, string Text, int Start);

/// <summary>
/// 字句解析の様子を見せるための小さな C# レキサー。
/// 1 行分を、キーワード / 識別子 / 数値 / 文字列 / 記号 / コメント / 空白 に切る。
/// (本物の Roslyn は前処理指令や補間文字列なども扱うが、ここでは解説に要る範囲だけ。)
/// </summary>
public static class MiniLexer
{
    public static readonly HashSet<string> Keywords =
    [
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "class", "const",
        "continue", "decimal", "default", "do", "double", "else", "enum", "false", "finally", "for",
        "foreach", "if", "in", "int", "interface", "internal", "is", "long", "namespace", "new", "null",
        "object", "out", "override", "private", "protected", "public", "readonly", "record", "ref",
        "return", "sealed", "static", "string", "struct", "switch", "this", "throw", "true", "try",
        "typeof", "using", "var", "void", "while", "byte", "required", "init", "get", "set",
    ];

    private static readonly string[] MultiCharPunct = ["=>", "==", "!=", "<=", ">=", "&&", "||", "??", "?.", "++", "--", "+=", "-=", "::"];

    public static List<Token> Tokenize(string line)
    {
        var tokens = new List<Token>();
        var i = 0;
        while (i < line.Length)
        {
            var c = line[i];
            var start = i;

            if (char.IsWhiteSpace(c))
            {
                while (i < line.Length && char.IsWhiteSpace(line[i])) i++;
                tokens.Add(new(TokenKind.Whitespace, line[start..i], start));
            }
            else if (c == '/' && i + 1 < line.Length && line[i + 1] == '/')
            {
                tokens.Add(new(TokenKind.Comment, line[i..], start));
                i = line.Length;
            }
            else if (c == '"' || (c == '$' && i + 1 < line.Length && line[i + 1] == '"'))
            {
                if (c == '$') i++;
                i++;
                while (i < line.Length && line[i] != '"')
                {
                    if (line[i] == '\\') i++;
                    i++;
                }
                i = Math.Min(i + 1, line.Length);
                tokens.Add(new(TokenKind.String, line[start..i], start));
            }
            else if (char.IsDigit(c))
            {
                while (i < line.Length && (char.IsLetterOrDigit(line[i]) || line[i] == '_' || line[i] == '.')) i++;
                tokens.Add(new(TokenKind.Number, line[start..i], start));
            }
            else if (char.IsLetter(c) || c == '_' || c == '@')
            {
                i++;
                while (i < line.Length && (char.IsLetterOrDigit(line[i]) || line[i] == '_')) i++;
                var word = line[start..i];
                tokens.Add(new(Keywords.Contains(word) ? TokenKind.Keyword : TokenKind.Identifier, word, start));
            }
            else
            {
                var multi = MultiCharPunct.FirstOrDefault(p => string.CompareOrdinal(line, i, p, 0, p.Length) == 0);
                i += multi?.Length ?? 1;
                tokens.Add(new(TokenKind.Punctuation, line[start..i], start));
            }
        }
        return tokens;
    }

    /// <summary>空白を除いたトークン。</summary>
    public static List<Token> Significant(string line) =>
        Tokenize(line).Where(t => t.Kind != TokenKind.Whitespace).ToList();

    public static string KindName(TokenKind k) => k switch
    {
        TokenKind.Keyword => "キーワード",
        TokenKind.Identifier => "識別子",
        TokenKind.Number => "数値",
        TokenKind.String => "文字列",
        TokenKind.Punctuation => "記号",
        TokenKind.Comment => "コメント",
        _ => "空白",
    };
}
