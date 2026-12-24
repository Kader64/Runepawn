using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.LoadoutView;

/// <summary>What the collection says about a character.</summary>
/// <param name="Price">For one that is for sale.</param>
/// <param name="CanPay">With Crowns, which are the price on the card.</param>
internal sealed record CardState(bool IsOwned, bool IsChosen, Price? Price, bool CanPay);

/// <summary>Card of a pawn or commander in the collection.</summary>
internal sealed partial class CollectionCard : CardButton
{
    public const int Width = 328;
    /// <summary>For the price or the state. In the middle of the width, at the bottom of the portrait, so that the face stays visible.</summary>
    private static readonly Rect2 PlatePlace = new(48, 232, 232, Plates.Height);

    // Godot needs a constructor without parameters.
    public CollectionCard()
    {
        CustomMinimumSize = new Vector2(Width, CharacterCard.HeightFor(Width));
        ButtonSound.Silence(this);
    }

    public static CollectionCard ForPawn(PawnDefinition pawn, PawnSetId? set, CardState state) =>
        Create(CharacterCard.ForPawn(pawn, set, Width, dark: !state.IsOwned, state.IsChosen), state);

    public static CollectionCard ForCommander(CommanderDefinition commander, CardState state) =>
        Create(CharacterCard.ForCommander(commander, Width, dark: !state.IsOwned, state.IsChosen), state);

    private static CollectionCard Create(CharacterCard look, CardState state)
    {
        var card = new CollectionCard();
        card.AddChild(look);
        if (state.IsChosen) Add("Chosen", Plates.Status(PlatePlace, "loadout.chosen", PlateStatus.Chosen));
        else if (state.Price is { } price) Add("Price", Plates.Price(PlatePlace, Currency.Crowns, price.Crowns, null, state.CanPay));
        return card;

        void Add(string name, Control plate)
        {
            plate.Name = name;
            card.AddChild(plate);
        }
    }
}
