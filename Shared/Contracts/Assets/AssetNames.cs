using Runepawn.Contracts.Common;

namespace Runepawn.Contracts.Assets;

/// <summary>
/// Asset folders in the Godot project. The <c>.blend</c> sources live in <c>Assets/</c> in the repository root,
/// and the exports in <c>Client/Assets/</c>, because Godot only sees files inside its own project.
/// </summary>
public static class AssetFolders
{
    public const string Models = "res://Assets/Models/";
    public const string Effects = "res://Assets/Effects/";
    public const string Icons = "res://Assets/Icons/";
    public const string Sounds = "res://Assets/Sounds/";
}

/// <summary>Names of <c>.glb</c> files without the extension.</summary>
public static class ModelNames
{
    public const string Board = "board";
    public const string Dice = "dice";
    public const string PawnBase = "pawn_base";

    /// <summary>Node in the base model to which the head is attached.</summary>
    public const string HeadSocket = "HeadSocket";
    /// <summary>Material whose color the client changes to the player's color.</summary>
    public const string PlayerColorMaterial = "PlayerColor";

    public static string PawnHead(PawnTypeId pawn) => "head_" + pawn.Value;
    public static string Commander(CommanderId commander) => "commander_" + commander.Value;
}

/// <summary>Names of the <c>.tscn</c> effect scenes. The effect's sound has the same name in the sounds folder.</summary>
public static class EffectNames
{
    public const string PawnMove = "pawn_move";
    public const string PawnCapture = "pawn_capture";
    public const string PawnLeaveBase = "pawn_leave_base";
    public const string PawnEnterHome = "pawn_enter_home";
    /// <summary>Played where the die lands, from the start of the roll.</summary>
    public const string DiceRoll = "dice_roll";

    public static string Ability(AbilityId ability) => "ability_" + ability.Value;
    public static string Commander(CommanderId commander) => "commander_" + commander.Value;
}

/// <summary>Names of sounds that have no effect scene.</summary>
public static class SoundNames
{
    public const string ButtonPress = "button_press";
}

public static class IconNames
{
    public static string Pawn(PawnTypeId pawn) => "pawn_" + pawn.Value;
    public static string Ability(AbilityId ability) => "ability_" + ability.Value;
    public static string Commander(CommanderId commander) => "commander_" + commander.Value;
}

/// <summary>Audio buses in Godot. Menu sets their volume, the other modules play on them.</summary>
public static class AudioBuses
{
    public const string Music = "Music";
    public const string Effects = "Effects";
}
