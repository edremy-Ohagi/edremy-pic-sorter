[CmdletBinding(SupportsShouldProcess)]
param([switch]$Dependencies, [switch]$Sdk, [switch]$Downloads)
$ErrorActionPreference = 'Stop'
$picRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$picArtifacts = [IO.Path]::GetFullPath((Join-Path $picRoot '.artifacts'))
$picTargets = @('build', 'publish', 'packages')
if ($Dependencies) { $picTargets += 'nuget' }
if ($Sdk) { $picTargets += 'sdk/dotnet' }
if ($Downloads) { $picTargets += 'sdk/downloads' }
function Assert-PicPath([string]$picPath) {
    $picAbsolute = [IO.Path]::GetFullPath($picPath)
    if (-not $picAbsolute.StartsWith($picArtifacts + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw "Outside .artifacts: $picAbsolute" }
    for ($picCurrent = $picAbsolute; $picCurrent; $picCurrent = [IO.Path]::GetDirectoryName($picCurrent)) {
        if ((Test-Path -LiteralPath $picCurrent) -and ((Get-Item -LiteralPath $picCurrent -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw "Refusing reparse point: $picCurrent" }
    }
}
function Remove-PicTree([string]$picPath) {
    Assert-PicPath $picPath
    $picItem = Get-Item -LiteralPath $picPath -Force
    if ($picItem.PSIsContainer) {
        if ($picItem.Name -ieq 'data') { Write-Host "Preserved portable data: $picPath"; return }
        foreach ($picChild in Get-ChildItem -LiteralPath $picPath -Force) { Remove-PicTree $picChild.FullName }
        if (@(Get-ChildItem -LiteralPath $picPath -Force).Count -eq 0 -and $PSCmdlet.ShouldProcess($picPath, 'Remove empty generated directory')) { Remove-Item -LiteralPath $picPath -Force }
    } elseif ($PSCmdlet.ShouldProcess($picPath, 'Remove generated file')) { Remove-Item -LiteralPath $picPath -Force }
}
foreach ($picTarget in $picTargets) {
    $picPath = [IO.Path]::GetFullPath((Join-Path $picArtifacts $picTarget))
    Assert-PicPath $picPath
    if (Test-Path -LiteralPath $picPath) {
        # Validate the tree before deleting the first file. A junction must never be followed.
        foreach ($picEntry in Get-ChildItem -LiteralPath $picPath -Force -Recurse) { Assert-PicPath $picEntry.FullName }
        Remove-PicTree $picPath
    }
}
