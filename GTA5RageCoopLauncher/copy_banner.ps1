$bannerSrc = "C:\Users\kotpe\.gemini\antigravity\brain\f8e28472-5495-4baf-977a-d3be1bde5a69\gta5_ragecoop_launcher_github_banner_1789099722352.jpg"
$projectBanner = "F:\Projects\GTA5RageCoopLauncher\github_banner.jpg"
$desktopBanner = "C:\Users\kotpe\OneDrive\Desktop\gta5_ragecoop_banner.jpg"

if (Test-Path $bannerSrc) {
    Copy-Item -Path $bannerSrc -Destination $projectBanner -Force
    Copy-Item -Path $bannerSrc -Destination $desktopBanner -Force
    Write-Host "Banner successfully copied to project and Desktop."
} else {
    Write-Host "Source banner file not found at: $bannerSrc"
}
