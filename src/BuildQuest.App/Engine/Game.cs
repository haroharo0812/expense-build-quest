using BuildQuest.Core.Facts;
using BuildQuest.Core.Game;
using BuildQuest.Core.Sim;

namespace BuildQuest.App.Engine;

/// <summary>画面 1 枚分 (タイトル・マップ・ステージ・クイズ…)。</summary>
public abstract class Scene
{
    protected Scene(Game game) => Game = game;

    protected Game Game { get; }

    /// <summary>この画面に来てからの経過秒。</summary>
    public double Time { get; set; }

    public virtual void Update(double dt) => Time += dt;

    public abstract void Draw(PixelCanvas c);

    public virtual void Key(Keys key)
    {
    }

    /// <summary>クリック位置はキャンバス座標 (384×216)。</summary>
    public virtual void Click(int x, int y, MouseButtons button)
    {
    }

    public virtual void Leave()
    {
    }
}

/// <summary>ゲーム全体で共有するもの。</summary>
public sealed class Game : IDisposable
{
    public ProjectFacts Facts { get; }
    public GameProgress Progress { get; }
    public string ProgressPath { get; }
    public Sfx Sfx { get; }

    /// <summary>実行時に測った値 (台詞の {pbkdf2ms} など)。</summary>
    public Dictionary<string, string> Measured { get; } = [];

    public byte[] DemoSalt { get; }
    public byte[] DemoKey { get; private set; } = [];

    public Scene Current { get; private set; }
    private Scene? _next;

    /// <summary>画面切替のフェード (0→1 で暗転、1→0 で明転)。</summary>
    public double Fade { get; private set; }
    private int _fadeDir;

    /// <summary>自動撮影中は音を鳴らさず、時間の進みを外から決める。</summary>
    public bool Headless { get; init; }

    public event Action? ExitRequested;

    public Game(ProjectFacts facts, GameProgress progress, string progressPath, bool headless = false)
    {
        Facts = facts;
        Progress = progress;
        ProgressPath = progressPath;
        Headless = headless;
        Sfx = new Sfx { Muted = progress.Muted || headless };

        // ログインのステージで見せる PBKDF2 を、このPCで実際に計算して時間を測る
        DemoSalt = [0x3A, 0x91, 0x0C, 0xE7, 0x55, 0x2B, 0xD4, 0x18, 0x6F, 0xA0, 0x47, 0xC9, 0x0E, 0x83, 0xB2, 0x7D];
        var (key, ms) = BusinessSim.MeasurePbkdf2("Kikan#2026", DemoSalt);
        DemoKey = key;
        Measured["pbkdf2ms"] = Math.Max(1, Math.Round(ms)).ToString("N0");

        Current = new Scenes.TitleScene(this);
    }

    public void Go(Scene next, bool fade = true)
    {
        if (!fade || Headless)
        {
            Current.Leave();
            Current = next;
            return;
        }
        _next = next;
        _fadeDir = 1;
    }

    public void Update(double dt)
    {
        if (_fadeDir != 0)
        {
            Fade += _fadeDir * dt * 4;
            if (_fadeDir > 0 && Fade >= 1)
            {
                Fade = 1;
                Current.Leave();
                Current = _next!;
                _next = null;
                _fadeDir = -1;
            }
            else if (_fadeDir < 0 && Fade <= 0)
            {
                Fade = 0;
                _fadeDir = 0;
            }
        }
        Current.Update(dt);
    }

    public bool Fading => _fadeDir != 0;

    public void Draw(PixelCanvas c)
    {
        Current.Draw(c);
        if (Fade > 0)
        {
            // ドット絵らしく、黒の網点を段階的に重ねて暗くする
            c.Dither(0, 0, PixelCanvas.W, PixelCanvas.H, 0, (int)Math.Ceiling(Fade * 4));
        }
    }

    public void ToggleMute()
    {
        Progress.Muted = !Progress.Muted;
        Sfx.Muted = Progress.Muted || Headless;
        Save();
    }

    public void Save()
    {
        if (!Headless) Progress.Save(ProgressPath);
    }

    public void Exit() => ExitRequested?.Invoke();

    public void Dispose() => Sfx.Dispose();
}
