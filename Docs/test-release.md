# Making a test release

A test release is an APK and a Windows zip for Kader, made from `develop`. Both are debug exports, so that the server address can be changed in the game.

## Before the export

1. Merge every change that belongs to the version first.
2. In `Client/export_presets.cfg` raise `version/code` by 1 and set `version/name`. In `CHANGELOG.md` rename **Next version** to the number and date. Merge both to `develop`. The new version makes GitHub run all tests, also the long ones.
3. Start the server with Docker on a database from the previous version, not only on an empty one, and play the start of a match.

## Tools

- Godot 4.8 .NET with its export templates, .NET 10 and Java 17.
- An Android SDK set in the Godot editor settings. Without a real one, a folder with these parts is enough, because the export does not use Gradle: `platform-tools/adb` and `cmdline-tools/latest/bin/sdkmanager` (scripts that only exit with 0), an empty `platforms/android-36`, and `build-tools/36.1.0` with `aapt`, `apksigner` and `zipalign` from apt.
- **The test signing key.** Kader keeps `test-signing.keystore` outside the repository. Copy it to `~/.local/share/godot/keystores/debug.keystore` before the export. It has the usual Android debug alias and password. With another key the APK does not install over the old one, and removing the old app can lose the guest account. Never commit the key. There is no key for a store release yet.

## Export

Work on a copy of `Client`, `Shared` and `Directory.Build.props` without `Client/.godot/mono`, `bin` and `obj`. In the copy:

```
godot --headless --path Client --import
mkdir -p build/Runepawn-Windows
godot --headless --path Client --export-debug Android ../build/Runepawn.apk
godot --headless --path Client --export-debug Windows ../build/Runepawn-Windows/Runepawn.exe
```

Zip the whole `Runepawn-Windows` folder. The `Linux` preset is for running the exported game where there is no Windows or phone.

## Check

- Godot can exit with 0 after an error, so search its log for `ERROR`.
- `apksigner verify --print-certs` must show the SHA-256 that starts with `da82be2f` and ends with `8e93aa1b`.
- Run the exported game, not only the editor, on a tall and a short screen. Version 0.4.0 had a fault that only the export showed.

## For Kader

When the protocol version in the contracts has changed, the server and all games must be updated together.

When a module changes its tables, an older server may not work with the updated database. Kader then first saves a copy, in the repository folder while the old server is running:

```
docker compose exec postgres pg_dump -U runepawn -Fc -f /tmp/runepawn.dump runepawn
docker compose cp postgres:/tmp/runepawn.dump ../runepawn-backup.dump
```

The server is updated with:

```
git switch develop
git pull
docker compose up --build -d
```

The APK is installed over the old one, and the zip is unpacked to a new folder.
