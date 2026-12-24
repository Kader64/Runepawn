using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.Ui;

/// <summary>
/// Loads models by their names from the contracts, and builds the pawn that the menu and the match show. A missing model
/// is replaced by a plain shape, so a screen works before an asset exists.
/// </summary>
internal static class Models
{
    /// <summary>The whole pawn: the shared base with the head on its socket.</summary>
    /// <param name="player">Without it the pawn keeps the color of the model.</param>
    public static Node3D CreatePawn(PawnTypeId type, Color? player = null)
    {
        var pawn = Load(ModelNames.PawnBase) ?? Shape(new CylinderMesh { TopRadius = 0.22f, BottomRadius = 0.4f, Height = 0.7f }, 0.35f, player ?? UiColors.Cream);
        var head = Load(ModelNames.PawnHead(type)) ?? Shape(new SphereMesh { Radius = 0.28f, Height = 0.56f }, 0.25f, UiColors.Cream);

        if (pawn.FindChild(ModelNames.HeadSocket, owned: false) is Node3D socket) socket.AddChild(head);
        else
        {
            pawn.AddChild(head);
            head.Position = new Vector3(0, 0.65f, 0);
        }

        if (player is { } color) SetPlayerColor(pawn, color);
        return pawn;
    }

    /// <summary><c>null</c> when the model does not exist yet.</summary>
    public static Node3D? Load(string name)
    {
        var path = $"{AssetFolders.Models}{name}.glb";
        return ResourceLoader.Exists(path) ? GD.Load<PackedScene>(path)?.Instantiate<Node3D>() : null;
    }

    /// <summary>A plain shape for a model that does not exist yet.</summary>
    public static Node3D Shape(PrimitiveMesh mesh, float height, Color color)
    {
        mesh.Material = new StandardMaterial3D { AlbedoColor = color };
        var root = new Node3D();
        root.AddChild(new MeshInstance3D { Mesh = mesh, Position = new Vector3(0, height, 0) });
        return root;
    }

    /// <summary>Changes the color on this instance only, because the mesh is shared by all instances of the model.</summary>
    public static void SetPlayerColor(Node3D model, Color color)
    {
        foreach (var node in model.FindChildren("*", nameof(MeshInstance3D), owned: false).OfType<MeshInstance3D>())
        {
            for (var surface = 0; surface < (node.Mesh?.GetSurfaceCount() ?? 0); surface++)
            {
                if (node.Mesh!.SurfaceGetMaterial(surface) is not BaseMaterial3D material || material.ResourceName != ModelNames.PlayerColorMaterial) continue;
                var copy = (BaseMaterial3D)material.Duplicate();
                copy.AlbedoColor = color;
                if (copy.EmissionEnabled) copy.Emission = color;
                node.SetSurfaceOverrideMaterial(surface, copy);
            }
        }
    }
}
