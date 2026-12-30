<#
.SYNOPSIS
Genera el instalador de Soundboard en la carpeta «publicar».
.DESCRIPTION
La versión sale de Directory.Build.props. Conserva «publicar\instalador» entre versiones:
con la anterior ahí, las actualizaciones descargan solo lo que ha cambiado.
#>
param(
    [string]$Salida = "$PSScriptRoot\..\publicar",
    # Solo para pruebas: otra versión u otro origen de actualizaciones.
    [string]$Version,
    [string]$OrigenActualizaciones
)
$ErrorActionPreference = 'Stop'
$raiz = Resolve-Path "$PSScriptRoot\.."
$app = "$raiz\src\Soundboard.App"
if (-not $Version) { $Version = ([xml](Get-Content "$raiz\Directory.Build.props")).Project.PropertyGroup.Version }

function Invoke-Paso([string]$nombre, [scriptblock]$orden) {
    Write-Host "== $nombre"
    & $orden
    if ($LASTEXITCODE -ne 0) { throw "Ha fallado: $nombre" }
}

Push-Location $raiz
try {
    $programa = "$Salida\programa"
    if (Test-Path $programa) { Remove-Item $programa -Recurse -Force }
    $opciones = @('-c', 'Release', '-r', 'win-x64', '--self-contained', '-o', $programa, "-p:Version=$Version", '-p:DebugType=none')
    if ($OrigenActualizaciones) { $opciones += "-p:UpdateSource=$OrigenActualizaciones" }
    Invoke-Paso 'Restaurar herramientas' { dotnet tool restore }
    Invoke-Paso "Compilar la versión $Version" { dotnet publish $app @opciones }

    # El identificador no se puede cambiar nunca: es como Velopack reconoce la app instalada.
    $paquete = @('--packId', 'DavidIriondo.Soundboard', '--packTitle', 'Soundboard', '--packAuthors', 'DavidIriondo',
        '--packVersion', $Version, '--packDir', $programa, '--mainExe', 'Soundboard.exe', '--runtime', 'win-x64', '--outputDir', "$Salida\instalador")
    if (Test-Path "$app\Assets\Soundboard.ico") { $paquete += '--icon', "$app\Assets\Soundboard.ico" }
    Invoke-Paso 'Crear el instalador' { dotnet vpk pack @paquete }
    Get-ChildItem "$Salida\instalador" | Select-Object Name, @{ n = 'MB'; e = { [math]::Round($_.Length / 1MB, 1) } } | Format-Table -AutoSize
}
finally { Pop-Location }
