$binDir = "F:\Projects\GTA5RageCoopLauncher\dist"
$exePath = "$binDir\GTA5RageCoopLauncher.exe"

Write-Host "Checking files in $($binDir):"
Get-ChildItem $binDir -Filter "*.pri" | Select-Object Name, Length | Format-Table

$crashLog = "$binDir\crash.log"
$startupLog = "$binDir\startup.log"
if (Test-Path $crashLog) { Remove-Item $crashLog -Force }
if (Test-Path $startupLog) { Remove-Item $startupLog -Force }

Write-Host "Launching $exePath..."
$p = Start-Process -FilePath $exePath -WorkingDirectory $binDir -PassThru

$sw = [System.Diagnostics.Stopwatch]::StartNew()
while (-not $p.HasExited -and $sw.ElapsedMilliseconds -lt 10000) {
    Start-Sleep -Milliseconds 500
}

Write-Host "HasExited: $($p.HasExited) after $($sw.ElapsedMilliseconds) ms. ExitCode: $($p.ExitCode)"

if (-not $p.HasExited) {
    $p.Refresh()
    Write-Host "SUCCESS! Window Title: '$($p.MainWindowTitle)', Handle: 0x$($p.MainWindowHandle.ToString('X')), Responding: $($p.Responding)"
    Stop-Process -Id $p.Id -Force
}

if (Test-Path $startupLog) {
    Write-Host "--- STARTUP LOG ---"
    Get-Content $startupLog
}

if (Test-Path $crashLog) {
    Write-Host "--- CRASH LOG ---"
    Get-Content $crashLog
}




