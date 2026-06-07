param(
    [ValidateSet("All", "NuageReport", "NuageRoles")]
    [string]$Mod = "All",

    [switch]$SkipMissingAssets
)

$ErrorActionPreference = "Stop"

$root = Resolve-Path "$PSScriptRoot/.."
$dist = Join-Path $root "dist"
$stageRoot = Join-Path $root "artifacts/package"

function Invoke-DotNet {
    param([Parameter(ValueFromRemainingArguments = $true)][string[]]$Arguments)
    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet $($Arguments -join ' ') failed with exit code $LASTEXITCODE."
    }
}

function Get-ModsToPackage {
    if ($Mod -eq "All" -or $Mod -eq "NuageReport") {
        [pscustomobject]@{
            Name = "NuageReport"
            Project = "mods/NuageReport/src/NuageReport.Plugin/NuageReport.Plugin.csproj"
            Output = "mods/NuageReport/src/NuageReport.Plugin/bin/Release/netstandard2.1"
            DllPattern = "NuageReport*.dll"
            RequiredAssetBundle = $null
            AssetBundleDirectory = $null
        }
    }

    if ($Mod -eq "All" -or $Mod -eq "NuageRoles") {
        [pscustomobject]@{
            Name = "NuageRoles"
            Project = "mods/NuageRoles/src/NuageRoles.Plugin/NuageRoles.Plugin.csproj"
            Output = "mods/NuageRoles/src/NuageRoles.Plugin/bin/Release/netstandard2.1"
            DllPattern = "NuageRoles.Plugin*.dll"
            RequiredAssetBundle = "mods/NuageRoles/assets/bundles/NuageRoles_assets"
            AssetBundleDirectory = "mods/NuageRoles/assets/bundles"
        }
    }
}

New-Item -ItemType Directory -Force $dist | Out-Null
New-Item -ItemType Directory -Force $stageRoot | Out-Null

Push-Location $root
try {
    foreach ($modInfo in Get-ModsToPackage) {
        $modRoot = Join-Path $root "mods/$($modInfo.Name)"
        $manifestPath = Join-Path $modRoot "manifest.json"
        $readmePath = Join-Path $modRoot "README.md"
        $changelogPath = Join-Path $modRoot "CHANGELOG.md"
        $iconPath = Join-Path $modRoot "assets/icon.png"
        $manifest = Get-Content $manifestPath -Raw | ConvertFrom-Json
        $version = $manifest.version_number
        $stage = Join-Path $stageRoot $modInfo.Name
        $out = Join-Path $dist "$($modInfo.Name)-$version.zip"

        foreach ($requiredPath in @($readmePath, $changelogPath, $iconPath)) {
            if (-not (Test-Path $requiredPath)) {
                throw "Required package source file missing for $($modInfo.Name): $requiredPath"
            }
        }

        if ($modInfo.RequiredAssetBundle) {
            $bundlePath = Join-Path $root $modInfo.RequiredAssetBundle
            if (-not (Test-Path $bundlePath)) {
                $message = "Required asset bundle missing for $($modInfo.Name): $bundlePath"
                if ($SkipMissingAssets) {
                    Write-Warning "$message. Skipping package."
                    continue
                }

                throw $message
            }
        }

        Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue
        Remove-Item $out -Force -ErrorAction SilentlyContinue
        New-Item -ItemType Directory -Force $stage | Out-Null

        Invoke-DotNet build (Join-Path $root $modInfo.Project) -c Release

        Copy-Item $iconPath (Join-Path $stage "icon.png")
        Copy-Item $manifestPath (Join-Path $stage "manifest.json")
        Copy-Item $readmePath (Join-Path $stage "README.md")
        Copy-Item $changelogPath (Join-Path $stage "CHANGELOG.md")
        $licensePath = Join-Path $modRoot "LICENSE"
        if (-not (Test-Path $licensePath)) {
            $licensePath = Join-Path $root "LICENSE"
        }

        Copy-Item $licensePath (Join-Path $stage "LICENSE")
        Copy-Item (Join-Path $root "$($modInfo.Output)/$($modInfo.DllPattern)") $stage

        if ($modInfo.AssetBundleDirectory) {
            Get-ChildItem (Join-Path $root $modInfo.AssetBundleDirectory) -File |
                Where-Object { $_.Name -notin @("README.md", ".gitkeep") } |
                Copy-Item -Destination $stage
        }

        Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $out
        Write-Host "Created $out"
    }
}
finally {
    Pop-Location
}
