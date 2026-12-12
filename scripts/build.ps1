[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Debug')
. (Join-Path $PSScriptRoot 'dev-env.ps1')
& $picDotnet build (Join-Path $picRoot 'Edremy.PicSorter.slnx') -c $Configuration
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
