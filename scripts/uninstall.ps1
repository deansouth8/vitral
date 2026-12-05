param(
    [string]$InstallDir = "",
    [switch]$KeepSensorService,
    [switch]$Silent
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($InstallDir)) {
    $InstallDir = Split-Path -Parent $MyInvocation.MyCommand.Path
}
$InstallDir = [System.IO.Path]::GetFullPath($InstallDir)

if (-not $Silent) {
    $confirm = Read-Host "Uninstall Vitral from '$InstallDir'? [y/N]"
    if ($confirm -notmatch '^[Yy]') {
        Write-Host "Cancelled."
        exit 0
    }
}

Get-Process -Name "Vitral" -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500

# Remove startup entry
Remove-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run" -Name "Vitral" -ErrorAction SilentlyContinue

# Remove shortcuts
Remove-Item (Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs\Vitral.lnk") -Force -ErrorAction SilentlyContinue
Remove-Item (Join-Path ([Environment]::GetFolderPath("Desktop")) "Vitral.lnk") -Force -ErrorAction SilentlyContinue

# Remove CPU sensor service if installed
$exePath = Join-Path $InstallDir "Vitral.exe"
$serviceHostExe = if (Test-Path (Join-Path $InstallDir "current\Vitral.exe")) { Join-Path $InstallDir "current\Vitral.exe" } else { $exePath }
if (-not $KeepSensorService -and (Test-Path $serviceHostExe)) {
    $svc = Get-CimInstance Win32_Service -Filter "Name='VitralSensores'" -ErrorAction SilentlyContinue
    if ($svc) {
        Write-Host "Removing Vitral CPU sensor service (please approve UAC if prompted)..." -ForegroundColor Cyan
        try {
            Start-Process -FilePath $serviceHostExe -ArgumentList "--servicio", "quitar" -Verb RunAs -Wait | Out-Null
        } catch {
            Write-Warning "Could not remove VitralSensores service: $($_.Exception.Message)"
        }
    }
}

Write-Host "Removed Vitral startup entry and shortcuts." -ForegroundColor Green
Write-Host "Note: Your themes and settings are preserved in $env:APPDATA\Vitral."
if (Test-Path $exePath) {
    Start-Process -FilePath "cmd.exe" -ArgumentList "/c timeout /t 2 /nobreak >nul & rmdir /s /q `"$InstallDir`"" -WindowStyle Hidden
    Write-Host "Removing install folder: $InstallDir" -ForegroundColor Green
}
