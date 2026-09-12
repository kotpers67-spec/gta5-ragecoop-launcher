$exe = "F:\Projects\GTA5RageCoopLauncher\dist\GTA5RageCoopLauncher.exe"
$dir = "F:\Projects\GTA5RageCoopLauncher\dist"

Write-Host "Testing launch of $exe..."
$p = Start-Process -FilePath $exe -WorkingDirectory $dir -PassThru
Start-Sleep -Seconds 3

Write-Host "Process ID: $($p.Id)"
Write-Host "Has Exited: $($p.HasExited)"
Write-Host "Responding: $($p.Responding)"

if (-not $p.HasExited) {
    Write-Host "SUCCESS: Application is running stably!"
    Stop-Process -Id $p.Id -Force
} else {
    Write-Host "FAILED: Process exited with code $($p.ExitCode)"
    if (Test-Path "$dir\startup.log") {
        Write-Host "Startup log:"
        Get-Content "$dir\startup.log"
    }
    if (Test-Path "$dir\crash.log") {
        Write-Host "Crash log:"
        Get-Content "$dir\crash.log"
    }
}
