#requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Zip,
    [ValidatePattern('^[0-9A-Fa-f]{64}$')][string]$ExpectedSha256
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$file = (Resolve-Path -LiteralPath $Zip).Path
$zipHash = (Get-FileHash -LiteralPath $file).Hash
if ($ExpectedSha256 -and $zipHash -ne $ExpectedSha256) {throw 'Unexpected package SHA-256'}
$archive = [IO.Compression.ZipFile]::OpenRead($file)
try {
    $plugin = 'BepInEx/plugins/MercatorVTOL/MercatorVTOL.dll'
    $expected = @('README.md','meta.json',$plugin)
    if ($archive.Entries.Count -ne $expected.Count) {throw 'Unexpected entry count'}
    foreach ($entry in $expected) {
        $item = $archive.GetEntry($entry)
        $limit=16MB
        if ($entry -eq $plugin) {
            foreach ($asset in 'DeckFinish.png','BatteryPaint.png','BatteryNormal.png','LowerMounts.bin','Sky20.bin','SkyPaint.png','SkyNormal.png','SkyMask.png','SkyWeather.png') {
                $limit += (Get-Item -LiteralPath "$PSScriptRoot/paint/$asset").Length
            }
        }
        if (!$item -or $item.Length -lt 1 -or $item.Length -gt $limit) {throw "Missing or invalid entry $entry"}
        $reader = $item.Open()
        try {$hash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($reader))}
        finally {$reader.Dispose()}
        if ($entry -eq $plugin) {$dllHash = $hash}
        elseif ($hash -ne (Get-FileHash -LiteralPath "$PSScriptRoot/$entry").Hash) {throw "$entry differs from source"}
    }
    $meta = Get-Content -LiteralPath "$PSScriptRoot/meta.json" -Raw | ConvertFrom-Json
    if ($meta.id -ne 'jp.nuclearoption.mercatorvtol' -or $meta.artifact.category -ne 'preRelease') {
        throw 'Unexpected plugin identity or release channel'
    }
    [pscustomobject]@{Version=$meta.artifact.version;PackageSHA256=$zipHash;PluginSHA256=$dllHash}
} finally {$archive.Dispose()}
