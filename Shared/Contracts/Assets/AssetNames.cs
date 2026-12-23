using Runepawn.Contracts.Common;

namespace Runepawn.Contracts.Assets;

/// <summary>
/// Foldery zasobów w projekcie Godot. Źródła <c>.blend</c> leżą w <c>Assets/</c> w katalogu głównym repozytorium,
/// a eksporty w <c>Client/Assets/</c>, bo Godot widzi tylko pliki wewnątrz swojego projektu.
/// </summary>
public static class AssetFolders
{
    public const string Models = "res://Assets/Models/";
    public const string Effects = "res://Assets/Effects/";
    public const string Icons = "res://Assets/Icons/";
    public const string Sounds = "res://Assets/Sounds/";
}

/// <summary>Nazwy plików <c>.glb</c> bez rozszerzenia.</summary>
public static class ModelNames
{
    public const string Board = "board";
    public const string Dice = "dice";
    public const string PawnBase = "pawn_base";

    /// <summary>Węzeł w modelu podstawy, do którego przyczepiamy głowę.</summary>
    public const string HeadSocket = "HeadSocket";
    /// <summary>Materiał, którego kolor klient zmienia na kolor gracza.</summary>
    public const string PlayerColorMaterial = "PlayerColor";

    public static string PawnHead(PawnTypeId pawn) => "head_" + pawn.Value;
    public static string Commander(CommanderId commander) => "commander_" + commander.Value;
}

/// <summary>Nazwy scen <c>.tscn</c> z efektami. Dźwięk efektu ma tę samą nazwę w folderze dźwięków.</summary>
public static class EffectNames
{
    public const string PawnMove = "pawn_move";
    public const string PawnCapture = "pawn_capture";
    public const string PawnLeaveBase = "pawn_leave_base";
    public const string PawnEnterHome = "pawn_enter_home";

    public static string Ability(AbilityId ability) => "ability_" + ability.Value;
}

public static class IconNames
{
    public static string Pawn(PawnTypeId pawn) => "pawn_" + pawn.Value;
    public static string Ability(AbilityId ability) => "ability_" + ability.Value;
    public static string Commander(CommanderId commander) => "commander_" + commander.Value;
}

/// <summary>Szyny dźwięku w Godocie. Menu ustawia ich głośność, pozostałe moduły na nich grają.</summary>
public static class AudioBuses
{
    public const string Music = "Music";
    public const string Effects = "Effects";
}
