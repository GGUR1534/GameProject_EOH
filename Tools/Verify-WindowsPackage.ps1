param([switch]$LaunchSmokeTest)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$zipPath = Join-Path $projectRoot 'Releases/EchoOfHelheim-Windows.zip'
$expectedZipHash = ((Get-Content -LiteralPath ($zipPath + '.sha256') -Raw).Trim() -split '\s+')[0]
if ((Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash -ne $expectedZipHash) { throw 'ZIP checksum mismatch' }
$checkRoot = Join-Path $projectRoot ('Artifacts/PackageChecks/' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $checkRoot -Force | Out-Null
Expand-Archive -LiteralPath $zipPath -DestinationPath $checkRoot
$manifest = Get-Content -LiteralPath (Join-Path $checkRoot 'release-manifest.json') -Raw | ConvertFrom-Json
foreach ($entry in $manifest.files) {
    $filePath = [IO.Path]::GetFullPath((Join-Path $checkRoot $entry.path))
    if (!$filePath.StartsWith($checkRoot + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'Invalid manifest path' }
    if (!(Test-Path -LiteralPath $filePath -PathType Leaf)) { throw "Missing file: $($entry.path)" }
    if ((Get-Item -LiteralPath $filePath).Length -ne $entry.bytes -or (Get-FileHash -LiteralPath $filePath -Algorithm SHA256).Hash -ne $entry.sha256) { throw "File mismatch: $($entry.path)" }
}
$actual = @(Get-ChildItem -LiteralPath $checkRoot -File -Recurse | Where-Object Name -ne 'release-manifest.json')
if ($actual.Count -ne $manifest.files.Count) { throw 'Unexpected files in release ZIP' }
$result = [ordered]@{version=$manifest.version; verifiedFiles=$actual.Count; zipHashVerified=$true; extractedPath=$checkRoot; startupTest='not run'}
if ($LaunchSmokeTest) {
    $logPath = Join-Path $checkRoot 'startup.log'
    $gameProcess = Start-Process -FilePath (Join-Path $checkRoot 'EchoOfHelheim.exe') -ArgumentList "-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile `"$logPath`"" -WorkingDirectory $checkRoot -WindowStyle Hidden -PassThru
    try {
        Start-Sleep -Seconds 12
        $gameProcess.Refresh()
        if ($gameProcess.HasExited) { throw "Game exited during startup: $($gameProcess.ExitCode)" }
        $log = Get-Content -LiteralPath $logPath -Raw
        if ($log -notmatch 'Initialize engine version:' -or $log -notmatch 'GfxDevice:' -or $log -notmatch 'Input System') { throw 'Engine, graphics or input startup evidence missing' }
        if ($log -match 'NullReferenceException|MissingReferenceException|DllNotFoundException|TypeLoadException|Failed to load player') { throw 'Startup exception found; inspect startup.log' }
        $result.startupTest = 'Process alive after 12 seconds; engine, graphics and input initialized; no matched startup exceptions'
        $result.startupLog = $logPath
    }
    finally {
        # Only stop the process created by this check; never touch the user's other game/editor instances.
        $gameProcess.Refresh()
        if (!$gameProcess.HasExited) { Stop-Process -Id $gameProcess.Id }
        $gameProcess.Dispose()
    }
}
$result | ConvertTo-Json | Tee-Object -FilePath (Join-Path $projectRoot 'Artifacts/release-verification.json')
