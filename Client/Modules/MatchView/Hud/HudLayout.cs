using Godot;
using Runepawn.Client.Ui;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>Where the parts of <see cref="MatchHud"/> stand on a tall and on a short phone.</summary>
/// <param name="hud">Covers the area that is safe for texts and buttons.</param>
internal sealed class HudLayout(Control hud)
{
    /// <summary>The panel with the cards: the usual one, and the one of short phones.</summary>
    private const int PanelHeight = 432, LowPanelHeight = 384;
    private const int PanelEdge = 40, LowPanelEdge = 24;
    /// <summary>Shorter screens give everything they can to the board.</summary>
    private const int LowScreen = 1860;
    /// <summary>The viewer's banner stands this much over the panel.</summary>
    private const int BannerRaise = Spacing.Parts;
    /// <summary>Height that the board needs to be as wide as the screen of a phone.</summary>
    private const int SmallestBoard = 754;
    /// <summary>The bar with messages may lie on the wall of the board.</summary>
    private const int MessageOverlap = 18;

    public required OpponentRow Opponents { get; init; }
    public required RoundLine Round { get; init; }
    public required MessageBar Messages { get; init; }
    public required Control WholeBoard { get; init; }
    public required Control OpenMenu { get; init; }
    /// <summary>The panel under the cards, from edge to edge.</summary>
    public required Control Controls { get; init; }
    public required Control OwnRow { get; init; }
    public required CardRow Cards { get; init; }
    public required PawnCard Card { get; init; }
    public required EffectSheet Effects { get; init; }
    /// <summary>They cover the whole screen.</summary>
    public required IReadOnlyList<Control> Overlays { get; init; }

    /// <summary>The part of the screen that is free for the board, in viewport pixels.</summary>
    public (float Top, float Bottom) FreeArea
    {
        get
        {
            var bottom = OwnRow.GetGlobalRect().Position.Y - Spacing.Small / 2f;
            // On the shortest screens the board keeps its size, and the messages lie on its wall.
            return (Mathf.Max(Opponents.GetGlobalRect().End.Y, Mathf.Min(Messages.GetGlobalRect().End.Y - MessageOverlap, bottom - SmallestBoard)), bottom);
        }
    }

    /// <summary>
    /// How far the player may move the board up, into the place of the messages. Half of it leaves every tile visible also when the
    /// messages come back.
    /// </summary>
    public float BoardLift => Messages.Size.Y / 2;

    /// <summary>Tall screens get some air around the panels. Short ones give it to the board.</summary>
    public void Arrange()
    {
        var viewport = hud.GetViewportRect().Size;
        var safe = hud.GetGlobalRect();
        var air = Mathf.Clamp((hud.Size.Y - 1920) / 480, 0, 1);
        var isLow = hud.Size.Y < LowScreen;

        // The dark cover hides the whole screen, also behind the camera hole and the gesture bar.
        foreach (var overlay in Overlays)
        {
            overlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            (overlay.OffsetLeft, overlay.OffsetTop) = (-safe.Position.X, -safe.Position.Y);
            (overlay.OffsetRight, overlay.OffsetBottom) = (viewport.X - safe.End.X, viewport.Y - safe.End.Y);
        }

        const float content = Spacing.ScreenContent;
        var top = Mathf.Round(Mathf.Lerp(Spacing.Label, 56, air));
        FromTop(Opponents, 0, content, top, OpponentRow.Height);
        var besideOpponents = top + (OpponentRow.Height - HudStyle.MenuButton.Y) / 2;
        top += OpponentRow.Height + Mathf.Round(Mathf.Lerp(Spacing.Small, Spacing.Parts, air));
        FromTop(Round, -Spacing.ScreenEdge, content + 2 * Spacing.ScreenEdge, top, RoundLine.Height);
        // Its middle is the upper line of the messages.
        top += (RoundLine.Height - MessageBar.LineHeight) / 2;
        var messagesHeight = isLow ? MessageBar.LowHeight : MessageBar.Height;
        Messages.IsLow = isLow;
        FromTop(Messages, -Spacing.ScreenEdge, content + 2 * Spacing.ScreenEdge, top, messagesHeight);
        var onMessages = top + (messagesHeight - HudStyle.MenuButton.Y) / 2;
        FromTop(WholeBoard, 0, HudStyle.MenuButton.X, onMessages, HudStyle.MenuButton.Y);
        FromTop(OpenMenu, content - HudStyle.MenuButton.X, HudStyle.MenuButton.X, Opponents.HasRoomForMenu ? besideOpponents : onMessages, HudStyle.MenuButton.Y);
        KeepMessagesClear();

        // The panel goes to the edge of the screen, also under the part that is not safe for buttons.
        var (height, edge) = isLow ? (LowPanelHeight, LowPanelEdge) : (PanelHeight, PanelEdge);
        Controls.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        (Controls.OffsetLeft, Controls.OffsetRight) = (-safe.Position.X, viewport.X - safe.End.X);
        (Controls.OffsetTop, Controls.OffsetBottom) = (-height, Mathf.Max(0, viewport.Y - safe.End.Y));
        FromBottom(OwnRow, height + BannerRaise + PlayerBanner.OwnHeight, PlayerBanner.OwnHeight);
        foreach (var part in new Control[] { Cards, Card }) FromBottom(part, height - edge, PlayingCard.Height);
        FromBottom(Effects, height - edge, height - edge - Spacing.Small);

        static void FromTop(Control part, float left, float width, float top, float height)
        {
            part.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
            (part.OffsetLeft, part.OffsetRight) = (left - content / 2, left + width - content / 2);
            (part.OffsetTop, part.OffsetBottom) = (top, top + height);
        }

        static void FromBottom(Control part, float top, float height)
        {
            part.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
            (part.OffsetLeft, part.OffsetRight) = (-content / 2, content / 2);
            (part.OffsetTop, part.OffsetBottom) = (-top, height - top);
        }
    }

    /// <summary>The menu button of a match of four and the way back to the whole board stand on the bar.</summary>
    public void KeepMessagesClear() =>
        Messages.Sides = WholeBoard.Visible || !Opponents.HasRoomForMenu ? HudStyle.MenuButton.X + Spacing.Label : 0;
}
