<#
  Builds the standalone Windows player without opening the Unity Editor, then zips it.
  Close the project in Unity first (batch mode cannot open a project that is already open).

  Usage (PowerShell, from the repo root):
    .\tools\build-windows.ps1
    .\tools\build-windows.ps1 -Unity "D:\Unity\6000.7.0f1\Editor\Unity.exe"

  Output:
    Builds\Windows\Awakening.exe            double-click to play (keep the folder together)
    Builds\Awakening-Windows-<version>.zip  the same folder zipped, to copy to another PC
    Builds\build.log                        Unity's log if anything goes wrong
#>
param(
    [string]$Unity = "$env:ProgramFiles\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$builds = Join-Path $root "Builds"
$log = Join-Path $builds "build.log"

if (-not (Test-Path $Unity)) {
    Write-Error "Unity not found at $Unity. Pass -Unity with the path to Unity.exe (Unity Hub > Installs > the gear icon > Show in Explorer)."
}
New-Item -ItemType Directory -Force -Path $builds | Out-Null

Write-Host "Building Awakening for Windows. This takes a few minutes; the first build compiles every shader."
$unityArgs = @(
    "-batchmode", "-quit",
    "-projectPath", "`"$root`"",
    "-buildTarget", "Win64",
    "-executeMethod", "Awakening.EditorTools.WindowsBuild.BuildFromCommandLine",
    "-logFile", "`"$log`""
)
$p = Start-Process -FilePath $Unity -ArgumentList $unityArgs -Wait -PassThru -NoNewWindow
if ($p.ExitCode -ne 0) {
    Write-Host ""
    Select-String -Path $log -Pattern "BUILD FAILED|error CS|Error building" | Select-Object -First 20 | ForEach-Object { Write-Host $_.Line }
    Write-Error "Build failed (exit code $($p.ExitCode)). Full log: $log"
}

$version = (Select-String -Path (Join-Path $root "ProjectSettings\ProjectSettings.asset") -Pattern "^\s*bundleVersion:\s*(.+)$").Matches[0].Groups[1].Value.Trim()
$zip = Join-Path $builds "Awakening-Windows-$version.zip"
if (Test-Path $zip) { Remove-Item $zip }
# Leave out the debug-symbol folder Unity writes beside the player; it is not needed to play.
$stage = Join-Path $env:TEMP "Awakening-zip"
if (Test-Path $stage) { Remove-Item -Recurse -Force $stage }
New-Item -ItemType Directory -Path (Join-Path $stage "Awakening") | Out-Null
Get-ChildItem (Join-Path $builds "Windows") | Where-Object { $_.Name -notlike "*DoNotShip*" } |
    Copy-Item -Destination (Join-Path $stage "Awakening") -Recurse
Compress-Archive -Path (Join-Path $stage "Awakening") -DestinationPath $zip
Remove-Item -Recurse -Force $stage

Write-Host ""
Write-Host "Done."
Write-Host "  Play here:   $(Join-Path $builds 'Windows\Awakening.exe')"
Write-Host "  Copy to PC:  $zip  (unzip, then double-click Awakening\Awakening.exe)"
