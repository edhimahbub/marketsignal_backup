Set-Location $PSScriptRoot
while ($true) {
    Write-Host ("Starting refresh at " + (Get-Date))
    powershell -ExecutionPolicy Bypass -File .\refresh_truthsocial.ps1
    Write-Host "Sleeping for 15 minutes..."
    Start-Sleep -Seconds 900
}
