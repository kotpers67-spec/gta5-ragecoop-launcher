$installer = "C:\Users\kotpe\Downloads\GTA5CoopSetup.exe"
$targetDir = "F:\Projects\GTA5RageCoopLauncher\dist\mod_packages"

if (-not (Test-Path $targetDir)) {
    New-Item -ItemType Directory -Path $targetDir -Force | Out-Null
}

Write-Host "Extracting mod packages from $installer to $targetDir..."
$p = Start-Process -FilePath $installer -ArgumentList "/DIR=`"$targetDir`" /VERYSILENT /SUPPRESSMSGBOXES /NORESTART" -PassThru -Wait
Write-Host "Extraction exit code: $($p.ExitCode)"

Get-ChildItem $targetDir | Select-Object Name, Length | Format-Table -AutoSize
