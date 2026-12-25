# Handoff

Where the work on Runepawn stands, for a new Claude project or a new person. State of 24 December 2026. Delete what is done, and the whole file when nothing is left.

## Start here

| Question | Answer |
| --- | --- |
| Rules of the game, modules, architecture | [project-description.md](project-description.md) |
| Effects such as stun and shield | [effect-dictionary.md](effect-dictionary.md) |
| Spacing, colors, texts and icons of screens | [ui-style.md](ui-style.md) |
| Ready parts of the interface and the rules for adding new ones | [`Client/Ui`](../Client/Ui/README.md) |
| Prices, uses, cooldowns | [`Shared/Balance`](../Shared/Balance/README.md) |
| What players got in each version | [CHANGELOG.md](../CHANGELOG.md) |
| Running and testing the server, the client | [`Server/Host`](../Server/Host/README.md), [`Client`](../Client/README.md) |
| Measuring the length of matches and the strength of pawns | [simulation.md](simulation.md) |
| Making an APK and a Windows version | [test-release.md](test-release.md) |
| Making models, cards, interface graphics, effects | The README in each folder of [`Assets`](../Assets) |

Read only the README of the module you change. Each module is independent, so the rest is rarely needed.

## What works

Version 0.9.0 is the last test release: guest login, profile and statistics, three loadouts, sets of pawns, the shop with two currencies, matchmaking, 1v1, 1v1v1v1, matches with 1 to 3 bots, leaving with penalties. The [CHANGELOG.md](../CHANGELOG.md) lists what is new in each version. The server runs in Docker on Kader's computer.

The whole game uses the Compatibility renderer. Kader tried it on a phone and chose it. A truly weak phone has not been tested, and there is no option for low graphics.

## Next

Double moves and the round limit are turned off for version 0.9.1, asked for by Kader. [How to turn them on](../Server/Host/README.md#double-moves-and-the-turn-limit). Ask Kader before the next version whether they come back.

1. **A clean-up**, asked for by Kader: is the code consistent, easy to extend and not too complicated for this game, are the components and styles of the interface shared, and which graphics are not used. Kader first gets a short list of findings.
2. **Rewards on the result screen.** It does not show the Crowns and Runes earned in the match yet.
3. **HTTPS for the server** before any public release.

Version 1.0 adds the login with Google, asked for by Kader. The profile of a guest has to move to the new account.

Later, without a date: sorting the collection instead of filtering it (by kind of ability, set, owned and missing), two more pawns for Heralds of Doom, daily tasks, pawns from challenges, base skins for sets, real-money packs, and a Windows release with landscape screens.

## How Kader works

- Talk to Kader in Polish and keep it short. Repository texts are in English.
- Kader approves every change of graphics, every new character and every change of balance before it goes to `develop`. Other pull requests are merged by Claude when the checks on GitHub pass.
- Everything on a screen is aligned by measuring, not by eye. Graphics stay simple, because this is a phone game.
- Run whole matches only when a change needs it, and speed them up.
- Nobody but Kader approves changes to `main`, and it stays untouched until version 1.0.
- Oracle keeps its cooldown of 3 turns, although simulations suggested 4 or 5.
