using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.App;

/// <summary>Creates screens from registered scenes and keeps exactly one of them in <paramref name="host"/>.</summary>
/// <param name="fade">Covers the change of screens. Without it the new screen is there at the end of the frame.</param>
internal sealed class ScreenNavigator(
    Control host,
    IReadOnlyDictionary<ScreenId, string> scenes,
    Func<IServiceProvider> services,
    ScreenFade? fade = null) : IScreenNavigator
{
    private Node? _shown;
    private bool _swapQueued;

    public ScreenId Current { get; private set; } = ScreenId.Loading;

    /// <summary>
    /// The swap never happens at once, so a screen may call this from its own handlers or <c>_Ready</c>.
    /// When called several times before it, the last screen wins.
    /// </summary>
    public void Show(ScreenId screen)
    {
        if (screen == Current && (_shown is not null || _swapQueued)) return;
        Current = screen;
        if (_swapQueued) return;
        _swapQueued = true;
        Callable.From(() =>
        {
            if (fade is null) Swap();
            else fade.Change(Swap);
        }).CallDeferred();
    }

    public void MountTab(ScreenId screen, string containerNodePath)
    {
        var container = host.GetNodeOrNull(containerNodePath)
            ?? throw new ArgumentException($"There is no node {containerNodePath} in the scene tree.", nameof(containerNodePath));

        var name = "Tab" + screen;
        if (container.HasNode(name)) return;

        var tab = Create(screen);
        tab.Name = name;
        container.AddChild(tab);
    }

    /// <summary>
    /// Offers the Android back button to the current screen, not to its tabs. Returns <c>false</c> when App
    /// should do its default action.
    /// </summary>
    public bool HandleBackButton()
    {
        // The old screen is leaving and the new one does not exist yet, so this press belongs to neither.
        if (_swapQueued) return true;
        return _shown is IBackButtonHandler handler && handler.HandleBackButton();
    }

    private void Swap()
    {
        _swapQueued = false;
        if (_shown is not null)
        {
            host.RemoveChild(_shown);
            _shown.QueueFree();
        }

        _shown = Create(Current);
        host.AddChild(_shown);
    }

    private Node Create(ScreenId screen)
    {
        var node = Load(screen);
        if (node is Control control) control.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        return node;
    }

    private Node Load(ScreenId screen)
    {
        if (!scenes.TryGetValue(screen, out var path)) return new PlaceholderScreen(screen, this);

        var node = GD.Load<PackedScene>(path)?.Instantiate();
        try
        {
            if (node is not IScreen instance)
                throw new InvalidOperationException($"The root node of {path} does not implement {nameof(IScreen)}.");
            instance.Initialize(services());
            return node;
        }
        catch (Exception exception)
        {
            // One broken screen must not take the whole app down.
            GD.PushError($"Screen {screen} failed to start: {exception}");
            node?.Free();
            return new PlaceholderScreen(screen, this, exception.Message);
        }
    }
}
