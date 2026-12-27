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
    public const string Sounds = "res://Assets/Sounds/";
    /// <summary>Backgrounds, frames, symbols and other graphics of the interface. The names are in <see cref="UiNames"/>.</summary>
    public const string Ui = "res://Assets/Ui/";
    /// <summary>Layers of the cards with drawn characters. The names are in <see cref="CardNames"/>.</summary>
    public const string Cards = "res://Assets/Cards/";
}

/// <summary>Names of <c>.glb</c> files without the extension.</summary>
public static class ModelNames
{
    /// <summary>The board without its four sides, see <see cref="Side"/>.</summary>
    public const string Board = "board";
    public const string Dice = "dice";
    public const string PawnBase = "pawn_base";
    /// <summary>A trap on a tile. Its plate has the color of the owner.</summary>
    public const string Trap = "trap";
    /// <summary>A burning tile: a flame in a magic circle in the color of the owner.</summary>
    public const string Fire = "fire";

    /// <summary>Node in the base model to which the head is attached.</summary>
    public const string HeadSocket = "HeadSocket";
    /// <summary>Material whose color the client changes to the player's color.</summary>
    public const string PlayerColorMaterial = "PlayerColor";

    /// <summary>Side of the board where nobody plays.</summary>
    public const string Grove = "grove";
    /// <param name="name">"blue", "red", "green", "yellow" or <see cref="Grove"/>.</param>
    public static string Side(string name) => "side_" + name;
    public static string PawnHead(PawnTypeId pawn) => "head_" + pawn.Value;
    public static string Commander(CommanderId commander) => "commander_" + commander.Value;
}

/// <summary>Names of the <c>.tscn</c> effect scenes. The effect's sound has the same name in the sounds folder.</summary>
public static class EffectNames
{
    public const string PawnMove = "pawn_move";
    public const string PawnCapture = "pawn_capture";
    public const string PawnLeaveBase = "pawn_leave_base";
    /// <summary>Over the home of a player who has a place.</summary>
    public const string Confetti = "confetti";
    /// <summary>Played where the die lands, from the start of the roll.</summary>
    public const string DiceRoll = "dice_roll";
    /// <summary>Played on the die when its 6 was guaranteed.</summary>
    public const string DiceLucky = "dice_lucky";

    public static string Ability(AbilityId ability) => "ability_" + ability.Value;
    public static string Commander(CommanderId commander) => "commander_" + commander.Value;

    /// <summary>Statuses with a loop that stays on the pawn as long as they last. The others show only their counter.</summary>
    public static readonly IReadOnlyList<StatusEffectId> StatusLoops = [StatusEffects.Stunned, StatusEffects.Shield, StatusEffects.Bleeding, StatusEffects.Poison];

    /// <summary>Loop around the pawn, the same for every character that causes the status.</summary>
    public static string Status(StatusEffectId status) => "status_" + status.Value;
}

/// <summary>Names of sounds that have no effect scene.</summary>
public static class SoundNames
{
    public const string ButtonPress = "button_press";
    /// <summary>The search has found a match.</summary>
    public const string MatchFound = "match_found";
    /// <summary>The turn of the player begins. Quiet, because it is heard all the time.</summary>
    public const string TurnStart = "turn_start";
    /// <summary>A pawn is in home and gets smaller.</summary>
    public const string PawnEnterHome = "pawn_enter_home";
    public const string Victory = "victory";
    public const string Defeat = "defeat";
    /// <summary>Somebody has come to a room of friends or to the search for four players.</summary>
    public const string PlayerJoined = "player_joined";
    /// <summary>The player has a new level.</summary>
    public const string LevelUp = "level_up";
}

/// <summary>
/// File names, with the extension, of the layers of a character card, from the back: background, figure, frame, icons. A card is
/// 240 x 322 units. The frame covers all of it. The background and the figure fill the window of the frame, 208 x 226 at (16, 16).
/// The name goes below the window, with its letters centered on y = 274. The icons are 40 x 40 in the upper corners of the window: the kind of the ability
/// at (28, 28), the check mark of a chosen card at (172, 28).
/// </summary>
public static class CardNames
{
    public const string CommanderBackground = "background_commanders.svg";
    public const string CommanderFrame = "frame_commanders.svg";

    public static string Figure(PawnTypeId pawn) => $"{pawn.Value}.png";
    public static string Figure(CommanderId commander) => $"{commander.Value}.png";
    /// <summary>Mountains in the color of the set.</summary>
    public static string Background(PawnSetId set) => $"background_{set.Value}.svg";
    public static string Frame(PawnSetId set) => $"frame_{set.Value}.svg";
}

/// <summary>
/// File names, with the extension, of the interface graphics in <see cref="AssetFolders.Ui"/> which screens place themselves.
/// The other files there are the frames used by the theme, see <see cref="ThemeVariations"/>.
/// </summary>
public static class UiNames
{
    public const string BackgroundMenu = "background_menu.svg";
    public const string BackgroundLoadout = "background_loadout.svg";
    /// <summary>The runes of the loadout without its light, behind many blocks of text.</summary>
    public const string BackgroundRunes = "background_runes.svg";
    /// <summary>The landscape of the menu later in the evening, behind the room of friends.</summary>
    public const string BackgroundRoom = "background_room.svg";
    public const string BackgroundMatch = "background_match.svg";

    /// <summary>The name of the game.</summary>
    public const string Logo = "logo.svg";
    /// <summary>Thin line with a gem, placed under a title.</summary>
    public const string Ornament = "ornament.svg";
    /// <summary>Empty stone circle on which the chosen pawns stand on the main screen.</summary>
    public const string Podium = "podium.png";
    /// <summary>Square with rays of light from its middle, placed behind the winner's pawns.</summary>
    public const string Rays = "rays.svg";
    /// <summary>Stone ring for eight runes, 600x616, shown during a search. The runes stand 216 from its middle at (300, 300).</summary>
    public const string RuneRing = "rune_ring.svg";
    /// <summary>Diamond between two opponents, without the letters.</summary>
    public const string Versus = "versus.svg";

    /// <summary>Round rims of portraits in the colors of the players, 240 x 240. The picture lies on them, 26 from the edge.</summary>
    public const string PortraitBlue = "portrait_blue.svg";
    public const string PortraitRed = "portrait_red.svg";
    public const string PortraitGreen = "portrait_green.svg";
    public const string PortraitYellow = "portrait_yellow.svg";
    /// <summary>The ability of the commander can be used.</summary>
    public const string PortraitReady = "portrait_ready.svg";
    /// <summary>Soft round light behind a thing that waits for a touch.</summary>
    public const string Light = "light.svg";
    /// <summary>Frame with light around a character card of 252 x 338, 30 larger on every side: the pawn can move.</summary>
    public const string CardLightMove = "card_light_move.svg";
    /// <summary>As <c>CardLightMove</c>: the pawn can leave the start base.</summary>
    public const string CardLightLeave = "card_light_leave.svg";
    /// <summary>As <c>CardLightMove</c>: the ability can be used.</summary>
    public const string CardLightUse = "card_light_use.svg";

    /// <summary>Behind the commander of the loadout, 246 x 216.</summary>
    public const string CommanderPortrait = "commander_portrait.svg";
    /// <summary>The gold frame, which goes over the commander.</summary>
    public const string CommanderPortraitFront = "commander_portrait_front.svg";
    /// <summary>Runes over the pawn case, 1440 x 768. They repeat sideways.</summary>
    public const string CaseRunes = "case_runes.svg";
    /// <summary>Recess for a card in the pawn case: a card 224 wide lies in it with a rim of 8, so it is 240 x 316.</summary>
    public const string CardSlot = "card_slot.svg";

    /// <summary>Tabs of the menu. Each has a golden look for the chosen tab.</summary>
    public const string IconLoadout = "icon_loadout.svg";
    public const string IconLoadoutChosen = "icon_loadout_chosen.svg";
    public const string IconSwords = "icon_swords.svg";
    public const string IconSwordsChosen = "icon_swords_chosen.svg";
    public const string IconShop = "icon_shop.svg";
    public const string IconShopChosen = "icon_shop_chosen.svg";
    public const string IconSettings = "icon_settings.svg";
    public const string IconSettingsChosen = "icon_settings_chosen.svg";
    public const string IconClose = "icon_close.svg";
    public const string IconCheck = "icon_check.svg";
    /// <summary>The button opens a list of choices.</summary>
    public const string IconExpand = "icon_expand.svg";
    /// <summary>Button which opens the menu of a match.</summary>
    public const string IconMenu = "icon_menu.svg";
    /// <summary>Game modes.</summary>
    public const string IconDuel = "icon_duel.svg";
    public const string IconFourPlayers = "icon_four_players.svg";
    public const string IconFriends = "icon_friends.svg";
    public const string IconBot = "icon_bot.svg";
    /// <summary>Button which shows the whole board again after zooming.</summary>
    public const string IconWholeBoard = "icon_whole_board.svg";

    /// <summary>All kinds of abilities, in the filter of the collection.</summary>
    public const string IconAll = "icon_all.svg";
    public const string IconPassive = "icon_passive.svg";
    /// <summary>Ability which works when the pawn enters home or stands there.</summary>
    public const string IconInHome = "icon_in_home.svg";
    /// <summary>Ability with a limited number of uses.</summary>
    public const string IconCharges = "icon_charges.svg";
    /// <summary>Ability which has to wait after a use.</summary>
    public const string IconCooldown = "icon_cooldown.svg";

    /// <summary>A set of pawns. White, to be tinted with the color of the set.</summary>
    public const string IconSet = "icon_set.svg";
    /// <summary>The normal currency.</summary>
    public const string IconCrowns = "icon_crowns.svg";
    /// <summary>The premium currency.</summary>
    public const string IconRunes = "icon_runes.svg";
    /// <summary>Today's gift in the shop.</summary>
    public const string Gift = "gift.svg";
    /// <summary>
    /// A part of the round wall of the shop, 1080x600. It continues above and below itself. On a wider screen stretch it to the
    /// whole width, because its edges are darker.
    /// </summary>
    public const string ShopWall = "shop_wall.svg";
    /// <summary>Three windows of the shop on one sill with the view from the menu, 1080x398. Nothing stands in front of them.</summary>
    public const string ShopWindows = "shop_windows.svg";

    public const string IconUseLeft = "icon_use.svg";
    public const string IconUseSpent = "icon_use_spent.svg";
    public const string IconPawnHome = "icon_home.svg";
    /// <summary><c>IconPawnHome</c> on a yellow panel.</summary>
    public const string IconPawnHomeLight = "icon_home_light.svg";
    public const string IconPawnNotHome = "icon_home_empty.svg";

    /// <summary>Icons of the statuses, see <see cref="Effect"/>.</summary>
    public const string EffectPoison = "effect_poison.svg";
    public const string EffectStunned = "effect_stunned.svg";
    public const string EffectShield = "effect_shield.svg";
    public const string EffectBleeding = "effect_bleeding.svg";
    public const string EffectExtraRoll = "effect_extra_roll.svg";
    public const string EffectSlowed = "effect_slowed.svg";
    public const string EffectSpeed = "effect_speed.svg";
    public const string EffectRenewal = "effect_renewal.svg";
    /// <summary>What the ability of a pawn has collected, the same for every character. Shown among the effects.</summary>
    public const string EffectStacks = "effect_stacks.svg";

    /// <summary>The gold line with the number of the round: the left half, which fades to the edge of the screen, and the gem at its end.</summary>
    public const string RoundLine = "round_line.svg", RoundGem = "round_gem.svg";

    public static string Effect(StatusEffectId effect) => $"effect_{effect.Value}.svg";
}

/// <summary>
/// Values of <c>theme_type_variation</c> in the project theme, which reaches every screen without a reference to it.
/// Plain controls of these types: <c>Button</c>, <c>Panel</c>, <c>Label</c>, <c>LineEdit</c>, <c>ProgressBar</c>, <c>HSlider</c> have a look too.
/// </summary>
public static class ThemeVariations
{
    // Button
    /// <summary>Wide toggle button in a list with one choice. It holds a symbol and texts of its own.</summary>
    public const string ChoiceButton = "ChoiceButton";
    /// <summary>Square button with an icon.</summary>
    public const string CloseButton = "CloseButton";
    /// <summary>Toggle button in a row of filters.</summary>
    public const string FilterButton = "FilterButton";
    public const string PrimaryButton = "PrimaryButton";
    /// <summary>The one most important button of a screen.</summary>
    public const string PrimaryLargeButton = "PrimaryLargeButton";
    /// <summary>Toggle button in <c>TabBarPanel</c>.</summary>
    public const string TabButton = "TabButton";

    // PanelContainer
    public const string AvatarPanel = "AvatarPanel";
    /// <summary>Avatars in the colors of the players who wait for a match of four.</summary>
    public const string BlueAvatarPanel = "BlueAvatarPanel";
    /// <summary>Plate of 80 for the sign of an ability, on the lower edge of the viewer's round portrait.</summary>
    public const string BadgePanel = "BadgePanel";
    /// <summary>As <c>BadgePanel</c>, when the ability can be used.</summary>
    public const string BadgeReadyPanel = "BadgeReadyPanel";
    /// <summary>Block of a list or a row of blocks in a thin gold frame, at least 112 high. Its face is from 14 to 22 above the lower edge.</summary>
    public const string BlockPanel = "BlockPanel";
    public const string CardPanel = "CardPanel";
    /// <summary>Dark glass in the pawn case, under the commander.</summary>
    public const string CaseFeltPanel = "CaseFeltPanel";
    /// <summary>Balance of Crowns, 88 high: a currency icon 64 wide and a <c>BalanceLabel</c>.</summary>
    public const string CrownsPanel = "CrownsPanel";
    /// <summary>Frame around the slot which is being changed.</summary>
    public const string CaseSlotChosenPanel = "CaseSlotChosenPanel";
    /// <summary>Tab of a loadout, 132 high. It stands on the pawn case and covers the upper 20 of it.</summary>
    public const string CaseTabButton = "CaseTabButton";
    /// <summary>Body of the pawn case, from edge to edge.</summary>
    public const string CaseTrayPanel = "CaseTrayPanel";
    /// <summary>Bottom of the match screen, from edge to edge.</summary>
    public const string ControlsPanel = "ControlsPanel";
    public const string EnemyAvatarPanel = "EnemyAvatarPanel";
    /// <summary>The opponent in 1v1, and the red player of four.</summary>
    public const string EnemyPanel = "EnemyPanel";
    /// <summary>As <c>BlueAvatarPanel</c>.</summary>
    public const string GreenAvatarPanel = "GreenAvatarPanel";
    /// <summary>The green player of four.</summary>
    public const string GreenPanel = "GreenPanel";
    public const string InfoPanel = "InfoPanel";
    /// <summary>Ribbon that fades out to both sides, for the messages of a match.</summary>
    public const string MessageBarPanel = "MessageBarPanel";
    /// <summary>The player, next to <c>EnemyPanel</c> of the opponent.</summary>
    public const string OwnPanel = "OwnPanel";
    /// <summary>The player's own sign on the main screen.</summary>
    public const string PlayerPanel = "PlayerPanel";
    /// <summary>Plate for a price, 88 high: a currency icon 56 wide and a <c>PriceLabel</c> 16 after it.</summary>
    public const string PricePanel = "PricePanel";
    /// <summary>As <c>PricePanel</c>, for a price that the player cannot pay.</summary>
    public const string PriceOffPanel = "PriceOffPanel";
    /// <summary>As <c>BlockPanel</c> without the gold, for what matters less.</summary>
    public const string QuietBlockPanel = "QuietBlockPanel";
    /// <summary>As <c>BlueAvatarPanel</c>.</summary>
    public const string RedAvatarPanel = "RedAvatarPanel";
    /// <summary>As <c>CrownsPanel</c>, for Runes.</summary>
    public const string RunesPanel = "RunesPanel";
    /// <summary>Ribbon with the name of a set of pawns, 128 high. White: tint it with the color of the set.</summary>
    public const string SetRibbonPanel = "SetRibbonPanel";
    /// <summary>Outline and seams, placed over <c>SetRibbonPanel</c> without a tint.</summary>
    public const string SetRibbonTrimPanel = "SetRibbonTrimPanel";
    /// <summary>Panel which slides in from the bottom.</summary>
    public const string SheetPanel = "SheetPanel";
    /// <summary>Dark plate, 88 high, in the place of a price: the thing is owned or not for sale yet.</summary>
    public const string StatusPanel = "StatusPanel";
    public const string TabBarPanel = "TabBarPanel";
    /// <summary>Strip at the top of a tab with its title and the balances, from edge to edge.</summary>
    public const string TopBarPanel = "TopBarPanel";
    /// <summary>Window over the whole screen.</summary>
    public const string WindowPanel = "WindowPanel";
    /// <summary>The yellow player of four.</summary>
    public const string YellowPanel = "YellowPanel";

    // Label
    public const string AccentLabel = "AccentLabel";
    /// <summary>Light number on <c>CrownsPanel</c> and <c>RunesPanel</c>, with the digits of <c>PriceLabel</c>.</summary>
    public const string BalanceLabel = "BalanceLabel";
    public const string ErrorLabel = "ErrorLabel";
    public const string HeadingLabel = "HeadingLabel";
    public const string NoteLabel = "NoteLabel";
    /// <summary>Dark number on <c>PricePanel</c>, with digits of one height and width.</summary>
    public const string PriceLabel = "PriceLabel";
    public const string SubheadingLabel = "SubheadingLabel";
    public const string SuccessLabel = "SuccessLabel";
    public const string TitleLabel = "TitleLabel";
}

/// <summary>Audio buses in Godot. Menu sets their volume, the other modules play on them.</summary>
public static class AudioBuses
{
    public const string Music = "Music";
    public const string Effects = "Effects";
}
