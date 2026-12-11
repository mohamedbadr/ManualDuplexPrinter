# How to release a new version

A release is a setup file published on the
[GitHub releases page](https://github.com/mohamedbadr/ManualDuplexPrinter/releases). Installed copies of the
app check that page when they start and offer the newest version.

`installer/build.ps1` does the building and publishing. Run all commands from the repository root.

## 1. What the machine needs

| Requirement | Used for | Install | Check |
|---|---|---|---|
| Windows 10 or 11 | Building and testing the app | | |
| .NET SDK 10 or newer | Compiling the app | `winget install Microsoft.DotNet.SDK.10` | `dotnet --version` |
| PowerShell 7 | Running the build script | `winget install Microsoft.PowerShell` | `pwsh -v` |
| Git | Committing and pushing the code | `winget install Git.Git` | `git --version` |
| Inno Setup **6** | Making the setup file | `winget install JRSoftware.InnoSetup` | The folder `Inno Setup 6` exists |
| GitHub CLI | Publishing the release | `winget install GitHub.cli` | `gh --version` |

Also needed:

- An internet connection. The first build downloads packages from NuGet.
- A GitHub account that can push to `mohamedbadr/ManualDuplexPrinter` and create releases in it.
- The repository must stay **public**. If it is private, installed copies cannot see new releases.

## 2. One-time setup

1. Install the tools in the table above, then open a **new** terminal so they are found.
2. Sign in to GitHub and follow the prompts (choose GitHub.com, HTTPS, and sign in with the browser):
   ```
   gh auth login
   ```
3. Check that it worked:
   ```
   gh auth status
   ```

## 3. Release steps

### Step 1: Test the changes

```
dotnet build Printer.slnx
dotnet run --project src/ManualDuplexPrinter
```

Go through the parts of the manual test checklist (section 9 of [DOCUMENTATION.md](DOCUMENTATION.md)) that
your changes affect. Select **Microsoft Print to PDF** unless you mean to print on paper.

To try the setup file itself before releasing:

```
pwsh installer/build.ps1 -NoRelease -SameVersion
```

The setup is written to `artifacts\installer\`. Nothing is published and the version number does not change.

### Step 2: Commit and push

The script releases only what is committed and on GitHub.

```
git status
git add -A
git commit -m "Describe the change"
git push
```

Check what `git status` lists before adding it. The repository is public, so anything pushed can be read by
anyone.

### Step 3: Build and publish

```
pwsh installer/build.ps1
```

The script:

1. Takes the version from the project file and raises the last number (1.0.3 becomes 1.0.4).
2. Checks that you are signed in, everything is committed and pushed, and the version is not released yet.
3. Builds the app for x64, x86 and ARM64.
4. Packs them into `artifacts\installer\ManualDuplexPrinter-Setup-<version>.exe`.
5. Publishes the release `v<version>` with that file attached.
6. Saves the new version number in the project file.

**The release is public as soon as step 5 finishes**, and users are offered it the next time they open the app.
It has succeeded when the last line says `Released version <version>`.

### Step 4: Commit the new version number

```
git add src/ManualDuplexPrinter/ManualDuplexPrinter.csproj
git commit -m "Version 1.0.4"
git push
```

Use the number that was just released. Without this commit the next release stops with "uncommitted changes".

### Step 5: Check the release

1. Open the [latest release](https://github.com/mohamedbadr/ManualDuplexPrinter/releases/latest) and check that
   the setup file is attached.
2. Open an installed copy of the previous version. It should offer the update. Accept it, and check the new
   version number in the window's header after the setup finishes.

GitHub writes the release notes automatically. To write your own, edit the release on the releases page.

## 4. Changing the major or minor number

The script only raises the last number. To release, for example, 1.1.0:

1. Set `<Version>1.1.0</Version>` in `src/ManualDuplexPrinter/ManualDuplexPrinter.csproj`.
2. Commit and push.
3. Run `pwsh installer/build.ps1 -SameVersion`.

## 5. Script options

| Command | Publishes | Version used |
|---|---|---|
| `pwsh installer/build.ps1` | Yes | Next number, saved |
| `pwsh installer/build.ps1 -SameVersion` | Yes | The number in the project file |
| `pwsh installer/build.ps1 -NoRelease` | No | Next number, saved |
| `pwsh installer/build.ps1 -NoRelease -SameVersion` | No | The number in the project file |

## 6. If something goes wrong

| Message or problem | What to do |
|---|---|
| `Inno Setup 6 was not found` | Install version 6. The script does not look for other major versions |
| `The GitHub CLI was not found` | Install it, then open a new terminal |
| `Not signed in to GitHub` | `gh auth login` |
| `There are uncommitted changes` | Commit and push (step 2) |
| `The latest commit is not on GitHub` | `git push` |
| `Version x.y.z is already released` | Usually the last version number was not committed, or `-SameVersion` was used by mistake. Check the releases page. A leftover **draft** release with that number also causes this: delete it there |
| `Publish failed` or `Building the installer failed` | Read the error above it, fix, commit, push and run again. No version number is used up |
| `Releasing on GitHub failed` | Check the connection and your access, then run again |
| The released version has a bug | Fix it and release a newer version. Deleting a release does not downgrade users who already updated |
| The app does not offer the update | Check that the release is not a draft or pre-release and has the setup attached. Try **Settings > Check for updates** |

## 7. Good to know

- Version 1.0.3 and earlier cannot check for updates. Those users must download and run the new setup once.
- The setup is not code-signed, so Windows may warn about a downloaded copy: **More info > Run anyway**.
- Do not rename the setup file or the `v<version>` tag, and do not change `AppId` in
  `installer/ManualDuplexPrinter.iss`. The update check and upgrading depend on them.
