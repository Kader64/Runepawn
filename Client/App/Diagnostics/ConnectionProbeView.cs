using Godot;

namespace Runepawn.Client.App.Diagnostics;

/// <summary>Debug panel for the first test on a phone: type the server address and see which step fails.</summary>
internal sealed partial class ConnectionProbeView : PanelContainer
{
    private readonly LineEdit _address = new() { VirtualKeyboardType = LineEdit.VirtualKeyboardTypeEnum.Url };
    private readonly Button _run = new() { Text = "app.probe.run", ThemeTypeVariation = "PrimaryButton" };
    private readonly VBoxContainer _results = new();

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 28);
        AddChild(column);

        column.AddChild(new Label { Text = "app.probe.title", ThemeTypeVariation = "TitleLabel" });
        column.AddChild(new Label { Text = "app.probe.address" });
        _address.Text = ServerAddress.Read().ToString();
        column.AddChild(_address);
        column.AddChild(new Label { Text = "app.probe.restart", AutowrapMode = TextServer.AutowrapMode.WordSmart });
        column.AddChild(_run);
        _results.SizeFlagsVertical = SizeFlags.ExpandFill;
        column.AddChild(_results);

        var close = new Button { Text = "app.probe.close" };
        close.Pressed += QueueFree;
        column.AddChild(close);

        _run.Pressed += () => _ = RunAsync();
    }

    public async Task RunAsync()
    {
        foreach (var child in _results.GetChildren()) child.QueueFree();
        if (!ServerAddress.TryParse(_address.Text, out var server))
        {
            AddResult(Tr("app.probe.bad_address"), "ErrorLabel");
            return;
        }

        ServerAddress.Save(server);
        _run.Disabled = true;
        await foreach (var result in ConnectionProbe.RunAsync(server))
        {
            GD.Print($"probe {result.Step} {(result.Passed ? "ok" : "failed")}: {result.Detail}");
            if (!IsInstanceValid(this)) return;
            AddResult($"{Tr(result.Passed ? "app.probe.ok" : "app.probe.failed")} · {result.Step}: {result.Detail}",
                result.Passed ? "SuccessLabel" : "ErrorLabel");
        }
        _run.Disabled = false;
    }

    private void AddResult(string text, string variation) => _results.AddChild(new Label
    {
        Text = text,
        AutoTranslateMode = AutoTranslateModeEnum.Disabled,
        ThemeTypeVariation = variation,
        AutowrapMode = TextServer.AutowrapMode.WordSmart,
    });
}
