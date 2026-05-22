$ErrorActionPreference = 'Stop'

$taskName = 'MarketSignal-TruthSocial-15min'
$scriptPath = Join-Path $PSScriptRoot 'refresh_truthsocial.ps1'

$action = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument "-NoProfile -ExecutionPolicy Bypass -File `"$scriptPath`""
$trigger = New-ScheduledTaskTrigger -Once -At ((Get-Date).AddMinutes(1))
$settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -StartWhenAvailable

$task = New-ScheduledTask -Action $action -Trigger $trigger -Settings $settings
$task.Triggers[0].Repetition = New-ScheduledTaskRepetitionSettings -Interval (New-TimeSpan -Minutes 15) -Duration (New-TimeSpan -Days 365)

Register-ScheduledTask -TaskName $taskName -InputObject $task -Force | Out-Null
Write-Host "Scheduled task created: $taskName"
Write-Host "Runs every 15 minutes using: $scriptPath"
