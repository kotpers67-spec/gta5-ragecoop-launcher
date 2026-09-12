$shortcutPath = "C:\Users\kotpe\OneDrive\Desktop\GTA 5 RageCoop Launcher.lnk"
$ws = New-Object -ComObject WScript.Shell
$sc = $ws.CreateShortcut($shortcutPath)
Write-Host "TargetPath: '$($sc.TargetPath)'"
Write-Host "WorkingDirectory: '$($sc.WorkingDirectory)'"
Write-Host "IconLocation: '$($sc.IconLocation)'"
Write-Host "Target Exists: $(Test-Path $sc.TargetPath)"
