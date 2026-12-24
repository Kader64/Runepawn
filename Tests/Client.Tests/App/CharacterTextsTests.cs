using Runepawn.Client.App;
using Runepawn.Contracts.Common;
using Xunit;

namespace Runepawn.Client.Tests.App;

public sealed class CharacterTextsTests
{
    [Fact]
    public void Every_character_has_complete_texts_in_both_languages()
    {
        var (polish, english) = (CharacterTexts.Load("pl"), CharacterTexts.Load("en"));

        Assert.Equal(polish.Keys, english.Keys);
        // A brace that is left means that the description names a number that its character does not have.
        Assert.All(polish.Values.Concat(english.Values), text => Assert.Matches("^[^{}]+$", text));
        Assert.All(PawnTypes.All, pawn => Assert.Contains($"pawn.{pawn}.name", polish.Keys));
        Assert.All(Abilities.All, ability => Assert.Contains($"ability.{ability}.description", polish.Keys));
        Assert.Contains("set.mages.name", polish.Keys);
        Assert.Contains("pawn.shaman.name", polish.Keys);
        Assert.All(Commanders.All, commander => Assert.Contains($"commander.{commander}.description", polish.Keys));
    }

    [Fact]
    public void Description_shows_the_values_of_its_character()
    {
        var texts = CharacterTexts.Parse("""
            {
              "pawns": [{
                "id": "wolf", "name": { "en": "Wolf", "pl": "Wilk" },
                "ability": {
                  "id": "scent", "name": { "en": "Scent", "pl": "Trop" }, "usesPerLife": 2, "values": { "bonusSteps": 3, "captures": "all" },
                  "description": { "en": "+{bonusSteps}, {usesPerLife} times, {captures}", "pl": "x" }
                }
              }],
              "commanders": [],
              "words": { "all": { "en": "everyone", "pl": "x" } }
            }
            """, "en");

        Assert.Equal("+3, 2 times, everyone", texts["ability.scent.description"]);
    }
}
