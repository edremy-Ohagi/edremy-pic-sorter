[CmdletBinding()]
param()
. (Join-Path $PSScriptRoot 'dev-env.ps1')
$picOutput = Join-Path $picArtifacts 'publish/Edremy.PicSorter-win-x64'
$picPackages = Join-Path $picArtifacts 'packages'
New-Item -ItemType Directory -Path $picOutput, $picPackages -Force | Out-Null
& $picDotnet publish (Join-Path $picRoot 'src/Edremy.PicSorter/Edremy.PicSorter.csproj') -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -p:DebugType=None -o $picOutput
if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }
# Do not include the existing portable data directory when packaging an in-place update.
Add-Type -AssemblyName System.IO.Compression.FileSystem
$picZip = Join-Path $picPackages 'Edremy.PicSorter-win-x64.zip'
$picTemporaryZip = Join-Path $picPackages ('package-' + [guid]::NewGuid().ToString('N') + '.zip')
try {
    $picArchive = [IO.Compression.ZipFile]::Open($picTemporaryZip, [IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($picFile in Get-ChildItem -LiteralPath $picOutput -File -Recurse) {
            $picRelative = [IO.Path]::GetRelativePath($picOutput, $picFile.FullName)
            if (($picRelative -split '[\\/]') -contains 'data') { continue }
            if ($picFile.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Reparse point in publish output.' }
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($picArchive, $picFile.FullName, $picRelative.Replace('\','/'), [IO.Compression.CompressionLevel]::Optimal) | Out-Null
        }
    } finally { $picArchive.Dispose() }
    Move-Item -LiteralPath $picTemporaryZip -Destination $picZip -Force
} finally { if (Test-Path -LiteralPath $picTemporaryZip) { Remove-Item -LiteralPath $picTemporaryZip } }
$picChecksum = Join-Path $picPackages 'Edremy.PicSorter-win-x64.sha256'
$picHash = (Get-FileHash -LiteralPath $picZip -Algorithm SHA256).Hash.ToLowerInvariant()
Set-Content -LiteralPath $picChecksum -Value ($picHash + '  ' + [IO.Path]::GetFileName($picZip)) -Encoding ascii
Get-Item -LiteralPath $picZip | Select-Object FullName, Length
Write-Host "Portable folder: $picOutput"
Write-Host "SHA-256: $picHash"
Write-Host "Checksum file: $picChecksum"
