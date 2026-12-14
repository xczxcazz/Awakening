# Recovering Awakening on a new computer

Everything needed to play and to keep building Awakening lives in this GitHub repository. No file on Sneezy (or any other one PC) is required. Two routes, fastest first.

## Route A: just play (no Unity, about 5 minutes)

1. Sign in to GitHub in a browser and open the repository's **Releases** page (`https://github.com/xczxcazz/Awakening/releases`).
2. Open the newest release and download `Awakening-Windows-<version>.zip` under **Assets**.
3. Right-click the zip > **Extract All**. Keep the extracted `Awakening` folder together.
4. Double-click `Awakening\Awakening.exe`. If Windows SmartScreen says "Windows protected your PC", click **More info > Run anyway** (the build is not code-signed).

Needs Windows 10 or 11, 64-bit. Integrated graphics are fine (tested on an Intel UHD 620 laptop).

## Route B: rebuild from source (Unity, about 1 hour, mostly downloads)

Use this when no release zip fits, or to keep developing.

1. **Get the code.** Either install [GitHub Desktop](https://desktop.github.com/), sign in and clone `xczxcazz/Awakening`, or on the repository page click **Code > Download ZIP** and extract it. (Git LFS is configured but no file uses it yet, so a plain ZIP download is complete.)
2. **Install Unity Hub** from [unity.com/download](https://unity.com/download) and sign in (a free Personal licence is enough).
3. In Unity Hub: **Installs > Install Editor > Unity 6.7 LTS (6000.7.0f1)**. On Windows, Windows Build Support (Mono) is included. If 6000.7.0f1 isn't offered, use the newest 6.7 patch; the project opens on any 6.7.
4. In Unity Hub: **Projects > Add > Add project from disk**, pick the folder, open it. The first open takes 5 to 15 minutes while Unity downloads packages (pinned in `Packages/packages-lock.json`) and builds `Library/`.
5. In the editor menu: **Awakening > Build Windows Player**. The game lands in `Builds/Windows/Awakening.exe`.
   Or, with Unity closed, run `.\tools\build-windows.ps1` in PowerShell from the project folder; it also makes the shareable zip in `Builds/`.

Everything the build needs is committed: all scripts, the seven scenes, materials, URP and quality settings, tuning assets, `.meta` files, `ProjectSettings/` and the package lock. All sound and the yantra are generated in code, so there are no audio or texture files to lose.

## What is not in GitHub (and what that costs)

| Item | Where it lives | If the PC is lost |
| --- | --- | --- |
| Your journey save | `%USERPROFILE%\AppData\LocalLow\Awakening\Awakening\journey.json` | Progress starts over. To carry it, copy that one file to the same path on the new PC. |
| Settings and Mirror Chamber practice visits | Windows registry, `HKCU\Software\Awakening\Awakening` | Defaults return; set them again in Settings. |
| `Library/`, `Builds/`, `Logs/`, `UserSettings/` | Project folder, ignored by git | Unity regenerates them; nothing is lost. |

## Making a new release (for Claude / maintainers)

After a change on `main` that should be playable without Unity: build on a Windows PC with `tools\build-windows.ps1`, then
`gh release create v<version>-<yyyymmdd> Builds\Awakening-Windows-<version>.zip --target main --prerelease --title "Playtest <date>" --notes "Built from main <short sha>"`.
Bump `bundleVersion` in Player Settings when the build changes in a way playtesters should notice.
