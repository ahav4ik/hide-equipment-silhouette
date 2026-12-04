[CmdletBinding()]
param([Parameter(Mandatory = $true)][string]$GamePath)
$ErrorActionPreference = 'Stop'
$game = (Resolve-Path -LiteralPath $GamePath).Path
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$core = Join-Path $game 'BepInEx\core'
$managed = Join-Path $game 'EscapeFromTarkov_Data\Managed'
$assemblies = @('BepInEx.dll', '0Harmony.dll' | ForEach-Object { Join-Path $core $_ })
$assemblies += @('UnityEngine.dll','UnityEngine.CoreModule.dll','UnityEngine.UI.dll','UnityEngine.UIModule.dll','netstandard.dll' | ForEach-Object { Join-Path $managed $_ })
foreach ($assembly in $assemblies) {
    if (!(Test-Path -LiteralPath $assembly -PathType Leaf)) { throw "Missing build reference: $assembly" }
}
$outputDirectory = Join-Path $PSScriptRoot 'artifacts\bin'
$null = New-Item -ItemType Directory -Path $outputDirectory -Force
$references = @($assemblies | ForEach-Object { '/reference:' + $_ })
& $compiler /nologo /codepage:65001 /target:library /optimize+ /warnaserror+ ('/out:' + (Join-Path $outputDirectory 'Codex.HideEquipmentSilhouette.dll')) $references (Join-Path $PSScriptRoot 'src\Plugin.cs')
if ($LASTEXITCODE -ne 0) { throw "Compilation failed with exit code $LASTEXITCODE." }
Get-Item -LiteralPath (Join-Path $outputDirectory 'Codex.HideEquipmentSilhouette.dll')
