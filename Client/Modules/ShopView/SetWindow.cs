using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.ShopView;

/// <summary>Sells all missing pawns of a set together.</summary>
internal sealed partial class SetWindow : OfferWindow
{
    private const float LargestCard = 240;
    private static readonly Vector2 ButtonSize = new(420, ButtonHeight);

    public void Open(SetShelf shelf, SetOffer offer, Payment payment)
    {
        Empty();
        AddTitle(shelf.Set.NameKey);
        var pawns = shelf.Places.Select(place => place.Pawn).OfType<PawnDefinition>().Where(pawn => offer.Pawns.Contains(pawn.Id)).ToList();
        var width = Math.Min(LargestCard, (Inner - Gap * (pawns.Count - 1)) / pawns.Count);
        var cards = Row("Cards");
        foreach (var pawn in pawns)
        {
            var place = new Control { CustomMinimumSize = new Vector2(width, CharacterCard.HeightFor(width)), MouseFilter = Control.MouseFilterEnum.Ignore };
            place.AddChild(CharacterCard.ForPawn(pawn, shelf.Set.Id, width));
            cards.AddChild(place);
        }

        AddText("shop.buy.set", ThemeVariations.NoteLabel, 46, Fact);
        AddText(Texts.Translate("shop.buy.separately", Look.Number(offer.RegularRunes)), ThemeVariations.AccentLabel, 46);
        AddPaymentNote(payment, null);
        AddPayment(payment, Row("Buttons"), ButtonSize);
        Appear();
    }

    private HBoxContainer Row(string name)
    {
        var row = new HBoxContainer { Name = name, Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", (int)Gap);
        var place = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        place.AddThemeConstantOverride("margin_top", 8);
        place.AddChild(row);
        Rows.AddChild(place);
        return row;
    }
}
