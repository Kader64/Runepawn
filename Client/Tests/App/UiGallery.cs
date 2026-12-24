using Godot;

namespace Runepawn.Client.Tests.App;

/// <summary>
/// Shows every variation of the shared theme and every interface graphic.
/// <c>godot --path Client res://Tests/App/ui_gallery.tscn -- --screenshot=/path/gallery.png</c> saves a picture and quits.
/// </summary>
internal sealed partial class UiGallery : Control
{
    private const string Folder = "res://Assets/Ui/";

    private static readonly (string Variation, Vector2 Size)[] Buttons =
    [
        ("", new(300, 130)), ("PrimaryButton", new(300, 150)), ("PrimaryLargeButton", new(560, 250)), ("CloseButton", new(130, 130)),
        ("FilterButton", new(240, 112)), ("ChoiceButton", new(400, 172)), ("TabButton", new(300, 240)), ("PawnCard", new(300, 400)), ("PawnCardChosen", new(300, 400)),
        ("MatchCard", new(196, 280)), ("MatchCardReady", new(196, 280)), ("CommanderCardReady", new(196, 280)),
    ];

    private static readonly (string Variation, Vector2 Size)[] Panels =
    [
        ("CardPanel", new(400, 200)), ("PlaquePanel", new(500, 196)), ("SheetPanel", new(400, 300)), ("WindowPanel", new(400, 300)),
        ("InfoPanel", new(400, 220)), ("EnemyPanel", new(500, 140)), ("OwnPanel", new(500, 140)), ("GreenPanel", new(500, 140)), ("YellowPanel", new(500, 140)), ("AvatarPanel", new(114, 114)), ("EnemyAvatarPanel", new(114, 114)), ("BlueAvatarPanel", new(114, 114)), ("RedAvatarPanel", new(114, 114)), ("GreenAvatarPanel", new(114, 114)), ("PlayerPanel", new(400, 132)),
        ("ControlsPanel", new(600, 300)), ("TabBarPanel", new(300, 260)), ("CaseTrayPanel", new(400, 300)),
        ("CaseFeltPanel", new(400, 260)), ("CaseSlotChosenPanel", new(220, 260)), ("NamePlatePanel", new(214, 72)), ("NamePlateEmptyPanel", new(214, 72)), ("PricePanel", new(240, 88)), ("PriceOffPanel", new(240, 88)), ("StatusPanel", new(240, 88)), ("CrownsPanel", new(328, 88)), ("RoundPanel", new(328, 72)), ("RoundDoublePanel", new(328, 72)), ("RoundEndingPanel", new(328, 72)), ("RoundLastPanel", new(328, 72)), ("RunesPanel", new(328, 88)), ("TopBarPanel", new(600, 244)), ("SetRibbonPanel", new(600, 128)), ("SetRibbonTrimPanel", new(600, 128)),
    ];

    private static readonly string[] Labels =
        ["TitleLabel", "HeadingLabel", "SubheadingLabel", "", "AccentLabel", "NoteLabel", "NamePlateLabel", "PriceLabel", "BalanceLabel", "SuccessLabel", "ErrorLabel"];

    public override void _Ready()
    {
        GetWindow().ContentScaleSize = new Vector2I(2600, 3900);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(new ColorRect { Color = new Color("5a4a80") });
        GetChild<Control>(0).SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var flow = new HFlowContainer();
        flow.AddThemeConstantOverride("h_separation", 20);
        flow.AddThemeConstantOverride("v_separation", 20);
        AddChild(flow);
        flow.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        foreach (var (variation, size) in Buttons)
        {
            foreach (var (pressed, disabled) in new[] { (false, false), (true, false), (false, true) })
            {
                flow.AddChild(new Button
                {
                    Text = "Play", ThemeTypeVariation = variation, CustomMinimumSize = size, SizeFlagsVertical = SizeFlags.ShrinkBegin, ToggleMode = true, ButtonPressed = pressed, Disabled = disabled,
                });
            }
        }
        foreach (var (variation, size) in Panels)
        {
            var panel = new PanelContainer { ThemeTypeVariation = variation, CustomMinimumSize = size, SizeFlagsVertical = SizeFlags.ShrinkBegin };
            panel.AddChild(new Label { Text = variation.Replace("Panel", ""), ThemeTypeVariation = "NoteLabel", ClipText = true });
            flow.AddChild(panel);
        }
        foreach (var variation in Labels) flow.AddChild(new Label { Text = "Wizard " + variation.Replace("Label", ""), ThemeTypeVariation = variation });
        flow.AddChild(new ProgressBar { Value = 70, ShowPercentage = false, CustomMinimumSize = new Vector2(500, 60) });
        flow.AddChild(new HSlider { Value = 40, CustomMinimumSize = new Vector2(500, 100) });

        foreach (var file in DirAccess.GetFilesAt(Folder).Where(file => file.EndsWith(".import")).Select(file => file.Replace(".import", "")))
        {
            if (!file.StartsWith("icon_") && !file.StartsWith("background_") && !IsPicture(file)) continue;
            flow.AddChild(new TextureRect
            {
                Texture = GD.Load<Texture2D>(Folder + file), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                CustomMinimumSize = file.StartsWith("background_") ? new Vector2(270, 600) : file.StartsWith("icon_") ? new Vector2(100, 100) : new Vector2(500, 300),
            });
        }
        SaveAndQuit();
    }

    private static bool IsPicture(string file) =>
        file.EndsWith(".png") || file is "logo.svg" or "ornament.svg" or "gift.svg" or "shop_wall.svg" or "shop_windows.svg" or "commander_portrait.svg" or "commander_portrait_front.svg" or "case_runes.svg" or "card_slot.svg";

    private async void SaveAndQuit()
    {
        const string option = "--screenshot=";
        if (OS.GetCmdlineUserArgs().FirstOrDefault(arg => arg.StartsWith(option)) is not { } path) return;
        await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
        GetViewport().GetTexture().GetImage().SavePng(path[option.Length..]);
        GetTree().Quit();
    }
}
