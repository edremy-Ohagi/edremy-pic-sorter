[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$picRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$picFixture = Join-Path $picRoot ('.artifacts/tests/tooling-' + [guid]::NewGuid().ToString('N'))
if (-not $picFixture.StartsWith((Join-Path $picRoot '.artifacts/tests') + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'Outside test root' }
for ($picAncestor = $picFixture; $picAncestor; $picAncestor = [IO.Path]::GetDirectoryName($picAncestor)) {
    if ((Test-Path -LiteralPath $picAncestor) -and ((Get-Item -LiteralPath $picAncestor -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw 'Reparse point in fixture path' }
}
$picFake = Join-Path $picFixture 'project'
New-Item -ItemType Directory -Path (Join-Path $picFake 'scripts') -Force | Out-Null
Set-Content -LiteralPath (Join-Path $picFixture '.pic-sorter-test') -Value 'Synthetic tooling fixture'
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'clean.ps1') -Destination (Join-Path $picFake 'scripts/clean.ps1')
$picFiles = @('build/garbage.txt','build/app/data/settings.json','publish/Portable/app.exe','publish/Portable/data/settings.json','packages/release.zip','nuget/package.txt','sdk/dotnet/keep.txt','sdk/downloads/keep.txt')
foreach ($picFile in $picFiles) {
    $picPath = Join-Path $picFake ('.artifacts/' + $picFile)
    New-Item -ItemType Directory -Path ([IO.Path]::GetDirectoryName($picPath)) -Force | Out-Null
    Set-Content -LiteralPath $picPath -Value 'Generated fixture. No user settings or images.'
}
$picClean = Join-Path $picFake 'scripts/clean.ps1'
& $picClean -WhatIf | Out-Null
foreach ($picFile in $picFiles) { if (-not (Test-Path -LiteralPath (Join-Path $picFake ('.artifacts/' + $picFile)))) { throw 'WhatIf changed files' } }
& $picClean | Out-Null
foreach ($picKeep in @('build/app/data/settings.json','publish/Portable/data/settings.json','nuget/package.txt','sdk/dotnet/keep.txt','sdk/downloads/keep.txt')) {
    if (-not (Test-Path -LiteralPath (Join-Path $picFake ('.artifacts/' + $picKeep)))) { throw "Clean removed protected file: $picKeep" }
}
if (Test-Path -LiteralPath (Join-Path $picFake '.artifacts/packages/release.zip')) { throw 'Package not cleaned' }
& $picClean -Dependencies -Sdk -Downloads | Out-Null
foreach ($picGone in @('nuget/package.txt','sdk/dotnet/keep.txt','sdk/downloads/keep.txt')) {
    if (Test-Path -LiteralPath (Join-Path $picFake ('.artifacts/' + $picGone))) { throw "Explicit cleanup failed: $picGone" }
}
$picOutside = Join-Path $picFixture 'must-survive'
New-Item -ItemType Directory -Path $picOutside -Force | Out-Null
Set-Content -LiteralPath (Join-Path $picOutside 'sentinel.txt') -Value 'Must not be followed or deleted'
$picJunction = Join-Path $picFake '.artifacts/build/junction'
New-Item -ItemType Junction -Path $picJunction -Target $picOutside | Out-Null
$picRejected = $false
try { & $picClean | Out-Null } catch { $picRejected = $_.Exception.Message -like '*reparse*' }
if (-not $picRejected -or -not (Test-Path -LiteralPath (Join-Path $picOutside 'sentinel.txt'))) { throw 'Junction protection failed' }
Remove-Item -LiteralPath $picJunction -Force
Write-Host 'PASS: WhatIf; normal cleanup; explicit SDK/cache cleanup; data protection; junction rejection.'
Write-Host "Retained synthetic evidence: $picFixture"
