# Tests

Each project here tests one module, see its README for what it needs. `dotnet test Runepawn.slnx` runs all of them, and the engine tests are described in [`Client`](../Client/README.md).

## What GitHub runs

The free GitHub Actions minutes are few, so a pull request to `develop` runs only the tests it needs. Nothing runs after a merge. [`run-changed.sh`](run-changed.sh) chooses them from the whole change of the pull request, and nobody has to remember anything.

| Change | Tests |
| --- | --- |
| Only `*.md`, `Docs` or `Assets` | None |
| Small, in modules | Build and fast tests of the changed modules, and the architecture test |
| Small, in `Shared`, the Host or the build | Build and fast tests of all modules |
| Large, from 300 changed lines of code without tests | The same modules with their long tests |
| A new version in `Client/export_presets.cfg` | All tests |

The long tests are whole matches, for `GameRules`, `Bot` and `GameSession`, and the engine tests, for the client. A test of whole matches has `[Trait("Category", "Long")]`. It also runs when its own file changes.

A small change can therefore break a screen or a rare state of a match, which shows only at the next large change or release. When a small change is risky, run the long tests on your own machine. `Tests/run-changed.sh origin/develop` runs the same choice there, and `DRY_RUN=1` before it only shows the choice.

Push a pull request when it is ready, because every push runs the tests again.
