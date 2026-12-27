using Godot;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.Menu;

/// <summary>Shown to a new player, after logging out and when the session expires. The MVP only has guest accounts.</summary>
internal sealed partial class LoginScreen : Control, IScreen
{
    private readonly CancellationTokenSource _closed = new();
    private GameEntry _entry = null!;
    private IScreenNavigator _navigator = null!;
    private MenuAudio _audio = null!;
    private Button _guest = null!;
    private Label _error = null!;
    private Label _note = null!;

    public void Initialize(IServiceProvider services)
    {
        _entry = services.GetRequiredService<GameEntry>();
        _navigator = services.GetRequiredService<IScreenNavigator>();
        _audio = services.GetRequiredService<MenuAudio>();
    }

    public override void _EnterTree() => AddChild(new ButtonSound(this));

    public override void _Ready()
    {
        _guest = GetNode<Button>("%Guest");
        _error = GetNode<Label>("%Error");
        _note = GetNode<Label>("%Note");
        _guest.Pressed += () => ScreenTask.Run(LoginAsync());
        _audio.PlayMusic(this);
    }

    public override void _ExitTree() => _closed.Cancel();

    /// <summary>The error takes the place of the note, so the button stays where it is.</summary>
    private void ShowError(string key)
    {
        _error.Text = key;
        _error.Visible = key != "";
        _note.Visible = key == "";
    }

    private async Task LoginAsync()
    {
        _guest.Disabled = true;
        _guest.Text = "menu.login.busy";
        ShowError("");

        var result = await _entry.LoginAsync((_, _) => { }, _closed.Token);
        if (_closed.IsCancellationRequested) return;

        if (result.Error is { } error)
        {
            ShowError($"error.{error.Code}");
            _guest.Text = "menu.login.guest";
            _guest.Disabled = false;
            return;
        }

        if (result.Next == ScreenId.Match) _audio.StopMusic();
        _navigator.Show(result.Next);
    }
}
