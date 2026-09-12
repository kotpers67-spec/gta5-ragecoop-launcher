$lnk = "C:\Users\kotpe\OneDrive\Desktop\GTA 5 RageCoop Launcher.lnk"
Write-Host "Testing launch of shortcut $lnk..."

$p = Start-Process -FilePath $lnk -PassThru
Start-Sleep -Seconds 3

Write-Host "Shortcut process ID: $($p.Id)"
Write-Host "Has Exited: $($p.HasExited)"

# Check if GTA5RageCoopLauncher is running
$appProc = Get-Process -Name "GTA5RageCoopLauncher" -ErrorAction SilentlyContinue
if ($appProc) {
    Write-Host "SUCCESS: GTA5RageCoopLauncher is running via desktop shortcut! PID: $($appProc.Id), Responding: $($appProc.Responding)"
    Stop-Process -Name "GTA5RageCoopLauncher" -Force
} else {
    Write-Host "App process not found after launching shortcut"
}
