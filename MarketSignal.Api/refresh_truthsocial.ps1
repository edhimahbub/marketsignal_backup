$ErrorActionPreference = 'Continue'
Set-Location $PSScriptRoot

$envPath = Join-Path $PSScriptRoot '.env'
if (Test-Path $envPath) {
    Get-Content $envPath | ForEach-Object {
        if (-not $_ -or $_.Trim().StartsWith('#')) { return }
        $idx = $_.IndexOf('=')
        if ($idx -lt 1) { return }
        $key = $_.Substring(0, $idx).Trim()
        $value = $_.Substring($idx + 1).Trim().Trim('"')
        [System.Environment]::SetEnvironmentVariable($key, $value, 'Process')
    }
}

$fetchSucceeded = $false
$jsonlPath = Join-Path $PSScriptRoot 'trump_posts.jsonl'

try {
    truthbrush statuses realDonaldTrump | Out-File -FilePath $jsonlPath -Encoding unicode
    if ($LASTEXITCODE -eq 0) {
        $fetchSucceeded = $true
    }
}
catch {
    Write-Host "Truthbrush fetch failed, will fall back to cached file: $($_.Exception.Message)"
}

$python = 'py'
$venvPython = Join-Path $PSScriptRoot '.venv\Scripts\python.exe'
if (Test-Path $venvPython) {
    $python = $venvPython
}

& $python truthbrush_ingest_from_file.py
if ($LASTEXITCODE -ne 0) {
    throw 'truthbrush_ingest_from_file.py failed'
}

Write-Host ("Refresh completed. FetchSucceeded=" + $fetchSucceeded)
