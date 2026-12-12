$ErrorActionPreference = 'Stop'
$picRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$picArtifacts = Join-Path $picRoot '.artifacts'
$picDotnet = Join-Path $picArtifacts 'sdk/dotnet/dotnet.exe'
if (-not (Test-Path -LiteralPath $picDotnet)) { throw 'Run scripts/bootstrap.ps1 first.' }
$env:DOTNET_ROOT = Join-Path $picArtifacts 'sdk/dotnet'
$env:DOTNET_CLI_HOME = Join-Path $picArtifacts 'build/tool-state'
$env:NUGET_PACKAGES = Join-Path $picArtifacts 'nuget/packages'
$env:NUGET_HTTP_CACHE_PATH = Join-Path $picArtifacts 'nuget/http'
$env:NUGET_PLUGINS_CACHE_PATH = Join-Path $picArtifacts 'nuget/plugins'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
$env:DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE = '1'
$env:DOTNET_NOLOGO = '1'
$env:TEMP = Join-Path $picArtifacts 'build/tmp'
$env:TMP = $env:TEMP
$env:PICSORTER_TEST_ROOT = Join-Path $picArtifacts 'tests'
foreach ($picDirectory in @($env:DOTNET_CLI_HOME, $env:NUGET_PACKAGES, $env:NUGET_HTTP_CACHE_PATH, $env:NUGET_PLUGINS_CACHE_PATH, $env:TEMP, $env:PICSORTER_TEST_ROOT)) {
    New-Item -ItemType Directory -Path $picDirectory -Force | Out-Null
}
