[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$picRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$picSdkRoot = Join-Path $picRoot '.artifacts/sdk/dotnet'
$picVersion = (Get-Content -LiteralPath (Join-Path $picRoot 'global.json') -Raw | ConvertFrom-Json).sdk.version
$picExe = Join-Path $picSdkRoot 'dotnet.exe'
if (Test-Path -LiteralPath $picExe) {
    & $picExe --list-sdks
    if ($LASTEXITCODE -ne 0) { throw 'Local SDK is not usable.' }
    return
}
$picDownloadRoot = Join-Path $picRoot '.artifacts/sdk/downloads'
New-Item -ItemType Directory -Path $picDownloadRoot -Force | Out-Null
$picMetadata = Invoke-RestMethod -Uri 'https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json'
$picSdks = foreach ($picRelease in $picMetadata.releases) { $picRelease.sdks }
$picSdk = $picSdks | Where-Object { $_.version -eq $picVersion } | Select-Object -First 1
if (-not $picSdk) { throw "SDK $picVersion not found in official metadata." }
$picPackage = $picSdk.files | Where-Object { $_.rid -eq 'win-x64' -and $_.name.EndsWith('.zip') } | Select-Object -First 1
if (-not $picPackage -or ([Uri]$picPackage.url).Host -ne 'builds.dotnet.microsoft.com') { throw 'Unexpected SDK source.' }
$picZip = Join-Path $picDownloadRoot ("dotnet-sdk-$picVersion-win-x64.zip")
if (-not (Test-Path -LiteralPath $picZip)) {
    Write-Host "Downloading official .NET SDK $picVersion to $picZip"
    Invoke-WebRequest -Uri $picPackage.url -OutFile $picZip
}
if ((Get-FileHash -LiteralPath $picZip -Algorithm SHA512).Hash -ne $picPackage.hash) {
    throw "SDK SHA512 mismatch. Preserve and inspect $picZip; no extraction performed."
}
New-Item -ItemType Directory -Path $picSdkRoot -Force | Out-Null
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::ExtractToDirectory($picZip, $picSdkRoot)
& $picExe --list-sdks
if ($LASTEXITCODE -ne 0) { throw 'SDK verification failed.' }
