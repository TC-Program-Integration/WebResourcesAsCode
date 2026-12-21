# Web Resources as Code: developer guide

This guide covers the features added on top of upstream
[MscrmTools/MsCrmTools.WebResourcesManager](https://github.com/MscrmTools/MsCrmTools.WebResourcesManager)
(base commit `93e9bf3`). It tells you where each feature lives, how the pieces work together, and how to
build and test the plugin. For how to *use* the features, see the Help tab in the tool. Its text lives
in `AppCode/HelpContent.cs`.

## Building

### On Windows (Visual Studio)
1. Open `WebResourcesAsCode.sln` in Visual Studio 2022 with the .NET Framework 4.8 developer pack.
2. Ensure `XrmToolBox.Extensibility.dll` from the `TC-Program-Integration/XrmToolBox` fork is built in `external\XrmToolBox\...` or a sibling `XrmToolBox` folder (or pass `-p:XrmToolBoxExtensibilityDll=<path>`).
3. Restore NuGet packages, then build **Release**.
4. The BundlePlugin target uses ILMerge 3.0.41 to internalize the SharpVectors GDI renderer, YUICompressor.NET and EcmaScript.NET. Ship only `src/WebResourcesAsCode/bin/Release/Plugins/WebResourcesAsCode.dll` and the license notices.

### With the .NET SDK on Windows

Run `dotnet build WebResourcesAsCode.sln -c Release`. The legacy project uses Directory.Build.targets to obtain reference assemblies, resolve NuGet dependencies and convert binary resources to the classic .NET Framework format. Debug builds deploy automatically if the host Plugins directory exists. Pass `-p:DeployToXrmToolBox=false` to skip deployment.

### Releases

The GitHub Actions workflow builds and tests the bundled DLL, packs the NuGet specification, and publishes the ZIP and NuGet package for version tags. Keep the assembly version, nuspec version and tag aligned. The trusted publishing policy must match TC-Program-Integration/WebResourcesAsCode and build.yml.

### Side-by-side verification

Extract the official XrmToolBox Windows release into a scratch folder. Copy its matching published MscrmTools WebResources Manager DLL and the newly built bundled WebResourcesAsCode.dll into the scratch Plugins directory. Run the following from the project root with the path set to this isolated host.

```powershell
$hostDir = (Resolve-Path 'C:\test\XrmToolBox').Path
Copy-Item "$hostDir\XrmToolBox.exe.config" "$hostDir\SideBySide.exe.config"
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /r:System.ComponentModel.Composition.dll "/r:$hostDir\XrmToolBox.Extensibility.dll" "/out:$hostDir\SideBySide.exe" tools\compatibility\SideBySide.cs
& "$hostDir\SideBySide.exe"
```

This exercises MEF discovery, tool names, icons, CLI metadata and the construction of both controls without a Dataverse connection.

## Where things live

| Feature | Main code |
| --- | --- |
| Plugin entry point & CLI metadata | `src/WebResourcesAsCode/MyPlugin.cs` |
| Guided 4-step UI shell, theme toggle, More menu, workflow pages | `MyPluginControl.Guided.cs`, `UI/Guided/*` |
| Explorer, menus, push flow, watching, environments, editor, forms | `MyPluginControl.cs` |
| Start screen content, explorer tree, link markers | `Forms/StartPageContent.cs`, `Forms/WebresourcesTreeView.cs`, `CustomControls/WebresourceNode.cs` |
| Web resource state, content, links, concurrency, 5,000+ paging | `AppCode/WebResource.cs`, `AppCode/Webresource.BulkStatic.cs` |
| Settings and remembered links | `AppCode/Settings.cs` |
| Link files window and auto-match | `Forms/FileLinksDialog.cs`, `AppCode/FileLinkMatcher.cs` |
| Shared links file of the repo | `AppCode/SharedLinksFile.cs`, plus `Settings.GetFileBinding` / `SetFileBinding` |
| File watching | `AppCode/LinkedFileWatcher.cs` |
| Push, confirm, details dialogs | `Forms/PushChangesDialog.cs`, `Forms/ConfirmDialog.cs`, `Forms/DetailsDialog.cs` |
| Compare (built-in diff) | `Forms/DiffViewerForm.cs`, `AppCode/LineDiff.cs` |
| Build before push & CLI workflow | `AppCode/BuildRunner.cs`, `AppCode/WebResourcesAsCodeCliWorkflow.cs` |
| Push to another environment | `AppCode/EnvironmentPusher.cs`, `Settings.EnvironmentTypes` |
| Open a form using a script | `Forms/ScriptFormPicker.cs`, `Settings.ScriptForms` |
| Path safety | `AppCode/PathSafety.cs` |
| Help tab & content | `Forms/HelpDialog.cs`, `AppCode/HelpContent.cs` |
| Shared WinForms kit (`Theme`, `TextOutputDialog`, `EnvironmentPrompt`, `ListViewHelpers`) | `external/XrmTools.UI` (submodule) |

## How the main flows work

### Web resource states
`Webresource.State` drives the UI:
- `None`: same as the organization.
- `Saved`: changed and not pushed (blue in the explorer). It is listed in Changes to push and in the push dialog.
- `Draft`: unsaved edits in the tool's editor (red). These are never overwritten by a file refresh.

`OrganizationContent` keeps the content last read from or pushed to the organization. `RowVersion`
keeps the record version from that same moment. Together they detect changes made by someone else.

### Links between web resources and files
- `Settings.FileBindings` and `FolderBindings` remember links on this computer, per connection.
- `Settings.GetFileBinding` returns your own link when its file exists. Otherwise it returns the link
  from the links file of the repo (`SharedLinksFile`), resolved relative to that file.
- `Settings.SetFileBinding` updates your link and mirrors it into the links file, but only for files
  inside the repo. `Settings.Save` writes the links file when something changed.
- Every path built from a web resource name or from the links file goes through
  `PathSafety.CombineInside`, so it can't leave its folder.

### Watching files
`LinkedFileWatcher` puts one `FileSystemWatcher` on each folder that holds linked files. It batches
events for 500 ms and then calls back on a background thread. `MyPluginControl.OnLinkedFilesChanged`
then runs on the UI thread. It refreshes the matching web resources, retries files still locked by
the editor, skips drafts, and shows the notification bar. A 2-second timer keeps the watched list in
step with the links (`UpdateWatchedFiles`).

### Push changes
1. `PushChanges` gets the build command (`GetBuildCommand`). A command from the links file must be
   allowed first (`ConfirmBuildCommandFromLinksFile`). `BuildRunner` then runs it in the background,
   and a failure stops the push.
2. `PushChangesAfterBuild` reads linked files again and collects the `Saved` web resources.
3. `FindChangesBySomeoneElse` runs in the background. It flags records whose server RowVersion is
   newer and whose content differs from `OrganizationContent`.
4. `ShowPushDialog` shows `PushChangesDialog`. Then either:
   - `UpdateWebResources` updates, publishes and adds the web resources to a solution on the current
     environment, or
   - `PushToEnvironment` hands them to `EnvironmentPusher` for another environment.

### Other environments
The control derives from `MultipleConnectionsPluginControlBase`, so XrmToolBox can add connections
(`AddAdditionalOrganization`). `UpdateConnection` returns early for `"AdditionalOrganization"`, so the
main connection is left alone. `ConfirmPushTarget` lets only development and test environments
through. It asks once per environment URL and stores the answer in `Settings.EnvironmentTypes`.
Environments labelled PROD in XrmToolBox are refused. `PushToEnvironment` checks again before pushing.

### Threads
`WebresourcesCache` is filled from a background thread while loading. UI code must enumerate
`GetWebresourcesSnapshot()`, never the collection itself. Toolbar refreshes go through
`RequestToolbarUpdate`, which merges many requests into one `BeginInvoke`.

## Security notes
The security review and its fixes are summarized in the Help tab (Security and safety) and in the
review document. The rules to keep when changing the code:
- Never build a path from a web resource name or from the links file without `PathSafety`.
- Never run a command that comes from the repo or the organization without the user allowing it.
- Only pass `http(s)` URLs, or files to Notepad, to the Windows shell.
- Read XML from the repo with DTD processing off.
- Keep the SVG preview guard until the bundled Svg library is 3.3.0 or newer.

## Testing
- **SDK checks (`tools/checks/WebResourcesChecks.csproj`)**: run `dotnet run --project tools/checks/WebResourcesChecks.csproj -c Release` (34 checks covering classic `.resources`, UTF-8 BOM, binary lazy-load, 5,000+ paging, `EnvironmentPusher`, CLI workflow, and creating new linked web resources).
- **Standalone checks (`tools/mono-checks`)**: run on Windows (.NET Framework 4.8) or Linux (Mono + Xvfb) against a fake `IOrganizationService`; see `tools/mono-checks/README.md`. They cover links, the links file, the build runner, conflict detection, pushing to another environment, the forms query, path safety, the environment rule, guided UI, and 5-theme switching.

## Commit history
All additions sit cleanly on top of upstream commit `93e9bf3` (`git log 93e9bf3..HEAD` lists all 30+ fork commits). The initial 15 baseline patches (`0001`–`0015`) are archived in the umbrella `XrmToolBoxPlugins` repository under `patches/WebResourcesAsCode/`.
