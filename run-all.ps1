$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$apiPath = Join-Path $root 'MarketSignal.Api'
$webPath = Join-Path $root 'marketsignal-web'

Write-Host 'Starting TruthSocial ingest loop...' -ForegroundColor Cyan
Start-Process powershell -ArgumentList @(
  '-NoExit',
  '-ExecutionPolicy', 'Bypass',
  '-Command', "Set-Location '$apiPath'; if (Test-Path '.\run_truthsocial_loop.ps1') { .\run_truthsocial_loop.ps1 } else { Write-Host 'run_truthsocial_loop.ps1 not found' -ForegroundColor Red }"
)

Start-Sleep -Seconds 2

Write-Host 'Starting MarketSignal backend on http://localhost:5031 ...' -ForegroundColor Cyan
Start-Process powershell -ArgumentList @(
  '-NoExit',
  '-ExecutionPolicy', 'Bypass',
  '-Command', "Set-Location '$apiPath'; dotnet restore; dotnet run --urls=http://localhost:5031"
)

Start-Sleep -Seconds 6

Write-Host 'Starting MarketSignal frontend...' -ForegroundColor Cyan
Start-Process powershell -ArgumentList @(
  '-NoExit',
  '-ExecutionPolicy', 'Bypass',
  '-Command', "Set-Location '$webPath'; npm install; npm run dev"
)

Write-Host ''
Write-Host 'All launch commands have been started.' -ForegroundColor Green
Write-Host 'Frontend: http://localhost:5173' -ForegroundColor Yellow
Write-Host 'Backend:  http://localhost:5031' -ForegroundColor Yellow
Write-Host ''
Write-Host 'Run this command from PowerShell:' -ForegroundColor Cyan
Write-Host "cd /d $root" -ForegroundColor White
Write-Host "powershell -ExecutionPolicy Bypass -File .\run-all.ps1" -ForegroundColor White
