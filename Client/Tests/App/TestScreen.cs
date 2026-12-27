using Godot;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.Tests.App;

/// <summary>Shows Match as soon as it is ready, the way a loading screen moves on by itself.</summary>
internal sealed partial class TestScreen : Control, IScreen, IBackButtonHandler
{
    public bool HandlesBackButton { get; set; }
    public int BackButtonPresses { get; private set; }
    public IScreenNavigator? Navigator { get; private set; }
    public bool InitializedBeforeTree { get; private set; }

    public void Initialize(IServiceProvider services)
    {
        InitializedBeforeTree = !IsInsideTree();
        Navigator = services.GetRequiredService<IScreenNavigator>();
    }

    public bool HandleBackButton()
    {
        BackButtonPresses++;
        return HandlesBackButton;
    }

    public override void _Ready()
    {
        if (Navigator!.Current == ScreenId.Loading) Navigator.Show(ScreenId.Match);
    }
}
