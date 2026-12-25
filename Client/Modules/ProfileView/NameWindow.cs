using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Identity;
using Error = Runepawn.Contracts.Common.Error;

namespace Runepawn.Client.ProfileView;

/// <summary>Asks for a new name. While the player has to wait for the next change, it only says how long.</summary>
internal sealed partial class NameWindow : TitledWindow
{
    private const float InputHeight = 120;

    private readonly LineEdit _input = new()
    {
        Name = "Input", MaxLength = ChangeNameRequest.MaxLength, CustomMinimumSize = new Vector2(0, InputHeight), Alignment = HorizontalAlignment.Center,
        ContextMenuEnabled = false, AutoTranslateMode = AutoTranslateModeEnum.Disabled,
    };
    private readonly Func<Viewport, Rect2> _device;
    private ProfileTexts _texts = null!;
    private Func<string, Task<Error?>> _save = null!;
    private Label _note = null!;
    private Label _error = null!;
    private Button _button = null!;
    private string _current = "";
    private int _keyboard;
    private bool _isBusy;

    public NameWindow()
    {
        _device = SafeArea;
        SafeArea = AboveKeyboard;
    }

    protected override string TitleKey => "profile.name.title";

    /// <param name="save">Returns why the name was refused, or <c>null</c>.</param>
    public void Setup(ProfileTexts texts, Func<string, Task<Error?>> save) => (_texts, _save) = (texts, save);

    protected override void Fill()
    {
        _input.AddThemeFontSizeOverride("font_size", TextSize.Strong);
        _input.TextSubmitted += _ => Save();
        Rows.AddChild(_input);
        _error = AddText("", ThemeVariations.ErrorLabel, TextSize.Text);
        _error.Name = "Error";
        _note = AddText("", ThemeVariations.NoteLabel, TextSize.Text);
        _note.Name = "Note";
        _button = AddMainButton("Save", "profile.name.save", Save);
    }

    /// <param name="blockedFor">Until the name can be changed again.</param>
    public void Open(string current, TimeSpan blockedFor)
    {
        _current = current;
        _input.Text = current;
        _error.Visible = false;
        Show(blockedFor);
        Open();
    }

    public override void Close()
    {
        _input.ReleaseFocus();
        base.Close();
    }

    public override void _Process(double delta)
    {
        if (!Visible) return;
        // The keyboard of the phone slides in after the window is there.
        var keyboard = DisplayServer.VirtualKeyboardGetHeight();
        if (keyboard == _keyboard) return;
        _keyboard = keyboard;
        Fit();
    }

    private void Show(TimeSpan blockedFor)
    {
        var isBlocked = blockedFor > TimeSpan.Zero;
        _input.Visible = _button.GetParent<Control>().Visible = !isBlocked;
        _note.Text = isBlocked ? _texts.NameBlocked(blockedFor) : _texts.NameRules;
    }

    private async void Save()
    {
        if (_isBusy) return;
        var name = _input.Text.Trim();
        if (name == _current)
        {
            Close();
            return;
        }
        _isBusy = true;
        var error = await _save(name);
        _isBusy = false;
        if (!IsInsideTree() || !Visible) return;
        if (error is null)
        {
            Close();
            return;
        }
        _error.Visible = true;
        _error.Text = "error." + error.Code;
        if (error.RetryAfterMs is { } left)
        {
            _error.Visible = false;
            Show(TimeSpan.FromMilliseconds(left));
        }
    }

    private Rect2 AboveKeyboard(Viewport viewport)
    {
        var safe = _device(viewport);
        var window = DisplayServer.WindowGetSize();
        if (_keyboard <= 0 || window.Y <= 0) return safe;
        var screen = viewport.GetVisibleRect();
        var top = screen.End.Y - _keyboard * screen.Size.Y / window.Y;
        return top < safe.End.Y ? new Rect2(safe.Position, new Vector2(safe.Size.X, top - safe.Position.Y)) : safe;
    }
}
