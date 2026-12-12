[CmdletBinding()]
param([Parameter(Mandatory)][int]$ProcessId, [int]$Seconds = 5)
$ErrorActionPreference = 'Stop'
if ($Seconds -lt 1 -or $Seconds -gt 30) { throw 'Seconds must be between 1 and 30.' }
$picProcess = Get-Process -Id $ProcessId
if ($picProcess.ProcessName -ne 'Edremy.PicSorter') { throw 'Only the picture sorter test process is allowed.' }
$picCpu = $picProcess.TotalProcessorTime.TotalSeconds
$picClock = [Diagnostics.Stopwatch]::StartNew()
Start-Sleep -Seconds $Seconds
$picProcess.Refresh()
$picElapsed = $picClock.Elapsed.TotalSeconds
$picUsage = 100 * ($picProcess.TotalProcessorTime.TotalSeconds - $picCpu) / $picElapsed
[pscustomobject]@{
    ProcessId = $ProcessId
    SampleSeconds = [math]::Round($picElapsed, 2)
    CpuPercentOfOneCore = [math]::Round($picUsage, 2)
    PrivateMiB = [math]::Round($picProcess.PrivateMemorySize64 / 1MB, 1)
    WorkingSetMiB = [math]::Round($picProcess.WorkingSet64 / 1MB, 1)
} | ConvertTo-Json
if ($picUsage -gt 5) { throw 'Idle CPU exceeded 5% of one core. Ensure no query, animation or operation is in progress.' }
