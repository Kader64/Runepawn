using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Identity;
using Error = Runepawn.Contracts.Common.Error;

namespace Runepawn.Client.ProfileView;

/// <summary>Asks for a new name. While the player has to wait for the next change, it only says how long.</summary>
internal sealed partial class NameWindow : InputWindow
{
    private ProfileTexts _texts = null!;
    private Func<string, Task<Error?>> _save = null!;
    private Label _note = null!;
    private Label _error = null!;
    private Button _button = null!;
    private string _current = "";
    private bool _isBusy;

    protected override string TitleKey => "profile.name.title";

    /// <param name="save">Returns why the name was refused, or <c>null</c>.</param>
    public void Setup(ProfileTexts texts, Func<string, Task<Error?>> save) => (_texts, _save) = (texts, save);

    protected override void Fill()
    {
        Input.MaxLength = ChangeNameRequest.MaxLength;
        Input.TextSubmitted += _ => Save();
        Rows.AddChild(Input);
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
        Input.Text = current;
        _error.Visible = false;
        Show(blockedFor);
        Open();
    }

    private void Show(TimeSpan blockedFor)
    {
        var isBlocked = blockedFor > TimeSpan.Zero;
        Input.Visible = _button.GetParent<Control>().Visible = !isBlocked;
        _note.Text = isBlocked ? _texts.NameBlocked(blockedFor) : _texts.NameRules;
    }

    private async void Save()
    {
        if (_isBusy) return;
        var name = Input.Text.Trim();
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
}
