# Client

The Godot 4.8 project, C# only. `App/` starts the game and joins the modules. Each module lives in `Modules/<Module>/` and knows only `Shared/Contracts` and the shared components in [`Ui/`](Ui/README.md).

## Contracts used by App

| Contract | How App uses it |
| --- | --- |
| `IClientEventBus` | Implements. Events arrive on the main thread, in the order they were published. An event published inside a handler waits for the current one. |
| `IScreenNavigator` | Implements. `Show` darkens the picture for 0.15 s (`ScreenFade`), swaps the screens and brightens it. Tests without the fade get the swap at the end of the frame. `MountTab` needs a node that is already in the tree, so call it from `_Ready`. |
| `ILocalizer` | Implements, with the texts from every module. |
| `IScreen` | Calls `Initialize` before the screen enters the tree. |
| `IBackButtonHandler` | Asks the current screen, never its mounted tabs. |
| `ISettingsStore`, `SettingsChanged` | Reads the language. Without a store it uses English. |
| `SessionExpired` | Shows `Login`. |
| `AudioBuses` | Creates the `Music` and `Effects` buses. The `Master` bus is at -3.1 dB, 70% of the full volume, so the sliders at 100% are not too loud. |

App shows `Loading` first. After that the modules move between screens themselves. The Android back button first goes to the current screen if it implements `IBackButtonHandler`. When the screen does not handle it, App closes the app on `Loading`, `Login` and `Home`, returns to `Home` from `Loadout`, `Shop` and `Settings`, and does nothing during a match.

## Adding a module

A module adds only its own files. No shared file needs an edit.

| File | Content |
| --- | --- |
| `Client/Modules/<Module>/` | Code in the namespace `Runepawn.Client.<Module>`, and scenes |
| `Client/Modules/<Module>/Translations/pl.json`, `en.json` | Texts, with keys that start with the module name, e.g. `menu.play` |
| `Client/App/Modules/<Module>.cs` | Registration, shown below |
| `Client/Tests/<Module>/` | Tests that need the engine |
| `Tests/Client.Tests/<Module>/` | Tests that do not need the engine |

```csharp
using Runepawn.Contracts.Client;

namespace Runepawn.Client.App;

internal static partial class ClientModules
{
    static partial void AddMenu(ModuleRegistry registry)
    {
        registry.AddScreen(ScreenId.Home, "res://Modules/Menu/HomeScreen.tscn");
        registry.AddTranslations("res://Modules/Menu/Translations");
        registry.Services.AddSingleton<ISettingsStore, SettingsStore>();
    }
}
```

`App/ClientModules.cs` lists the modules: `Network`, `Menu`, `LoadoutView`, `MatchView`, `ShopView` and `ProfileView`. The compiler skips the ones without a registration file. Network gets the server address from `registry.ServerUrl`. A new module adds two lines to that list.

Until a screen exists, App shows a placeholder. In debug builds it has buttons to every other screen. A screen that throws while starting is also replaced by the placeholder, and the error goes to the log.

A screen must dispose its event subscriptions in `_ExitTree`. Commit the `.uid` and `.import` files that Godot creates.

## Theme and texts

`App/Theme/runepawn_theme.tres` applies to every control. Set `theme_type_variation` to one of the names in `ThemeVariations` in the contracts to use a variant, such as `PrimaryButton` or `CardPanel`. The theme and the common graphics are generated, see `Assets/Ui/README.md`. The font is Grenze (OFL license in `App/Theme/Fonts/OFL.txt`).

A key typed as the text of a `Label` or `Button` is translated by Godot and follows a language change. In code use `ILocalizer.Translate(key, args)` with `{0}` placeholders. App has a text for every `ErrorCode`, under the key `error.<Code>`.

## Running

Open `Client/project.godot` in Godot 4.8 (.NET version), or:

```
dotnet build Client/Runepawn.Client.csproj
godot --path Client
```

Debug builds accept these arguments after `--`:

| Argument | Effect |
| --- | --- |
| `--screen=Loadout` | Starts on the given screen |
| `--screenshot=/path/a.png` | Saves the view after a second and quits |
| `--server-url=http://192.168.0.10:8080` | Replaces the `runepawn/server_url` project setting |

## Tests

```
dotnet test Tests/Client.Tests
godot --headless --path Client --import
godot --headless --path Client res://Tests/run.tscn
```

The import is needed once, and again after adding assets. The engine tests use the last `dotnet build`. They run every `[EngineTest]` method in classes derived from `EngineTestCase`, and exit with code 1 on a failure. `-- --only=MenuEngineTests` at the end runs only the tests with this text in their name. GitHub runs the engine tests only for large changes and releases, see [`Tests`](../Tests/README.md).

The whole game against the real server is played by two automatic players, which click on the screen from the guest login to the result. Start the server (see `Server/Host/README.md`), then two of these in separate terminals:

```
XDG_DATA_HOME=/tmp/a godot --path Client res://Tests/EndToEnd/auto_player.tscn -- --label=a --shots=/tmp/a/shots
XDG_DATA_HOME=/tmp/b godot --headless --path Client res://Tests/EndToEnd/auto_player.tscn -- --label=b --idle-from=20
```

They need different `XDG_DATA_HOME` folders (Linux), because the guest account is kept there. The log shows every event, effect and sound, and the exit code is 1 when a click did something else than intended. `--idle-from` makes a player stop responding, so the bot takes over. A match takes about 10 minutes.

Before a module is finished, also build it without the others. This catches uses that the architecture test cannot see:

```
dotnet build Client/Runepawn.Client.csproj -p:OnlyModule=Menu
```

## Android

1. In Godot: **Editor → Manage Export Templates**, then set the Android SDK and Java 17 paths in **Editor Settings → Export → Android**.
2. Run `mkdir build` and `godot --headless --path Client --export-debug Android ../build/Runepawn.apk`.

To check the connection from a phone:

1. On the computer, run `dotnet run --project Tests/Client.ProbeServer`. It is a tiny test server on port 8080 that speaks the real protocol.
2. Connect the phone to the same Wi-Fi, open the app and tap the server address at the top of the first screen to open the connection test. On other screens tap with three fingers (F12 on a computer).
3. Type the computer's address, e.g. `192.168.0.10:8080`, and run the test. All steps should be green. The step `GameLogin`, the login of the game itself, appears when the game already uses this address. After closing the panel the game starts again with this address and keeps it, also for the real server. Until then a phone uses `localhost`, which is the phone itself. Release builds have no such panel.
