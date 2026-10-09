using System.Collections.Concurrent;
using System.Diagnostics;
using BuildQuest.App.Art;
using BuildQuest.App.Engine;
using BuildQuest.Core.Facts;
using static BuildQuest.Core.Pixel.Palette;

namespace BuildQuest.App.Scenes;

/// <summary>
/// 題材の Core プロジェクトを、この PC で本当に dotnet build してみせる。
/// 出力 (bin / obj) は %TEMP%\BuildQuest\artifacts に置き、題材のフォルダには書き込まない。
/// できた DLL から PasswordHasher.Verify の IL を読み出して見せる。
/// </summary>
public sealed class RealBuildScene : Scene
{
    private enum State
    {
        Ready,
        Running,
        Succeeded,
        Failed,
        Unavailable,
    }

    private State _state;

    public bool Running => _state == State.Running;
    public bool Succeeded => _state == State.Succeeded;
    public IReadOnlyList<string> Log => _log;
    public IReadOnlyList<string> Il => _il;
    private readonly ConcurrentQueue<string> _incoming = new();
    private readonly List<string> _log = [];
    private Process? _process;
    private readonly Stopwatch _clock = new();
    private IReadOnlyList<string> _il = [];
    private string? _dll;
    private bool _showIl;

    public static string ArtifactsPath => Path.Combine(Path.GetTempPath(), "BuildQuest", "artifacts");

    public string? ProjectPath { get; }

    public RealBuildScene(Game game) : base(game)
    {
        var root = game.Facts.IsLive ? game.Facts.SourceRoot : ProjectScanner.Locate();
        var proj = root is null ? null : Path.Combine(root, "src", "ExpenseAccounting.Core", "ExpenseAccounting.Core.csproj");
        ProjectPath = proj is not null && File.Exists(proj) ? proj : null;
        _state = ProjectPath is null ? State.Unavailable : State.Ready;
    }

    /// <summary>dotnet build を始める (Enter と同じ)。</summary>
    public void Start()
    {
        if (_state is State.Running or State.Unavailable || ProjectPath is null) return;
        _log.Clear();
        _il = [];
        _showIl = false;
        var psi = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = System.Text.Encoding.UTF8,
            StandardErrorEncoding = System.Text.Encoding.UTF8,
        };
        foreach (var a in new[] { "build", ProjectPath, "--artifacts-path", ArtifactsPath, "-nologo", "-v:m" })
            psi.ArgumentList.Add(a);
        psi.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        psi.Environment["DOTNET_NOLOGO"] = "1";

        _incoming.Enqueue("> dotnet build ExpenseAccounting.Core.csproj --artifacts-path %TEMP%\\BuildQuest\\artifacts");
        try
        {
            _process = new Process { StartInfo = psi, EnableRaisingEvents = true };
            _process.OutputDataReceived += (_, e) => { if (e.Data is not null) _incoming.Enqueue(e.Data); };
            _process.ErrorDataReceived += (_, e) => { if (e.Data is not null) _incoming.Enqueue(e.Data); };
            _process.Start();
            _process.BeginOutputReadLine();
            _process.BeginErrorReadLine();
            _clock.Restart();
            _state = State.Running;
            Game.Sfx.Play(Sound.Confirm);
        }
        catch (Exception ex)
        {
            _incoming.Enqueue("dotnet を起動できませんでした: " + ex.Message);
            _state = State.Failed;
        }
    }

    public override void Update(double dt)
    {
        base.Update(dt);
        while (_incoming.TryDequeue(out var line)) _log.Add(line);
        if (_state == State.Running && _process is { HasExited: true })
        {
            _process.WaitForExit();
            while (_incoming.TryDequeue(out var line)) _log.Add(line);
            _clock.Stop();
            var ok = _process.ExitCode == 0;
            _process.Dispose();
            _process = null;
            _state = ok ? State.Succeeded : State.Failed;
            if (ok) ReadIl();
            Game.Sfx.Play(ok ? Sound.Clear : Sound.Wrong);
        }
    }

    private void ReadIl()
    {
        try
        {
            _dll = Directory.EnumerateFiles(Path.Combine(ArtifactsPath, "bin"), "ExpenseAccounting.Core.dll", SearchOption.AllDirectories)
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .FirstOrDefault();
            if (_dll is not null) _il = IlReader.Disassemble(_dll, "ExpenseAccounting.Core.Services.PasswordHasher", "Verify");
        }
        catch (Exception ex)
        {
            _il = ["IL を読めませんでした: " + ex.Message];
        }
    }

    public override void Draw(PixelCanvas c)
    {
        c.Clear(Navy);
        Ui.Hud(c, "本物のビルドを見る", _state switch
        {
            State.Running => $"ビルド中 {_clock.Elapsed.TotalSeconds:0.0} 秒",
            State.Succeeded => $"成功 {_clock.Elapsed.TotalSeconds:0.0} 秒",
            State.Failed => "失敗",
            State.Unavailable => "題材フォルダなし",
            _ => "待機中",
        }, _state == State.Failed ? Red : Green);

        if (_showIl && _il.Count > 0)
        {
            c.AppWindow(6, 18, 372, 128, "本物のビルドでできた Core.dll の IL (PasswordHasher.Verify)", Lavender, Black);
            for (var i = 0; i < _il.Count && i < 11; i++) c.Text(_il[i], 12, 33 + i * 10, Sky, FontSize.Small);
        }
        else
        {
            c.AppWindow(6, 18, 290, 128, "ターミナル", Slate, Black);
            var first = Math.Max(0, _log.Count - 11);
            for (var i = first; i < _log.Count; i++)
            {
                var ln = _log[i];
                var col = ln.Contains(" -> ") ? Green : ln.Contains("エラー") || ln.Contains("error") ? (ln.Contains(" 0 ") ? Silver : Red) : ln.StartsWith(">") ? White : Silver;
                if (ln.Contains("成功")) col = Yellow;
                c.Text(PixelCanvas.Ellipsis(ln.Replace(Path.GetTempPath(), "%TEMP%\\"), 280, FontSize.Small), 11, 33 + (i - first) * 10, col, FontSize.Small);
            }
            if (_state == State.Running && (int)(Time * 3) % 2 == 0) c.Fill(11, 33 + Math.Min(10, _log.Count - first) * 10, 5, 9, Silver);
        }

        // 右側: ロボットが働く
        if (!_showIl)
        {
            var working = _state == State.Running;
            c.Sprite("robot", 314, 56 + (working ? (int)(Math.Sin(Time * 12) * 2) : 0), 3);
            c.LabelCenter("MSBuild", 332, 44, Black, Silver);
            if (working)
            {
                c.Sprite("gear", 306, 108, 2, (int)(Time * 8) % 2 == 0);
                c.Sprite("gear", 340, 112, 1, (int)(Time * 8) % 2 == 1, "59");
            }
            if (_state == State.Succeeded) c.Sprite("star", 340, 40, 2);
        }

        var msg = _state switch
        {
            State.Unavailable => "題材の expense-accounting-system が見つからんので、本物のビルドはできん。環境変数 BUILDQUEST_SOURCE でフォルダを教えてくれ。",
            State.Ready => "Enter で、この PC の dotnet が ExpenseAccounting.Core を本当にビルドする。出力は一時フォルダに置くので、題材のフォルダは汚さんぞ。",
            State.Running => "MSBuild が restore → コンパイル → DLL 書き出しを進めておる。ステージ 2〜3 で見た流れそのものじゃ。",
            State.Succeeded => _showIl
                ? "いま作ったばかりの DLL から読んだ IL じゃ。ステージ 3 で見たものと同じ命令が並んでおる。Tab で戻る。"
                : "ビルド成功! Tab で、できたての DLL の IL を見られる。Enter でもう一度。2 回目は増分ビルドで速いはずじゃ。",
            _ => "ビルドに失敗した。ターミナルのエラーを確かめてくれ (.NET 10 SDK が必要じゃ)。Enter でもう一度。",
        };
        Ui.Dialog(c, "ハカセ", msg, 999, Time, false);
    }

    public override void Key(Keys key)
    {
        switch (key)
        {
            case Keys.Enter:
            case Keys.Space:
                if (_state != State.Running) Start();
                break;
            case Keys.Tab:
                if (_il.Count > 0) _showIl = !_showIl;
                break;
            case Keys.Escape:
                Game.Go(new TitleScene(Game));
                break;
        }
    }

    public override void Click(int x, int y, MouseButtons button)
    {
        if (_state == State.Succeeded && _il.Count > 0 && button == MouseButtons.Right) _showIl = !_showIl;
        else Key(Keys.Enter);
    }

    public override void Leave()
    {
        try
        {
            if (_process is { HasExited: false }) _process.Kill(entireProcessTree: true);
        }
        catch
        {
            /* 終了済みなら何もしない */
        }
    }
}
