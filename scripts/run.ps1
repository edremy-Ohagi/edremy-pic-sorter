[CmdletBinding()]
param([string]$SourceFolder)
. (Join-Path $PSScriptRoot 'dev-env.ps1')
$picApp = Join-Path $picArtifacts 'build/bin/Edremy.PicSorter/debug/Edremy.PicSorter.exe'
if (-not (Test-Path -LiteralPath $picApp)) { & (Join-Path $PSScriptRoot 'build.ps1') }
if ($SourceFolder) { & $picApp $SourceFolder } else { & $picApp }
