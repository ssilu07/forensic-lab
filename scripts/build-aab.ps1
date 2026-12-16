param(
    [switch]$BumpVersion,
    [string]$UnityPath = ""
)

$ErrorActionPreference = "Stop"
$ProjectRoot = Split-Path -Parent $PSScriptRoot

# 1. Locate Unity Editor
if ([string]::IsNullOrWhiteSpace($UnityPath)) {
    $VersionFile = Join-Path $ProjectRoot "ProjectSettings\ProjectVersion.txt"
    $VersionLine = Get-Content $VersionFile | Where-Object { $_ -match "^m_EditorVersion:\s*(.+)$" } | Select-Object -First 1
    if (-not $VersionLine) {
        throw "Could not detect Unity version from ProjectSettings\ProjectVersion.txt"
    }
    $UnityVersion = ($VersionLine -replace "^m_EditorVersion:\s*", "").Trim()
    $UnityPath = "C:\Program Files\Unity\Hub\Editor\$UnityVersion\Editor\Unity.exe"
}

if (-not (Test-Path $UnityPath)) {
    throw "Unity Editor not found at: $UnityPath. Pass -UnityPath 'C:\path\to\Unity.exe'."
}

# 2. Optionally bump AndroidBundleVersionCode
$SettingsPath = Join-Path $ProjectRoot "ProjectSettings\ProjectSettings.asset"
if ($BumpVersion) {
    $Content = Get-Content $SettingsPath -Raw
    if ($Content -match "AndroidBundleVersionCode:\s*(\d+)") {
        $CurrentCode = [int]$Matches[1]
        $NewCode = $CurrentCode + 1
        $Content = $Content -replace "AndroidBundleVersionCode:\s*\d+", "AndroidBundleVersionCode: $NewCode"
        Set-Content -Path $SettingsPath -Value $Content -NoNewline -Encoding utf8
        Write-Host "Bumped AndroidBundleVersionCode: $CurrentCode -> $NewCode" -ForegroundColor Cyan
    }
}

# 3. Run Unity batchmode build
$LogFile = Join-Path $ProjectRoot "Logs\aab-build.log"
Write-Host "Building signed Android App Bundle (.aab) using Unity..." -ForegroundColor Green
Write-Host "Unity: $UnityPath"
Write-Host "Log:   $LogFile"

$Args = @(
    "-quit",
    "-batchmode",
    "-projectPath", "`"$ProjectRoot`"",
    "-buildTarget", "Android",
    "-executeMethod", "ForensicLab.Editor.AndroidReleaseBuilder.BuildReleaseAab",
    "-logFile", "`"$LogFile`""
)

$Process = Start-Process -FilePath $UnityPath -ArgumentList $Args -Wait -PassThru -NoNewWindow
if ($Process.ExitCode -ne 0) {
    Write-Error "Unity AAB build failed with exit code $($Process.ExitCode). Check $LogFile"
    exit $Process.ExitCode
}

$AabPath = Join-Path $ProjectRoot "Builds\Android\ForensicLab_Release.aab"
if (Test-Path $AabPath) {
    $SizeMB = [math]::Round((Get-Item $AabPath).Length / 1MB, 2)
    Write-Host "`nSUCCESS! Signed AAB ready for Play Store:" -ForegroundColor Green
    Write-Host "  $AabPath ($SizeMB MB)" -ForegroundColor Yellow
} else {
    Write-Error "Build exited 0, but AAB not found at $AabPath"
    exit 1
}
