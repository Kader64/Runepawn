using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Menu;

/// <summary>One of the four places of a room: a player, a bot, or a free place.</summary>
internal sealed partial class RoomRow : Panel
{
    /// <summary>The face of a framed block starts this much below its top and ends this much above its bottom.</summary>
    public const float FaceTop = 14, FaceBottom = 22;
    private const float PictureSide = 112, ButtonWidth = 312, ButtonHeight = 112;

    /// <summary>How much larger and brighter the player gets on becoming ready.</summary>
    private const float ReadyScale = 1.12f, ReadyShine = 0.6f;

    private readonly HBoxContainer _row = null!;
    private readonly Motion _motion = new();
    private Avatar? _picture;
    private Control? _texts, _state;

    public RoomRow()
    {
    }

    /// <param name="isFree">Nobody has the place.</param>
    public RoomRow(string name, bool isFree)
    {
        (Name, MouseFilter, SizeFlagsVertical) = (name, MouseFilterEnum.Ignore, SizeFlags.ExpandFill);
        ThemeTypeVariation = isFree ? ThemeVariations.QuietBlockPanel : ThemeVariations.BlockPanel;
        _row = Content(this);
        AddChild(_motion);
    }

    /// <summary>A row on the face of the block, with everything in the middle of its height.</summary>
    private static HBoxContainer Content(Control block)
    {
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", Spacing.Parts);
        block.AddChild(row);
        row.SetAnchorsPreset(LayoutPreset.FullRect);
        (row.OffsetLeft, row.OffsetTop, row.OffsetRight, row.OffsetBottom) = (Spacing.Loose, FaceTop, -Spacing.Loose, -FaceBottom);
        return row;
    }

    /// <param name="frame">One of the avatar panels in <see cref="ThemeVariations"/>.</param>
    /// <param name="look">Of the line with the state.</param>
    public void AddPlayer(string name, string frame, string stateKey, string look, bool isBot = false)
    {
        var picture = new Avatar { CustomMinimumSize = Vector2.One * PictureSide, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        _row.AddChild(picture);
        picture.Show(name, isBot, frame);

        var texts = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        texts.AddThemeConstantOverride("separation", -Spacing.Small);
        var label = Look.Plain(name, ThemeVariations.SubheadingLabel, default, TextSize.Subheading);
        label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        texts.AddChild(label);
        var state = Look.Line(stateKey, look, default, TextSize.Note, HorizontalAlignment.Left);
        state.Name = "State";
        texts.AddChild(state);
        _row.AddChild(texts);
        (_picture, _texts, _state) = (picture, texts, state);
    }

    /// <summary>The player or the bot has just taken the place.</summary>
    public void Arrive()
    {
        if (_picture is null || _texts is null) return;
        _motion.Play(Motion.PageSeconds, t =>
        {
            Motion.Arrive(_picture, t);
            Motion.Fade(_texts, t);
        });
    }

    /// <summary>The player has just become ready.</summary>
    public void Cheer()
    {
        if (_picture is null || _state is null) return;
        _motion.Play(Motion.PulseSeconds, t =>
        {
            var strength = Motion.Bump(t);
            var light = 1 + ReadyShine * strength;
            _picture.Modulate = new Color(light, light, light);
            Motion.Shift(_picture, Vector2.Zero, 1 + (ReadyScale - 1) * strength);
            Motion.Shift(_state, Vector2.Zero, 1 + (ReadyScale - 1) * strength, new Vector2(0, _state.Size.Y / 2));
        });
    }

    public void AddFree()
    {
        var text = Look.Line("menu.room.free", ThemeVariations.NoteLabel, default, TextSize.Text, HorizontalAlignment.Left);
        text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        text.SizeFlagsVertical = SizeFlags.Fill;
        _row.AddChild(text);
    }

    public void AddButton(string name, string textKey, Action onPressed) =>
        Add(new TouchButton { Name = name, Text = textKey, CustomMinimumSize = new Vector2(ButtonWidth, ButtonHeight) }, onPressed);

    /// <summary>Takes the player or the bot out of the room.</summary>
    public void AddCross(string name, Action onPressed)
    {
        var button = new TouchButton { Name = name, CustomMinimumSize = Vector2.One * ButtonHeight };
        Add(button, onPressed);
        var cross = Look.Picture(Look.Ui(UiNames.IconClose), new Rect2((ButtonHeight - 48) / 2, (ButtonHeight - 48) / 2 - 4, 48, 48));
        button.AddChild(cross);
    }

    private void Add(Button button, Action onPressed)
    {
        (button.FocusMode, button.SizeFlagsVertical) = (FocusModeEnum.None, SizeFlags.ShrinkCenter);
        button.Pressed += onPressed;
        _row.AddChild(button);
    }
}
