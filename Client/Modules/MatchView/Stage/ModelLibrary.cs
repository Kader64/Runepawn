using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.MatchView.Stage;

/// <summary>
/// Loads models by their names from the contracts. A missing model is replaced by a plain shape, so the match can be
/// played before an asset exists.
/// </summary>
internal static class ModelLibrary
{
    /// <summary>The whole pawn: the shared base with the head on its socket.</summary>
    public static Node3D CreatePawn(PawnTypeId type, Color player)
    {
        var pawn = Load(ModelNames.PawnBase) ?? Shape(new CylinderMesh { TopRadius = 0.22f, BottomRadius = 0.4f, Height = 0.7f }, 0.35f, player);
        var head = Load(ModelNames.PawnHead(type)) ?? Shape(new SphereMesh { Radius = 0.28f, Height = 0.56f }, 0.25f, Palette.Cream);

        if (pawn.FindChild(ModelNames.HeadSocket, owned: false) is Node3D socket) socket.AddChild(head);
        else
        {
            pawn.AddChild(head);
            head.Position = new Vector3(0, 0.65f, 0);
        }

        SetColor(pawn, ModelNames.PlayerColorMaterial, player);
        return pawn;
    }

    /// <param name="seatColors">The index is the seat. A board for four with only three players has one gray side.</param>
    public static Node3D CreateBoard(IReadOnlyList<Color> seatColors)
    {
        var board = Load(seatColors.Count == Runepawn.Contracts.Game.Board.MinPlayers ? ModelNames.Board : ModelNames.BoardFour) ?? Shape(new BoxMesh { Size = new Vector3(15, 0.4f, 15) }, -0.2f, new Color("c9b48a"));
        // The board shows all players, so it has its own color materials for each seat.
        for (var seat = 0; seat < Runepawn.Contracts.Game.Board.MaxPlayers; seat++)
        {
            var color = seat < seatColors.Count ? seatColors[seat] : Palette.Nobody;
            SetColor(board, $"{ModelNames.PlayerColorMaterial}_{seat}", color);
            SetColor(board, $"{ModelNames.PlayerRuneMaterial}_{seat}", color);
        }
        return board;
    }

    public static Node3D CreateTrap(Color owner)
    {
        var trap = Load(ModelNames.Trap) ?? Shape(new TorusMesh { InnerRadius = 0.26f, OuterRadius = 0.36f }, 0.04f, owner);
        SetColor(trap, ModelNames.PlayerColorMaterial, owner);
        return trap;
    }

    public static Node3D CreateDice() => Load(ModelNames.Dice) ?? Shape(new BoxMesh(), 0, Palette.Cream);

    public static Node3D CreateCommander(CommanderId commander, Color player)
    {
        var model = Load(ModelNames.Commander(commander)) ?? Shape(new CapsuleMesh { Radius = 0.35f, Height = 1.6f }, 0.8f, player);
        SetColor(model, ModelNames.PlayerColorMaterial, player);
        return model;
    }

    private static Node3D? Load(string name)
    {
        var path = $"{AssetFolders.Models}{name}.glb";
        return ResourceLoader.Exists(path) ? GD.Load<PackedScene>(path)?.Instantiate<Node3D>() : null;
    }

    private static Node3D Shape(PrimitiveMesh mesh, float height, Color color)
    {
        mesh.Material = new StandardMaterial3D { AlbedoColor = color };
        var root = new Node3D();
        root.AddChild(new MeshInstance3D { Mesh = mesh, Position = new Vector3(0, height, 0) });
        return root;
    }

    /// <summary>Changes the color on this instance only, because the mesh is shared by all instances of the model.</summary>
    private static void SetColor(Node3D model, string materialName, Color color)
    {
        foreach (var node in model.FindChildren("*", nameof(MeshInstance3D), owned: false).OfType<MeshInstance3D>())
        {
            for (var surface = 0; surface < (node.Mesh?.GetSurfaceCount() ?? 0); surface++)
            {
                if (node.Mesh!.SurfaceGetMaterial(surface) is not BaseMaterial3D material || material.ResourceName != materialName) continue;
                var copy = (BaseMaterial3D)material.Duplicate();
                copy.AlbedoColor = color;
                if (copy.EmissionEnabled) copy.Emission = color;
                node.SetSurfaceOverrideMaterial(surface, copy);
            }
        }
    }
}
