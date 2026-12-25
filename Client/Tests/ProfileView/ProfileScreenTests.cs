using Godot;
using Runepawn.Client.App;
using Runepawn.Client.ProfileView;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.Tests.ProfileView;

internal sealed partial class ProfileScreenTests : EngineTestCase
{
    private readonly FakeServer _server = new();
    private readonly ClientEventBus _events = new(e => GD.PushError(e.ToString()));
    private ProfileScreen _screen = null!;

    [EngineTest]
    public async Task Shows_the_matches_of_the_chosen_mode()
    {
        await OpenAsync();
        Equal("20", Find<Label>("played/Number").Text);
        Check(Has("Places"), "Places are shown for four players.");
        Equal(FakeServer.Played.Recent.Count, Find<Control>("Rows").GetChildCount());

        Press("Duel1v1");
        Equal("31", Find<Label>("played/Number").Text);
        Check(!Has("Places"), "Two players have no list of places.");
    }

    [EngineTest]
    public async Task New_player_sees_empty_places()
    {
        _server.Statistics = FakeServer.None;
        await OpenAsync();

        Check(Has("NoMatches"), "The list must say that there are no matches yet.");
        Check(!Find<Control>("BestPawn").GetChildren().OfType<CharacterCard>().Any(), "There is no best pawn yet.");
    }

    [EngineTest]
    public async Task Name_is_changed_in_the_window()
    {
        await OpenAsync();
        Press("ChangeName");
        _server.Refusal = new(ErrorCode.InvalidName);
        Find<LineEdit>("Input").Text = "a!";
        Press("Save");
        Check(Window.Visible && Find<Label>("Error").Visible, "A refusal must say why.");

        _server.Refusal = null;
        Find<LineEdit>("Input").Text = " Raven ";
        Press("Save");
        Check(!Window.Visible, "The window must close.");
        Equal("Raven", Find<Label>("PlayerName").Text);

        Press("ChangeName");
        Check(!Find<LineEdit>("Input").Visible, "The next change has to wait.");
        Check(_screen.HandleBackButton() && !Window.Visible, "Back must close the window.");
    }

    private NameWindow Window => _screen.GetNode<NameWindow>("NameWindow");

    private async Task OpenAsync()
    {
        _screen = ProfileHarness.Create(_server, _events);
        AddChild(_screen);
        _screen.Size = new Vector2(1080, 1920);
        await NextFrameAsync();
    }

    private bool Has(string name) => _screen.FindChild(name, owned: false) is not null;

    private T Find<T>(string path) where T : Node
    {
        var names = path.Split('/', 2);
        var node = _screen.FindChild(names[0], owned: false);
        return (T)(names.Length == 1 ? node : node.GetNode(names[1]));
    }

    private void Press(string name) => Find<Button>(name).EmitSignal(BaseButton.SignalName.Pressed);
}
