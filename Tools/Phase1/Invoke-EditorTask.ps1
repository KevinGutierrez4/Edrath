param(
    [Parameter(Mandatory=$true)][string]$Command,
    [Parameter(Mandatory=$true)][ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$RunId
)
$ErrorActionPreference = 'Stop'
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$result = Join-Path $projectRoot ('Docs\Verification\Phase1\' + $RunId + '.json')
$request = Join-Path $projectRoot 'Temp\EdrathPhase1Request.json'
if (Test-Path -LiteralPath $result) { throw 'RunId already has a result. Choose a fresh RunId.' }
if (Test-Path -LiteralPath $request) { throw 'A previous Editor request is still pending.' }
$deadline = [DateTime]::UtcNow.AddMinutes(3)
foreach ($assembly in @('Runtime','Editor')) {
    $sourceRoot = Join-Path $projectRoot ('Assets\Game\Scripts\' + $assembly)
    $latest = Get-ChildItem -LiteralPath $sourceRoot -Filter '*.cs' -Recurse -File |
        Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1
    $binary = Join-Path $projectRoot ('Library\ScriptAssemblies\Edrath.' + $assembly + '.dll')
    while (!(Test-Path -LiteralPath $binary) -or (Get-Item -LiteralPath $binary).LastWriteTimeUtc -lt $latest.LastWriteTimeUtc) {
        if ([DateTime]::UtcNow -gt $deadline) { throw ('Editor has not compiled ' + $assembly + '. Refresh Assets and inspect the Console.') }
        Write-Output ('Waiting for Unity compilation: ' + $assembly)
        Start-Sleep -Seconds 3
    }
}
$payload = @{ command=$Command; runId=$RunId } | ConvertTo-Json -Compress
[IO.File]::WriteAllText($request, $payload, [Text.UTF8Encoding]::new($false))
while (!(Test-Path -LiteralPath $result)) {
    if ([DateTime]::UtcNow -gt $deadline) { throw ('No fresh result for ' + $RunId + '. Inspect the Editor; do not assume success.') }
    Start-Sleep -Seconds 1
}
$report = Get-Content -LiteralPath $result -Raw | ConvertFrom-Json
$report | ConvertTo-Json -Depth 8
if (!$report.success) { throw $report.message }
