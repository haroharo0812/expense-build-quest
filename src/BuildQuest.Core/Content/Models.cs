namespace BuildQuest.Core.Content;

/// <summary>
/// 1 コマ分の解説。画面上のアニメーション (Scene) と、下の会話窓に出す台詞の組。
/// 台詞の {key} は <see cref="Facts.ProjectFacts"/> の値に置き換えて表示する。
/// </summary>
public sealed record Beat(string Scene, string Speaker, string Text);

/// <summary>ステージ終わりのクイズ 1 問。Answer は Choices の添字。</summary>
public sealed record QuizQuestion(string Question, string[] Choices, int Answer, string Explanation);

/// <summary>図鑑に載る用語。クリアしたステージの用語だけ読める。</summary>
public sealed record Term(string Word, string Description, int Stage);

public sealed class Stage
{
    public required int No { get; init; }
    public required string Title { get; init; }

    /// <summary>マップに出す短い名前。</summary>
    public required string MapName { get; init; }

    /// <summary>このステージが「ソース生成 / ビルド / 動作」のどこを扱うか。</summary>
    public required Phase Phase { get; init; }

    public required string Goal { get; init; }
    public required IReadOnlyList<Beat> Beats { get; init; }
    public required IReadOnlyList<QuizQuestion> Quiz { get; init; }
    public required IReadOnlyList<Term> Terms { get; init; }
}

public enum Phase
{
    Source,
    Build,
    Run,
}

public static class PhaseText
{
    public static string Name(Phase p) => p switch
    {
        Phase.Source => "ソース生成",
        Phase.Build => "ビルド",
        _ => "動作",
    };
}
