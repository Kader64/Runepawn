using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.App.Diagnostics;

/// <param name="Detail">For the developer, not translated.</param>
internal sealed record GameLoginResult(bool Passed, string Detail);

/// <summary>Debug panel for the first test on a phone: type the server address and see which step fails.</summary>
internal sealed partial class ConnectionProbeView : PanelContainer
{
    private readonly LineEdit _address = new() { VirtualKeyboardType = LineEdit.VirtualKeyboardTypeEnum.Url };
    private readonly Button _run = new() { Text = "app.probe.run", ThemeTypeVariation = ThemeVariations.PrimaryButton };
    private readonly VBoxContainer _results = new();

    /// <summary>The address the running game uses. The game's own login can be tested only there.</summary>
    public Uri? GameServer { get; init; }
    public Func<Task<GameLoginResult>>? GameLogin { get; init; }

    /// <summary>The panel was closed. The saved address may have changed.</summary>
    public event Action? Closed;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 28);
        AddChild(column);

        column.AddChild(new Label { Text = "app.probe.title", ThemeTypeVariation = ThemeVariations.TitleLabel });
        column.AddChild(new Label { Text = "app.probe.address" });
        _address.Text = ServerAddress.Read().ToString();
        column.AddChild(_address);
        column.AddChild(new Label { Text = "app.probe.hint", AutowrapMode = TextServer.AutowrapMode.WordSmart });
        column.AddChild(_run);
        _results.SizeFlagsVertical = SizeFlags.ExpandFill;
        column.AddChild(_results);

        var close = new Button { Text = "app.probe.close" };
        close.Pressed += () =>
        {
            QueueFree();
            Closed?.Invoke();
        };
        column.AddChild(close);

        _run.Pressed += () => _ = RunAsync();
    }

    public async Task RunAsync()
    {
        foreach (var child in _results.GetChildren()) child.QueueFree();
        if (!ServerAddress.TryParse(_address.Text, out var server))
        {
            AddResult(Tr("app.probe.bad_address"), ThemeVariations.ErrorLabel);
            return;
        }

        ServerAddress.Save(server);
        _run.Disabled = true;
        await foreach (var result in ConnectionProbe.RunAsync(server))
        {
            GD.Print($"probe {result.Step} {(result.Passed ? "ok" : "failed")}: {result.Detail}");
            if (!IsInstanceValid(this)) return;
            AddStep(result.Step.ToString(), result.Passed, result.Detail);
        }
        if (server == GameServer && GameLogin is not null) await TestGameLoginAsync(GameLogin);
        if (IsInstanceValid(this)) _run.Disabled = false;
    }

    private async Task TestGameLoginAsync(Func<Task<GameLoginResult>> logIn)
    {
        GameLoginResult result;
        try
        {
            result = await logIn();
        }
        catch (Exception exception)
        {
            result = new GameLoginResult(false, $"{exception.GetType().Name}: {exception.Message}");
        }
        GD.Print($"probe game login {(result.Passed ? "ok" : "failed")}: {result.Detail}");
        if (IsInstanceValid(this)) AddStep("GameLogin", result.Passed, result.Detail);
    }

    private void AddStep(string name, bool passed, string detail) => AddResult(
        $"{Tr(passed ? "app.probe.ok" : "app.probe.failed")} · {name}: {detail}", passed ? ThemeVariations.SuccessLabel : ThemeVariations.ErrorLabel);

    private void AddResult(string text, string variation) => _results.AddChild(new Label
    {
        Text = text,
        AutoTranslateMode = AutoTranslateModeEnum.Disabled,
        ThemeTypeVariation = variation,
        AutowrapMode = TextServer.AutowrapMode.WordSmart,
    });
}
