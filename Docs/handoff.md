# Handoff

Where the work on Runepawn stands, for a new Claude project or a new person. State of 24 December 2026. Delete what is done, and the whole file when nothing is left.

## Start here

| Question | Answer |
| --- | --- |
| Rules of the game, modules, architecture | [project-description.md](project-description.md) |
| Effects such as stun and shield | [effect-dictionary.md](effect-dictionary.md) |
| Spacing, colors, texts and icons of screens | [ui-style.md](ui-style.md) |
| Prices, uses, cooldowns | [`Shared/Balance`](../Shared/Balance/README.md) |
| What players got in each version | [CHANGELOG.md](../CHANGELOG.md) |
| Running and testing the server, the client | [`Server/Host`](../Server/Host/README.md), [`Client`](../Client/README.md) |
| Measuring the length of matches and the strength of pawns | [simulation.md](simulation.md) |
| Making an APK and a Windows version | [test-release.md](test-release.md) |
| Making models, cards, interface graphics, effects | The README in each folder of [`Assets`](../Assets) |

Read only the README of the module you change. Each module is independent, so the rest is rarely needed.

## What works

<<<<<<< HEAD
Version 0.4.0 is the last one Kader has: guest login, loadout, matchmaking, 1v1, 1v1v1v1, matches with 1 to 3 bots, leaving with penalties. The server runs in Docker on Kader's computer.
=======
Version 0.4.0 is the last one Kader has: guest login, loadout, matchmaking, 1v1, 1v1v1v1, matches with 1 to 3 bots, leaving with penalties. `develop` also has Berserker, Snowman, Phoenix, Alchemist, Herald, the guaranteed 6, the shop with Crowns and Runes, themed sets, and character cards in the loadout. New accounts start with four pawns and the Oracle. The server runs in Docker on Kader's computer.
>>>>>>> origin/develop

`develop` is ahead of it and has everything under **Next version** in the [CHANGELOG.md](../CHANGELOG.md): five new characters, the guaranteed 6, sets, the shop with two currencies, drawn cards, five starting characters instead of all of them, and faster drawing. No pull request is open.

<<<<<<< HEAD
The whole game uses the Compatibility renderer. Kader tried it on a phone and chose it. A truly weak phone has not been tested, and there is no option for low graphics.
=======
- **Speed on weaker phones:** [PR 96](https://github.com/Kader64/Ludo/pull/96) waits for Kader's test on a phone. Version A is the pull request, with the `mobile` renderer. Version B is the same with the second rendering mode, about twice as fast without a graphics card. Its colors are livelier, like on the pictures Kader approved, but pawns in the menu may be a bit darker. There is no separate option for low graphics, unless the test shows that it is needed.
>>>>>>> origin/develop

## Next

1. **Version 0.5.0** for Kader's phone and computer, with the steps in [test-release.md](test-release.md). The app and the server have to be updated together.
2. **Shorter matches.** [Simulated matches](simulation.md) take about 14 minutes in 1v1, 28 with 3 players and 47 in 1v1v1v1, at 5 s a turn. Kader's idea is a timer after which the pace speeds up. Ideas from Claude, not approved and not simulated:
   - after about 8 minutes in 1v1 and 15 in 1v1v1v1: turns of 10 s and leaving the base on 5 or 6, later double movement,
   - 3 pawns to win in 1v1v1v1,
   - one pawn on the board at the start,
   - an automatic move when only one is possible,
   - a hard time limit, won by the furthest pawns.
3. **Three pawns**, approved by Kader, 1000 Crowns or 100 Runes each. Their numbers are set after a simulation.

   | Pawn | Set | Ability |
   | --- | --- | --- |
   | Shaman | Barbarian Clan | Ancestral Spirits, `PASSIVE`: when an opponent captures another of your pawns, the next pawn you move gets speed. Works while the Shaman is on the track |
   | Chronomancer | Circle of Mages | Turn Back Time, `ACTIVE`, 1 use: moves an enemy pawn on the track back 3 tiles. The tile must be free and not before that pawn's start. It does not capture, but can push into a trap or fire |
   | Runemage | Circle of Mages | Rune of Protection, `ACTIVE`, 2 uses: leaves a rune on its tile. Your pawn that ends a move there gets a shield for 1 turn, and the rune disappears |

   The English names of the abilities are translations and may change. A new pawn needs its rules, a model, a card, an icon, an effect and texts in both languages.
4. **Rewards on the result screen.** It does not show the Crowns and Runes earned in the match yet.
5. **HTTPS for the server** before any public release.

Later, without a date: a test server for friends over Cloudflare Tunnel, as a separate folder that is easy to remove, only for test versions. The game already lets a tester type the address, so the unknown is only HTTPS on Android. Also two more pawns for Heralds of Doom, daily tasks, pawns from challenges, base skins for sets, real-money packs, and a Windows release with landscape screens.

## How Kader works

- Talk to Kader in Polish and keep it short. Repository texts are in English.
- Show the look of anything new before it goes to `develop`. Code that needs no such decision may be merged when the checks pass.
- Everything on a screen is aligned by measuring, not by eye. Graphics stay simple, because this is a phone game.
- Run whole matches only when a change needs it, and speed them up.
- Nobody but Kader approves changes to `main`.
- Oracle keeps its cooldown of 3 turns, although simulations suggested 4 or 5.
