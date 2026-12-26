using Godot;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.Menu;

/// <summary>The first screen. Logs a returning player in and goes on by itself, or shows the error and a retry button.</summary>
internal sealed partial class LoadingScreen : Control, IScreen
{
    private const float StepSeconds = 0.35f;

    private readonly CancellationTokenSource _closed = new();
    private GameEntry _entry = null!;
    private IScreenNavigator _navigator = null!;
    private MenuAudio _audio = null!;
    private ProgressBar _bar = null!;
    private Label _step = null!;
    private Label _error = null!;
    private Button _retry = null!;
    private Tween? _progress;

    public void Initialize(IServiceProvider services)
    {
        _entry = services.GetRequiredService<GameEntry>();
        _navigator = services.GetRequiredService<IScreenNavigator>();
        _audio = services.GetRequiredService<MenuAudio>();
        // They have to exist before the first break of the connection, before the end of a match that is resumed and before the login.
        services.GetRequiredService<ConnectionStatus>();
        services.GetRequiredService<MatchEarnings>();
        services.GetRequiredService<FriendsRoom>();
    }

    public override void _EnterTree() => AddChild(new ButtonSound(this));

    public override void _Ready()
    {
        _bar = GetNode<ProgressBar>("%Bar");
        _step = GetNode<Label>("%Step");
        _error = GetNode<Label>("%Error");
        _retry = GetNode<Button>("%Retry");
        _retry.Pressed += Start;
        _audio.PlayMusic(this);
        Start();
    }

    public override void _ExitTree() => _closed.Cancel();

    private void Start() => ScreenTask.Run(ResumeAsync());

    private async Task ResumeAsync()
    {
        _error.Visible = _retry.Visible = false;
        _bar.Visible = _step.Visible = true;
        _progress?.Kill();
        _bar.Value = 0;

        var result = await _entry.ResumeAsync(ShowProgress, _closed.Token);
        if (_closed.IsCancellationRequested) return;

        if (result.Error is { } error)
        {
            _error.Text = $"error.{error.Code}";
            _error.Visible = _retry.Visible = true;
            _bar.Visible = _step.Visible = false;
            return;
        }

        // Let the bar reach the end before the screen changes.
        if (_progress?.IsRunning() == true) await ToSignal(_progress, Tween.SignalName.Finished);
        if (_closed.IsCancellationRequested) return;

        if (result.Next == ScreenId.Match) _audio.StopMusic();
        _navigator.Show(result.Next);
    }

    private void ShowProgress(string textKey, float done)
    {
        if (_closed.IsCancellationRequested) return;
        _step.Text = textKey;
        _progress?.Kill();
        _progress = CreateTween();
        _progress.TweenProperty(_bar, "value", done, StepSeconds).SetTrans(Tween.TransitionType.Sine);
    }
}
