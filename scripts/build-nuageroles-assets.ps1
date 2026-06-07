param(
    [string]$UnityExe = $env:UNITY_EXE
)

$ErrorActionPreference = "Stop"

$root = Resolve-Path "$PSScriptRoot/.."
$projectPath = Join-Path $root "mods/NuageRoles/assets/unity/NuageRolesAssetBundle"
$logDirectory = Join-Path $projectPath "Logs"
$logFile = Join-Path $logDirectory "build-nuageroles-assets.log"

function Find-UnityExe {
    if ($UnityExe -and (Test-Path -LiteralPath $UnityExe)) {
        return (Resolve-Path -LiteralPath $UnityExe).Path
    }

    $defaultUnity = "C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe"
    if (Test-Path -LiteralPath $defaultUnity) {
        return $defaultUnity
    }

    $editorRoot = "C:\Program Files\Unity\Hub\Editor"
    if (Test-Path -LiteralPath $editorRoot) {
        $candidate = Get-ChildItem -LiteralPath $editorRoot -Recurse -Filter Unity.exe -ErrorAction SilentlyContinue |
            Sort-Object FullName -Descending |
            Select-Object -First 1

        if ($candidate) {
            return $candidate.FullName
        }
    }

    throw "Could not find Unity.exe. Pass -UnityExe or set UNITY_EXE."
}

if (-not (Test-Path -LiteralPath $projectPath)) {
    throw "Unity project not found: $projectPath"
}

New-Item -ItemType Directory -Force -Path $logDirectory | Out-Null
$unity = Find-UnityExe

Remove-Item -LiteralPath $logFile -Force -ErrorAction SilentlyContinue

$arguments = @(
    "-batchmode",
    "-quit",
    "-projectPath",
    "`"$projectPath`"",
    "-executeMethod",
    "NuageRoles.AssetBundles.Editor.NuageRolesAssetBundleBuilder.BuildBundleToModAssetsFolder",
    "-logFile",
    "`"$logFile`""
)

$process = Start-Process -FilePath $unity -ArgumentList $arguments -Wait -PassThru -WindowStyle Hidden
if ($process.ExitCode -ne 0) {
    throw "Unity asset bundle build failed with exit code $($process.ExitCode). See $logFile"
}

$bundlePath = Join-Path $root "mods/NuageRoles/assets/bundles/NuageRoles_assets"
if (-not (Test-Path -LiteralPath $bundlePath)) {
    throw "Unity build completed, but expected bundle was not found: $bundlePath"
}

Write-Host "Built NuageRoles asset bundle: $bundlePath"
