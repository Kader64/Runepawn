using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.MatchView.Stage;

/// <summary>
/// The models that only the match shows. The pawn is in <see cref="Models"/>, because the menu shows it too.
/// </summary>
internal static class ModelLibrary
{
    /// <summary>The board without its sides. It looks the same from everywhere.</summary>
    public static Node3D CreateBoard() => Models.Load(ModelNames.Board) ?? Models.Shape(new BoxMesh { Size = new Vector3(13, 0.4f, 13) }, -0.2f, new Color("c9b48a"));

    /// <param name="quarters">Clockwise quarter turns from the bottom of the screen.</param>
    public static Node3D CreateSide(string name, int quarters)
    {
        var side = Models.Load(ModelNames.Side(name)) ?? new Node3D();
        side.Rotation = new Vector3(0, -quarters * Mathf.Pi / 2, 0);
        // The signs stay upright for the viewer.
        foreach (var sign in side.FindChildren("Sign*", nameof(Node3D), owned: false).Cast<Node3D>()) sign.Rotation = -side.Rotation;
        return side;
    }

    public static Node3D CreateTrap(Color owner)
    {
        var trap = Models.Load(ModelNames.Trap) ?? Models.Shape(new TorusMesh { InnerRadius = 0.26f, OuterRadius = 0.36f }, 0.04f, owner);
        Models.SetPlayerColor(trap, owner);
        return trap;
    }

    public static Node3D CreateDice() => Models.Load(ModelNames.Dice) ?? Models.Shape(new BoxMesh(), 0, UiColors.Cream);

    public static Node3D CreateCommander(CommanderId commander, Color player)
    {
        var model = Models.Load(ModelNames.Commander(commander)) ?? Models.Shape(new CapsuleMesh { Radius = 0.35f, Height = 1.6f }, 0.8f, player);
        Models.SetPlayerColor(model, player);
        return model;
    }
}
