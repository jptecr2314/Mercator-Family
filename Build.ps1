#requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$GameDir,
    [Parameter(Mandatory)][string]$CompilerDir,
    [string]$OutputDir = "$PSScriptRoot/out"
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$managed = (Resolve-Path -LiteralPath "$GameDir/NuclearOption_Data/Managed").Path
$core = (Resolve-Path -LiteralPath "$GameDir/BepInEx/core").Path
$csc = (Resolve-Path -LiteralPath "$CompilerDir/csc.exe").Path
$metadata = Get-Content -LiteralPath "$PSScriptRoot/meta.json" -Raw | ConvertFrom-Json
$version = $metadata.artifact.version
$name = 'Mercator-Family.zip'
if ($metadata.artifact.fileName -ne $name -or $version -notmatch '^\d+\.\d+\.\d+(?:\.\d+)?$') {throw 'Invalid package version'}
$plugin = Get-Content -LiteralPath "$PSScriptRoot/src/MercatorVtol/Mercator.cs" -Raw
if (!$plugin.Contains("BepInPlugin(Id, `"Mercator Family`", `"$version`")")) {throw 'Inconsistent plugin version'}
function Test-InputHash([string]$File,[string]$Expected) {
    if ((Get-FileHash -LiteralPath $File -Algorithm SHA256).Hash -ne $Expected) {
        throw "Unexpected build input $File. See BUILD.md for the tested versions."
    }
}
$gameHash=(Get-FileHash -LiteralPath "$managed/Assembly-CSharp.dll" -Algorithm SHA256).Hash
if ($gameHash -notin @(
    '04AF2C0AA7544D3F8502FB5A69D18ABDCC4F261CC26978E0A2918D0FBAFCA915', # 27525286
    '716C1218C0DE83DA54AED06AE0A4919E8BBAD53916B88112AF3E221C90EB73F6'  # 27560655
)) {throw 'Unrecognized Assembly-CSharp.dll. See BUILD.md for the tested Steam builds.'}
Test-InputHash "$core/BepInEx.dll" '780F175821781C14FDC349BF214603B7BAB594AC556AECB1F6679B80248133F0'
Test-InputHash "$core/0Harmony.dll" '1A21CC03424FC82C3DD1346905D16494536B9595AE4162228D99FB7C285C1031'
Test-InputHash $csc 'C9B43DB498213E8E8CA5D7E03A25DEFDDA2031D5E025553B8EB9773F79EBD226'
$out = (New-Item -ItemType Directory -Force -Path $OutputDir).FullName
$zipPath = Join-Path $out $name
if (Test-Path -LiteralPath $zipPath) {throw 'Use a fresh output directory to preserve the existing package'}
$work = (New-Item -ItemType Directory -Force -Path "$out/work").FullName
$refs = @(Get-ChildItem -LiteralPath $managed -File -Filter '*.dll' | Sort-Object Name | ForEach-Object { '/reference:'+$_.FullName })
$refs += "/reference:$core/BepInEx.dll","/reference:$core/0Harmony.dll"
foreach ($asset in 'DeckFinish.png','BatteryPaint.png','BatteryNormal.png','LowerMounts.bin','Sky20.bin','SkyPaint.png','SkyNormal.png','SkyMask.png','SkyWeather.png') {
    $refs += "/resource:$PSScriptRoot/paint/$asset,$asset"
}
foreach ($paint in 'Blade','Cowl','Mantlet','Strut') {
    $refs += "/resource:$PSScriptRoot/paint/$paint.png,AC75.$paint"
}
& $csc /nologo /target:exe /langversion:latest /optimize+ /deterministic+ "/out:$work/BakeFinish.exe" "$PSScriptRoot/tools/BakeFinish.cs"
if ($LASTEXITCODE) {throw 'Receiver paint compiler failed'}
& "$work/BakeFinish.exe" "$work/BuddyFinish.bin"
if ($LASTEXITCODE) {throw 'Receiver paint failed'}
$refs += "/resource:$work/BuddyFinish.bin,BuddyFinish.bin"
& $csc /nologo /target:exe /langversion:latest /optimize+ /deterministic+ "/out:$work/BakePropfan.exe" "$PSScriptRoot/tools/BakePropfan.cs"
if ($LASTEXITCODE) {throw 'Propfan audio compiler failed'}
& "$work/BakePropfan.exe" "$work/Propfan.pcm"
if ($LASTEXITCODE) {throw 'Propfan audio bake failed'}
$refs += "/resource:$work/Propfan.pcm,Propfan.pcm"
$refs += "/resource:$PSScriptRoot/paint/Madgms35.json,AC75.Madgms35"
$src = foreach ($folder in 'MercatorVtol','Receiver','Shared') {
    (Get-ChildItem -LiteralPath "$PSScriptRoot/src/$folder" -File -Filter '*.cs' | Sort-Object Name).FullName
}
$dll = Join-Path $out 'MercatorVTOL.dll'
& $csc /nologo /noconfig /nostdlib+ /target:library /langversion:latest /optimize+ /deterministic+ "/out:$dll" @refs @src
if ($LASTEXITCODE) {throw 'Mercator compilation failed'}
# BepInEx may reuse cached plugin metadata when an update has the previous ZIP timestamp.
# Encode the release in two-second units (DOS ZIP precision) for reproducible upgrades.
$release = [version]$version
if ($release.Minor -ge 1000 -or $release.Build -ge 1000 -or $release.Revision -ge 100) {throw 'Version exceeds ZIP stamp layout'}
$stamp = [DateTimeOffset]::new(2026,12,20,0,0,0,[TimeSpan]::Zero).AddSeconds(
    2.0 * (100 * (1000000.0 * $release.Major + 1000 * $release.Minor + $release.Build) + [Math]::Max(0,$release.Revision)))
# Stored entries avoid differences between Deflate implementations.
$files = [ordered]@{
    'BepInEx/plugins/MercatorVTOL/MercatorVTOL.dll' = $dll
    'README.md' = "$PSScriptRoot/README.md"
    'meta.json' = "$PSScriptRoot/meta.json"
}
$zip = [IO.Compression.ZipFile]::Open($zipPath,[IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($entry in $files.GetEnumerator()) {
        $item = $zip.CreateEntry($entry.Key,[IO.Compression.CompressionLevel]::NoCompression)
        $item.LastWriteTime = $stamp
        $item.ExternalAttributes = 0
        $stream = $item.Open()
        try {
            $bytes = [IO.File]::ReadAllBytes($entry.Value)
            $stream.Write($bytes,0,$bytes.Length)
        } finally {$stream.Dispose()}
    }
} finally {$zip.Dispose()}
# Stop on an incompatible package, including mismatched embedded assets.
& "$PSScriptRoot/Inspect-Package.ps1" -Zip $zipPath -RebuildDir $out | Out-Null
Get-FileHash -LiteralPath $dll,$zipPath -Algorithm SHA256
