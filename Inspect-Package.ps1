#requires -Version 7.2
# Inspect managed metadata and embedded bytes without loading the plugin.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Zip,
    [Parameter(Mandatory)][string]$RebuildDir
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$zipFile=(Resolve-Path -LiteralPath $Zip).Path
$built=(Resolve-Path -LiteralPath $RebuildDir).Path
$meta=Get-Content -LiteralPath "$PSScriptRoot/meta.json" -Raw | ConvertFrom-Json
$expected=(Get-FileHash -LiteralPath "$built/$($meta.artifact.fileName)").Hash
$verified=& "$PSScriptRoot/Test-Package.ps1" -Zip $zipFile -ExpectedSha256 $expected
if ($verified.PluginSHA256 -ne (Get-FileHash -LiteralPath "$built/MercatorVTOL.dll").Hash) {throw 'Different DLL'}
$archive=[IO.Compression.ZipFile]::OpenRead($zipFile)
$stream=[IO.MemoryStream]::new()
try {
    $entry=$archive.GetEntry('BepInEx/plugins/MercatorVTOL/MercatorVTOL.dll').Open()
    try { $entry.CopyTo($stream) } finally { $entry.Dispose() }
    $stream.Position=0
    $pe=[Reflection.PortableExecutable.PEReader]::new($stream)
    try {
        $md=[Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe)
        $identity=$md.GetAssemblyDefinition()
        if ($md.GetString($identity.Name) -cne 'MercatorVTOL' -or
            $identity.Version -ne [version]($meta.artifact.version -replace '^([0-9]+[.][0-9]+[.][0-9]+)$','${1}.0')) {throw 'Assembly identity mismatch'}
        $directory=$pe.PEHeaders.CorHeader.ResourcesDirectory
        $contents=$pe.GetSectionData($directory.RelativeVirtualAddress)
        $resources=[ordered]@{}
        $maps=[ordered]@{Body=512; Shell=256; Steel=128; Slide=256; Seal=128; BoomPaint=512; BoomStock=512; BoomPiston=256; BoomMark=128; Cloth=128; Hose=128}
        $inputs=@{'AC75.Madgms35'="$PSScriptRoot/paint/Madgms35.json";'BuddyFinish.bin'="$built/work/BuddyFinish.bin"}
        $inputs["Propfan.pcm"]="$built/work/Propfan.pcm"
        foreach ($paint in 'Blade','Cowl','Mantlet','Strut') { $inputs["AC75.$paint"]="$PSScriptRoot/paint/$paint.png" }
        foreach ($asset in 'DeckFinish.png','BatteryPaint.png','BatteryNormal.png','LowerMounts.bin','Sky20.bin','SkyPaint.png','SkyNormal.png','SkyMask.png','SkyWeather.png') { $inputs[$asset]="$PSScriptRoot/paint/$asset" }
        foreach ($token in $md.ManifestResources) {
            $row=$md.GetManifestResource($token)
            $name=$md.GetString($row.Name)
            if (!$row.Implementation.IsNil -or $name -cnotin $inputs.Keys -or $resources.Contains($name)) {
                throw "Unexpected resource $name"
            }
            $reader=$contents.GetReader([int]$row.Offset,$directory.Size-[int]$row.Offset)
            $length=$reader.ReadInt32()
            if ($length -le 0 -or $length -gt $reader.RemainingBytes) {throw 'Resource extent mismatch'}
            $bytes=$reader.ReadBytes($length)
            $hash=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))
            if ($hash -ne (Get-FileHash -LiteralPath $inputs[$name]).Hash) {throw "Resource mismatch $name"}
            if ($name -ceq 'AC75.Madgms35') {
                $parts = [Text.Encoding]::UTF8.GetString($bytes) | ConvertFrom-Json
                if ($parts.Count -ne 7) {throw 'Unexpected MADGMS elevation assembly'}
                foreach ($part in $parts) {
                    $n = $part.vertices.Count / 3
                    if ($part.kind -cne 'pitch' -or $part.vertices.Count % 3 -or $part.normals.Count -ne 3*$n -or
                        $part.uv.Count -ne 2*$n -or $part.triangles.Count % 3 -or
                        @($part.triangles | Where-Object {$_ -lt 0 -or $_ -ge $n}).Count) {throw 'Invalid MADGMS part'}
                }
            }
            if ($name -ceq 'BuddyFinish.bin') {
                $source=[IO.MemoryStream]::new($bytes,$false)
                $z=[IO.Compression.DeflateStream]::new($source,[IO.Compression.CompressionMode]::Decompress)
                $br=[IO.BinaryReader]::new($z)
                try {
                    if ($br.ReadInt32() -ne $maps.Count) {throw 'Unexpected map count'}
                    foreach ($map in $maps.Keys) {
                        $n=$maps[$map]
                        if ($br.ReadString() -cne $map -or $br.ReadInt32() -ne $n) {throw 'Unknown material'}
                        foreach ($channel in 'color','normal','mask') {
                            if ($br.ReadBytes(4*$n*$n).Length -ne 4*$n*$n) {throw "Incomplete $map $channel"}
                        }
                    }
                    if ($z.ReadByte() -ne -1) {throw 'Extra receiver data'}
                } finally {$br.Dispose(); $z.Dispose(); $source.Dispose()}
            }
            if ($name -ceq 'Propfan.pcm') {
                $br=[IO.BinaryReader]::new([IO.MemoryStream]::new($bytes,$false))
                try {
                    if ($br.ReadInt32() -ne 24000 -or $br.ReadInt32() -ne 96000) {throw 'Unexpected audio format'}
                    foreach ($clip in 'Rotor','Cabin','Core','Wash','Hull','Far') {
                        if ($br.ReadString() -cne $clip -or $br.ReadBytes(192000).Length -ne 192000) {throw "Invalid clip $clip"}
                    }
                    if ($br.BaseStream.Position -ne $length) {throw 'Extra audio data'}
                } finally {$br.Dispose()}
            }
            $resources[$name]=[ordered]@{bytes=$length;sha256=$hash}
        }
        if ($resources.Count -ne $inputs.Count) {throw 'Missing resource'}
        [pscustomobject][ordered]@{ id=$meta.id;version=$verified.Version;assembly=$identity.Version.ToString()
            packageSHA256=$verified.PackageSHA256;pluginSHA256=$verified.PluginSHA256
            entries=@($archive.Entries.FullName);resources=$resources;receiverMaterials=$maps }
    } finally { $pe.Dispose() }
} finally { $stream.Dispose();$archive.Dispose() }
