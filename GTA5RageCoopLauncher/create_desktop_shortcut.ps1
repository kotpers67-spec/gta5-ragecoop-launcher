$targetExe = "F:\Projects\GTA5RageCoopLauncher\dist\GTA5RageCoopLauncher.exe"
$iconPath = "F:\Projects\GTA5RageCoopLauncher\dist\Assets\AppIcon.ico"
$workingDir = "F:\Projects\GTA5RageCoopLauncher\dist"

$desktops = @(
    [Environment]::GetFolderPath("Desktop"),
    "C:\Users\kotpe\OneDrive\Desktop",
    "C:\Users\kotpe\Desktop"
) | Select-Object -Unique | Where-Object { $_ -and (Test-Path $_) }

foreach ($desktop in $desktops) {
    $shortcutPath = Join-Path $desktop "GTA 5 RageCoop Launcher.lnk"
    $ws = New-Object -ComObject WScript.Shell
    $shortcut = $ws.CreateShortcut($shortcutPath)
    $shortcut.TargetPath = $targetExe
    $shortcut.WorkingDirectory = $workingDir
    $shortcut.Description = "GTA 5 RageCoop Launcher (WinUI 3 Native)"
    if (Test-Path $iconPath) {
        $shortcut.IconLocation = $iconPath
    }
    $shortcut.Save()
    Write-Host "Created shortcut at: $shortcutPath"
}
