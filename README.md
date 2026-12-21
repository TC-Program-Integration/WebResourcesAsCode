# Web Resources as Code

Link Dataverse web resources to files in your repository. Work in your editor, watch for changes, compare versions and review updates before pushing to development or test.

This is an independent fork of [MscrmTools WebResources Manager](https://github.com/MscrmTools/MsCrmTools.WebResourcesManager). You can install both tools in the same XrmToolBox instance.

## Getting started

1. Open **Web Resources as Code** and choose a Dataverse solution.
2. In **Link files**, choose a local folder or open an existing `webresources.links.xml` from your repository.
3. Review the proposed mappings. Save an edit in your editor and compare the local and Dataverse versions in **Review**.
4. Use **Push** to review changes and confirm the target environment before publishing.

### Moving from the earlier TC fork

Version 1.0.0 has its own assembly, settings and CLI command. Open your existing links file to reuse mappings. Reconfigure local preferences and environment classifications in the new tool. Update CLI scripts to use `xtb run web-resources-as-code`. The original plugin's settings remain untouched.

Earlier TC releases used the original plugin's filename. If you installed one over the original, reinstall the original from the Tool Library to restore it. Avoid deleting shared DLLs from the Plugins folder.

## What it does
- **Guided 4-step workflow (`Load → Link files → Review → Push`)**:
  - **Load**: choose a solution, load all web resources across the organization, open a local folder, or reopen a recent solution (remembers the last solution on connect).
  - **Link files**: link web resources to local files on disk (auto-match from a folder or drag-and-drop), save or apply a team-shared `webresources.links.xml` with repo-confined relative paths, inspect watched folders and repo `<BuildCommand>` settings, and view environment safety state.
  - **Review**: clickable summary tiles (`Pending push`, `Linked to disk`, `Unsaved drafts`, `All loaded`) above the docked explorer, pending updates, properties, settings, and editor tabs, plus quick buttons for disk refresh, file links, watch status, and checked actions.
  - **Push**: review pending changes and build hooks, refresh linked files from disk, and open the push confirmation dialog (with conflict detection and dev/test environment safety).
- **Theme toggle and 5 themes**: switch between **Light**, **Dark**, **Midnight**, **Forest**, **Sand**, or **Follow Windows** from the header theme button or **More > Theme**, with dark-mode dialog, tree view, dock panel, and code editor styling plus rounded buttons (`FlatButton` and `XrmTools.UI` v1.4.2).
- **Automatic file watching**: watches linked folders (500 ms debounce), refreshes modified resources, skips unsaved editor drafts, and optionally auto-pushes watched changes.
- **Build before push**: runs a configured build command (with explicit user trust confirmation for repo `<BuildCommand>` entries in `webresources.links.xml`), captures output, and aborts the push if the build fails.
- **Built-in compare & conflict detection**: line-by-line diff viewer (plus optional external compare tool), and 3-way conflict warnings when the server `RowVersion` and content changed since load.
- **Create new linked web resources on push** and map `.json` files to `Data` web resources, with 5,000+ solution component paging.
- **Development and test safety**: pushing to another environment asks once per URL whether it is dev or test and blocks production / `PROD`-labelled environments; paths are confined inside the repo via `PathSafety`, XML DTDs are disabled, `LIKE` wildcards are escaped, and SVG previews guard against `DOCTYPE`.
- **Developer shortcuts**: Open in editor (`code` default), Open a form using this script, searchable Help (`F1`), and **More** (`Load`, `Disk links`, `Checked actions`, `Tools`, `Panes`, `Theme`).

## CLI workflow
Run `xtb run web-resources-as-code` using the `TC-Program-Integration/XrmToolBox` fork CLI host (omit the subcommand to run `validate` by default, or use the interactive CLI menu):
- `validate` (`--links`/`-l`, default `webresources.links.xml`): offline check that `webresources.links.xml` is valid and all linked files stay inside the repo.
- `list` (alias `scan`, `--links`/`-l`, `--folder`/`-f`, `--solution`/`-s`): list solution web resources and compare against local files, including new local-only entries in `webresources.links.xml`.
- `diff` (alias `compare`, `--links`/`-l`, `--folder`/`-f`, `--solution`/`-s`): show line diffs between Dataverse and local files.
- `pull` (alias `save`, `--links`/`-l`, `--folder`/`-f`, `--solution`/`-s`, `--overwrite`): save selected web resources locally without overwriting locally modified files unless `--overwrite` is set.
- `push` (aliases `publish`, `apply`, `--links`/`-l`, `--folder`/`-f`, `--solution`/`-s`, `--build`, `--allow-repo-build`, `--env-type dev|prod`): optionally build, update existing or create new linked web resources in dev/test, publish, and add created items to the solution.

Supports `--json` output, `--non-interactive`, and `--yes` auto-confirm, with fail-closed guards (exit codes: `0` success, `1` error, `2` invalid command or option, `4` not connected, `5` blocked production/unclassified environment, untrusted repo `BuildCommand` without `--allow-repo-build`, or overwrite refusal, `130` cancelled).

## Get the code

The plugin uses the shared WinForms kit `XrmTools.UI` as a git submodule (`external/XrmTools.UI`). Clone with submodules:

```powershell
git clone --recurse-submodules https://github.com/TC-Program-Integration/WebResourcesAsCode.git
```

If you already cloned without it: `git submodule update --init --recursive`.

Building also requires `XrmToolBox.Extensibility.dll` from the `TC-Program-Integration/XrmToolBox` fork (resolved from `external\XrmToolBox\...`, a sibling `XrmToolBox` repo next to `XrmTools` (`..\..\..\..\XrmToolBox\...` from `src\WebResourcesAsCode`), or `-p:XrmToolBoxExtensibilityDll=<path>`).

## Build & install

### Install

Download the [release ZIP](https://github.com/TC-Program-Integration/WebResourcesAsCode/releases/tag/v1.0.0). Close XrmToolBox and copy only `WebResourcesAsCode.dll` into `%AppData%\MscrmTools\XrmToolBox\Plugins`. Reopen XrmToolBox. The NuGet package ID is `TCProgramIntegration.WebResourcesAsCode`.

The graphical tool targets standard XrmToolBox. CLI commands require the [CLI-enabled XrmToolBox fork](https://github.com/TC-Program-Integration/XrmToolBox).

### Build

Build `WebResourcesAsCode.sln` in Release on Windows with Visual Studio or `dotnet build WebResourcesAsCode.sln -c Release`. The bundled plugin is in `src/WebResourcesAsCode/bin/Release/Plugins`. See the [developer guide](docs/DEVELOPER-GUIDE.md) for prerequisites.

## Checks & developer guide

- **SDK checks**: `dotnet run --project tools/checks/WebResourcesChecks.csproj -c Release` checks classic `.resources`, UTF-8 BOM handling, binary lazy-load, 5,000+ paging/batching, `EnvironmentPusher`, CLI workflow, and creating new linked web resources.
- **Standalone Mono & Windows checks**: see [tools/mono-checks/README.md](tools/mono-checks/README.md) (`FeatureChecks`, `SecurityChecks`, `EnvironmentChecks`, `StressCheck`, and `UiChecks`).
- **Architecture & internals**: see [docs/DEVELOPER-GUIDE.md](docs/DEVELOPER-GUIDE.md).

## License & Attribution

This project is a modified fork of [MscrmTools/MsCrmTools.WebResourcesManager](https://github.com/MscrmTools/MsCrmTools.WebResourcesManager) (originally created by Tanguy Touzard / MscrmTools), modified in 2026 to add the guided 4-step UI, multi-theme support, file links and watching, build-before-push, dev/test environment safety guards, and XrmToolBox CLI workflow support.

The plugin is distributed under the [GNU General Public License v3](LICENSE). [Release source](https://github.com/TC-Program-Integration/WebResourcesAsCode/tree/v1.0.0) includes build instructions and pins the shared UI submodule. The bundled libraries SharpVectors 1.8.6, YUICompressor.NET 3.0.0 and EcmaScript.NET 2.0.0 retain their [respective license notices](licenses/).
