<#
.SYNOPSIS
Builds the Soundboard installer into the "publish" folder.
.DESCRIPTION
The version comes from Directory.Build.props. Keep "publish\installer" between versions:
with the previous one there, updates only download what has changed.
#>
param(
    [string]$Output = "$PSScriptRoot\..\publish",
    # For testing only: another version or another update source.
    [string]$Version,
    [string]$UpdateSource
)
$ErrorActionPreference = 'Stop'
$root = Resolve-Path "$PSScriptRoot\.."
$project = "$root\src\Soundboard.App"
if (-not $Version) { $Version = ([xml](Get-Content "$root\Directory.Build.props")).Project.PropertyGroup.Version }

function Invoke-Step([string]$name, [scriptblock]$command) {
    Write-Host "== $name"
    & $command
    if ($LASTEXITCODE -ne 0) { throw "Failed: $name" }
}

Push-Location $root
try {
    $appFolder = "$Output\app"
    if (Test-Path $appFolder) { Remove-Item $appFolder -Recurse -Force }
    $options = @('-c', 'Release', '-r', 'win-x64', '--self-contained', '-o', $appFolder, "-p:Version=$Version", '-p:DebugType=none')
    if ($UpdateSource) { $options += "-p:UpdateSource=$UpdateSource" }
    Invoke-Step 'Restore tools' { dotnet tool restore }
    Invoke-Step "Build version $Version" { dotnet publish $project @options }

    # The identifier can never change: it is how Velopack recognizes the installed app.
    $package = @('--packId', 'DavidIriondo.Soundboard', '--packTitle', 'Soundboard', '--packAuthors', 'DavidIriondo',
        '--packVersion', $Version, '--packDir', $appFolder, '--mainExe', 'Soundboard.exe', '--runtime', 'win-x64', '--outputDir', "$Output\installer")
    if (Test-Path "$project\Assets\Soundboard.ico") { $package += '--icon', "$project\Assets\Soundboard.ico" }
    Invoke-Step 'Create the installer' { dotnet vpk pack @package }
    Get-ChildItem "$Output\installer" | Select-Object Name, @{ n = 'MB'; e = { [math]::Round($_.Length / 1MB, 1) } } | Format-Table -AutoSize
}
finally { Pop-Location }
