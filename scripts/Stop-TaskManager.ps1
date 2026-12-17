$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$stateFile = Join-Path $projectRoot '.run\processes.json'

if (-not (Test-Path -LiteralPath $stateFile)) {
    Write-Host 'No saved TaskManager processes were found.' -ForegroundColor Yellow
    exit 0
}

$state = Get-Content -LiteralPath $stateFile -Raw | ConvertFrom-Json
$processIds = @($state.ApiProcessId, $state.ClientProcessId) | Where-Object { $null -ne $_ }

foreach ($processId in $processIds) {
    $process = Get-Process -Id $processId -ErrorAction SilentlyContinue
    if ($process) {
        & taskkill.exe /PID $process.Id /T /F | Out-Null
        Write-Host "Stopped process tree $($process.Id)." -ForegroundColor Green
    }
}

Remove-Item -LiteralPath $stateFile -Force
Write-Host 'TaskManager stopped.' -ForegroundColor Green
