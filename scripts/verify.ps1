param(
    [ValidateSet("All", "NuageReport", "NuageRoles")]
    [string]$Mod = "All"
)

$ErrorActionPreference = "Stop"

$root = Resolve-Path "$PSScriptRoot/.."
$solution = Join-Path $root "NuageREPO.sln"

function Invoke-DotNet {
    param([Parameter(ValueFromRemainingArguments = $true)][string[]]$Arguments)
    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet $($Arguments -join ' ') failed with exit code $LASTEXITCODE."
    }
}

function Get-SelectedProjectPaths {
    if ($Mod -eq "All" -or $Mod -eq "NuageReport") {
        Join-Path $root "mods/NuageReport/src/NuageReport.Plugin/NuageReport.Plugin.csproj"
    }

    if ($Mod -eq "All" -or $Mod -eq "NuageRoles") {
        Join-Path $root "mods/NuageRoles/src/NuageRoles.Plugin/NuageRoles.Plugin.csproj"
    }
}

Push-Location $root
try {
    if ($Mod -eq "All") {
        Invoke-DotNet restore $solution
        Invoke-DotNet build $solution -c Release --no-restore
    }
    else {
        foreach ($project in Get-SelectedProjectPaths) {
            Invoke-DotNet restore $project
            Invoke-DotNet build $project -c Release --no-restore
        }
    }

    $testProjects = Get-ChildItem -Path (Join-Path $root "mods") -Recurse -Filter *.Tests.csproj
    foreach ($project in $testProjects) {
        if ($Mod -eq "All" -or $project.FullName -like "*\$Mod\*") {
            Invoke-DotNet test $project.FullName -c Release
        }
    }
}
finally {
    Pop-Location
}
