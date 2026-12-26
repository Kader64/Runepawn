using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Matchmaking;
using Error = Runepawn.Contracts.Common.Error;

namespace Runepawn.Client.Menu;

/// <summary>Opens a room for a match with friends, or joins one with its code.</summary>
internal sealed partial class FriendsWindow : InputWindow
{
    private const float PasteWidth = 240;

    private Label _error = null!;
    private Func<Task<Error?>> _create = null!;
    private Func<string, Task<Error?>> _join = null!;
    private bool _isBusy;

    protected override string TitleKey => "menu.mode.friends";

    /// <param name="create">Returns why it was refused, or <c>null</c>.</param>
    /// <param name="join">The same, with a code of the right length.</param>
    public void Setup(Func<Task<Error?>> create, Func<string, Task<Error?>> join) => (_create, _join) = (create, join);

    public new void Open()
    {
        Input.Text = "";
        _error.Visible = false;
        base.Open();
    }

    protected override void Fill()
    {
        AddMainButton("CreateRoom", "menu.friends.create", () => Run(_create));
        AddText("menu.friends.join_info", ThemeVariations.NoteLabel, TextSize.Text);

        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", Spacing.Parts);
        Rows.AddChild(row);
        Input.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        Input.PlaceholderText = "ABC234";
        Input.TextChanged += OnTyped;
        Input.TextSubmitted += _ => Join();
        row.AddChild(Input);
        var paste = new TouchButton { Name = "Paste", Text = "menu.friends.paste", CustomMinimumSize = new Vector2(PasteWidth, 0), FocusMode = Control.FocusModeEnum.None };
        paste.Pressed += () => ShowCode(RoomCode.Find(DisplayServer.ClipboardGet()));
        row.AddChild(paste);

        _error = AddText("", ThemeVariations.ErrorLabel, TextSize.Text);
        _error.Name = "Error";
        AddSecondButton("JoinRoom", "menu.friends.join", Join);
    }

    private void OnTyped(string text)
    {
        _error.Visible = false;
        ShowCode(RoomCode.Clean(text));
    }

    private void ShowCode(string code)
    {
        if (Input.Text == code) return;
        Input.Text = code;
        Input.CaretColumn = code.Length;
    }

    private void Join()
    {
        var code = Input.Text;
        if (code.Length < JoinRoomRequest.CodeLength) ShowError("menu.friends.code_length");
        else Run(() => _join(code));
    }

    private async void Run(Func<Task<Error?>> call)
    {
        if (_isBusy) return;
        _isBusy = true;
        _error.Visible = false;
        var error = await call();
        _isBusy = false;
        if (!IsInsideTree() || !Visible) return;
        if (error is null) Close();
        else ShowError("error." + error.Code);
    }

    private void ShowError(string key) => (_error.Text, _error.Visible) = (key, true);
}
