[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$binary = Join-Path $PSScriptRoot 'artifacts\bin\Codex.HideEquipmentSilhouette.dll'
if (!(Test-Path -LiteralPath $binary -PathType Leaf)) { throw 'Run build.ps1 before packaging.' }
$directory = Join-Path $PSScriptRoot 'artifacts\release'
$null = New-Item -ItemType Directory -Path $directory -Force
$output = Join-Path $directory 'HideEquipmentSilhouette-1.0.0.zip'
$staged = Join-Path $directory ('.package-' + [Guid]::NewGuid() + '.zip')
$items = [ordered]@{
    'BepInEx/plugins/Codex.HideEquipmentSilhouette.dll' = $binary
    'BepInEx/plugins/HideEquipmentSilhouette/README.md' = Join-Path $PSScriptRoot 'README.md'
    'BepInEx/plugins/HideEquipmentSilhouette/LICENSE' = Join-Path $PSScriptRoot 'LICENSE'
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
try {
    $archive = [IO.Compression.ZipFile]::Open($staged, [IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($item in $items.GetEnumerator()) {
            $null = [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $item.Value, $item.Key, [IO.Compression.CompressionLevel]::Optimal)
        }
    } finally { $archive.Dispose() }
    [IO.File]::Copy($staged, $output, $true)
} finally {
    if (Test-Path -LiteralPath $staged -PathType Leaf) { Remove-Item -LiteralPath $staged }
}
Get-Item -LiteralPath $output
