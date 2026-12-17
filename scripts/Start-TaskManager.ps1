param(
    [switch]$NoBrowser
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$runDirectory = Join-Path $projectRoot '.run'
$stateFile = Join-Path $runDirectory 'processes.json'
$apiUrl = 'http://localhost:5218'
$clientUrl = 'http://localhost:5173'

function Test-HttpEndpoint {
    param([Parameter(Mandatory)][string]$Url)

    try {
        $response = Invoke-WebRequest -Uri $Url -Method Get -TimeoutSec 2 -UseBasicParsing
        return $response.StatusCode -ge 200 -and $response.StatusCode -lt 500
    }
    catch {
        if ($_.Exception.Response -and [int]$_.Exception.Response.StatusCode -lt 500) {
            return $true
        }
        return $false
    }
}

function Wait-ForEndpoint {
    param(
        [Parameter(Mandatory)][string]$Url,
        [Parameter(Mandatory)][string]$Name,
        [int]$TimeoutSeconds = 90
    )

    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        if (Test-HttpEndpoint -Url $Url) {
            Write-Host "$Name is ready." -ForegroundColor Green
            return
        }
        Start-Sleep -Milliseconds 500
    }
    throw "$Name did not start within $TimeoutSeconds seconds. Check the .run logs."
}

function Stop-NewProcess {
    param([System.Diagnostics.Process]$Process)
    if ($null -ne $Process -and -not $Process.HasExited) {
        Stop-Process -Id $Process.Id -Force -ErrorAction SilentlyContinue
    }
}

$apiProcess = $null
$clientProcess = $null

try {
    Write-Host ''
    Write-Host 'Starting TaskManager...' -ForegroundColor Cyan

    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
        throw '.NET SDK was not found. Install .NET SDK 10 or newer.'
    }
    if (-not (Get-Command node -ErrorAction SilentlyContinue)) {
        throw 'Node.js was not found.'
    }
    $pnpmCommand = Get-Command pnpm.cmd -ErrorAction SilentlyContinue
    if (-not $pnpmCommand) {
        $pnpmCommand = Get-Command pnpm -ErrorAction SilentlyContinue
    }
    if (-not $pnpmCommand) {
        throw 'pnpm was not found. Install it with: npm install -g pnpm@11.25.0'
    }

    New-Item -ItemType Directory -Path $runDirectory -Force | Out-Null

    $clientDirectory = Join-Path $projectRoot 'TaskManager.Client'
    if (-not (Test-Path -LiteralPath (Join-Path $clientDirectory 'node_modules'))) {
        Write-Host 'First start: installing frontend dependencies...'
        Push-Location $clientDirectory
        try {
            & $pnpmCommand.Source install --frozen-lockfile
            if ($LASTEXITCODE -ne 0) {
                throw 'Could not install frontend dependencies.'
            }
        }
        finally {
            Pop-Location
        }
    }

    $apiAlreadyRunning = Test-HttpEndpoint -Url "$apiUrl/openapi/v1.json"
    if ($apiAlreadyRunning) {
        Write-Host 'API is already running.' -ForegroundColor Yellow
    }
    else {
        $apiArguments = @(
            'run',
            '--project', ('"{0}"' -f (Join-Path $projectRoot 'TaskManager.Api\TaskManager.Api.csproj')),
            '--launch-profile', 'http'
        )
        $apiProcess = Start-Process `
            -FilePath 'dotnet' `
            -ArgumentList $apiArguments `
            -WorkingDirectory $projectRoot `
            -WindowStyle Hidden `
            -RedirectStandardOutput (Join-Path $runDirectory 'api-output.log') `
            -RedirectStandardError (Join-Path $runDirectory 'api-error.log') `
            -PassThru
    }

    $clientAlreadyRunning = Test-HttpEndpoint -Url $clientUrl
    if ($clientAlreadyRunning) {
        Write-Host 'Client is already running.' -ForegroundColor Yellow
    }
    else {
        $clientProcess = Start-Process `
            -FilePath $pnpmCommand.Source `
            -ArgumentList @('dev', '--host', 'localhost') `
            -WorkingDirectory $clientDirectory `
            -WindowStyle Hidden `
            -RedirectStandardOutput (Join-Path $runDirectory 'client-output.log') `
            -RedirectStandardError (Join-Path $runDirectory 'client-error.log') `
            -PassThru
    }

    Wait-ForEndpoint -Url "$apiUrl/openapi/v1.json" -Name 'Backend'
    Wait-ForEndpoint -Url $clientUrl -Name 'Website'

    $previousState = if (Test-Path -LiteralPath $stateFile) {
        Get-Content -LiteralPath $stateFile -Raw | ConvertFrom-Json
    } else { $null }
    @{
        ApiProcessId = if ($apiProcess) { $apiProcess.Id } elseif ($previousState) { $previousState.ApiProcessId } else { $null }
        ClientProcessId = if ($clientProcess) { $clientProcess.Id } elseif ($previousState) { $previousState.ClientProcessId } else { $null }
        StartedAt = (Get-Date).ToString('o')
    } | ConvertTo-Json | Set-Content -LiteralPath $stateFile -Encoding utf8

    if (-not $NoBrowser) {
        Start-Process $clientUrl
    }

    Write-Host ''
    Write-Host "TaskManager is open: $clientUrl" -ForegroundColor Green
    Write-Host 'You can close this window. The site will keep running in the background.'
    Write-Host 'Use scripts\Stop-TaskManager.cmd to stop it.'
}
catch {
    Stop-NewProcess -Process $apiProcess
    Stop-NewProcess -Process $clientProcess
    Write-Host ''
    Write-Host "Start error: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host "Logs: $runDirectory" -ForegroundColor Yellow
    exit 1
}
