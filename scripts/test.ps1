[CmdletBinding()]
param([switch]$CrossVolume, [switch]$Recycle)
. (Join-Path $PSScriptRoot 'dev-env.ps1')
$picPreviousSecondRoot = $env:PICSORTER_SECOND_TEST_ROOT
$picPreviousRecycle = $env:PICSORTER_ENABLE_RECYCLE_TESTS
try {
    $env:PICSORTER_SECOND_TEST_ROOT = $null
    $env:PICSORTER_ENABLE_RECYCLE_TESTS = $null
    if ($CrossVolume) {
        $picSecondDrive = Get-PSDrive -PSProvider FileSystem | Where-Object {
            $_.Root -ne [IO.Path]::GetPathRoot($picRoot) -and $_.Free -gt 100MB -and ([IO.DriveInfo]::new($_.Root)).DriveType -eq [IO.DriveType]::Fixed
        } | Select-Object -First 1
        if (-not $picSecondDrive) { throw 'No separate fixed drive available for the generated cross-volume fixture.' }
        $env:PICSORTER_SECOND_TEST_ROOT = Join-Path $picSecondDrive.Root '.PicSorterSyntheticTests'
    }
    if ($Recycle) { $env:PICSORTER_ENABLE_RECYCLE_TESTS = '1' }
    & $picDotnet test (Join-Path $picRoot 'tests/Edremy.PicSorter.Tests/Edremy.PicSorter.Tests.csproj') --logger 'console;verbosity=normal'
    if ($LASTEXITCODE -ne 0) { throw 'Tests failed.' }
} finally {
    $env:PICSORTER_SECOND_TEST_ROOT = $picPreviousSecondRoot
    $env:PICSORTER_ENABLE_RECYCLE_TESTS = $picPreviousRecycle
}
