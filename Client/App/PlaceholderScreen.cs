using Godot;
using Runepawn.Client.App.Diagnostics;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.App;

/// <summary>
/// Shown instead of a screen whose module does not exist yet or failed to start.
/// Debug builds also list all screens, so every module can be reached before the others are ready.
/// </summary>
internal sealed partial class PlaceholderScreen : Control
{
    private readonly ScreenId _screen;
    private readonly IScreenNavigator _navigator;
    private readonly string? _error;

    public PlaceholderScreen(ScreenId screen, IScreenNavigator navigator, string? error = null) =>
        (_screen, _navigator, _error) = (screen, navigator, error);

    public override void _Ready()
    {
        var column = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        column.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, margin: 80);
        column.AddThemeConstantOverride("separation", 28);
        AddChild(column);

        column.AddChild(new Label
        {
            Text = _screen.ToString(),
            AutoTranslateMode = AutoTranslateModeEnum.Disabled,
            ThemeTypeVariation = ThemeVariations.TitleLabel,
            HorizontalAlignment = HorizontalAlignment.Center,
        });
        column.AddChild(new Label
        {
            Text = _error is null ? "app.placeholder.missing" : "app.placeholder.failed",
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        });

        if (!OS.IsDebugBuild())
        {
            if (_screen != ScreenId.Home) AddButton(column, "app.placeholder.home", () => _navigator.Show(ScreenId.Home));
            return;
        }

        if (_error is not null)
            column.AddChild(new Label
            {
                Text = _error,
                AutoTranslateMode = AutoTranslateModeEnum.Disabled,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
            });

        foreach (var screen in Enum.GetValues<ScreenId>().Where(s => s != _screen))
            AddButton(column, screen.ToString(), () => _navigator.Show(screen));
        AddButton(column, "app.probe.title", () => AddChild(new ConnectionProbeView()), ThemeVariations.PrimaryButton);
    }

    private static void AddButton(Container parent, string text, Action pressed, string variation = "")
    {
        var button = new Button { Text = text, ThemeTypeVariation = variation };
        button.Pressed += pressed;
        parent.AddChild(button);
    }
}
