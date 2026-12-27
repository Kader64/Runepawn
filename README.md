# Runepawn

**Ludo with a strategy twist.** Every pawn has its own ability, and you choose which four you take into the match. A mobile game for 2 to 4 players, made with Godot and ASP.NET Core.

<p align="center">
  <img src="Docs/screenshots/home.jpg" width="32%" alt="Home screen with the Play button">
  <img src="Docs/screenshots/duel.jpg" width="32%" alt="A duel, with a pawn to choose after a roll of 6">
  <img src="Docs/screenshots/four-players.jpg" width="32%" alt="A match of four players">
</p>
<p align="center">
  <img src="Docs/screenshots/loadout.jpg" width="32%" alt="Loadout with four pawns and a commander">
  <img src="Docs/screenshots/ability.jpg" width="32%" alt="Description of the Assassin and its Backstab">
  <img src="Docs/screenshots/room.jpg" width="32%" alt="A room for friends with a code">
</p>

## The game

- **Build a loadout** of 4 pawns and a commander. There are 21 pawns in 6 sets, and 2 commanders.
- **Use abilities** to set traps, swap places, stun, poison, shield or send an enemy back.
- **Bring all 4 pawns home first.** Landing on an enemy sends it back to its start base.
- **Play your way:** a duel, a match of four, against 1 to 3 bots, or in a room with friends.
- **Collect** pawns for Crowns and Runes, which you earn by playing. Nothing is sold for real money.
- In English and Polish.

All the rules and pawns are in the [project description](Docs/project-description.md#game-rules), and the news of each version in the [patch notes](CHANGELOG.md).

## Download

Published versions for Android (`.apk`) and Windows (`.zip`) are on the [Releases](https://github.com/Kader64/Runepawn/releases) page.

The game is still in testing and has no public server, so you need [your own](#run-it-yourself). To connect, tap the server address at the top of the first screen, type the address of your server, run the test and close the panel. The game and the server must be from the same version.

## Run it yourself

**Server.** Needs [Docker](https://www.docker.com/). Passwords and keys are generated on the first start.

```
docker compose up --build
```

It works when `http://localhost:8080/health` answers `Healthy`. See [Server/Host](Server/Host/README.md) for the settings and [Cloudflare](Cloudflare/README.md) for playing with friends over the internet.

**Client.** Needs [Godot 4.8, the .NET version](https://godotengine.org/download), and the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```
dotnet build Client/Runepawn.Client.csproj
godot --headless --path Client --import
godot --path Client
```

See [Client](Client/README.md) for the Android build and the tests.

## How it is built

The server alone rolls the dice, checks every action and decides the result. The client sends what the player wants to do and shows what happened. Modules know only the shared contracts, never each other, and a test guards this.

| Folder | Content |
| --- | --- |
| [`Client`](Client/README.md) | The game: Godot 4.8, C# |
| [`Server`](Server/Host/README.md) | ASP.NET Core on .NET 10, SignalR, PostgreSQL |
| `Shared` | Contracts, and the [balance](Shared/Balance/README.md) of the game as data |
| `Assets` | Blender sources and the tools that generate models, cards, effects and sounds |
| [`Tests`](Tests/README.md) | Tests of modules, architecture and whole matches |
| `Docs` | [Project description](Docs/project-description.md), [effects](Docs/effect-dictionary.md), [style of the interface](Docs/ui-style.md), [current state and next steps](Docs/handoff.md) |

## License

- **Code:** [PolyForm Noncommercial 1.0.0](LICENSE.md). You may use, change and share it, but not for commercial purposes.
- **Artwork, sound and the name Runepawn:** [all rights reserved](LICENSE-ASSETS.md).
