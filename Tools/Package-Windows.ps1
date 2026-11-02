$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$buildRoot = Join-Path $projectRoot 'EchoOfHelheim/Builds/Windows'
$releaseRoot = Join-Path $projectRoot 'Releases'
$versionFile = Join-Path $projectRoot 'EchoOfHelheim/ProjectSettings/ProjectSettings.asset'
$version = ((Select-String -LiteralPath $versionFile -Pattern '^  bundleVersion: (.+)$').Matches[0].Groups[1].Value).Trim()
$required = @('EchoOfHelheim.exe','UnityPlayer.dll','EchoOfHelheim_Data','MonoBleedingEdge','UnityCrashHandler64.exe','D3D12','Lato-OFL.txt')
foreach ($name in $required) {
    if (!(Test-Path -LiteralPath (Join-Path $buildRoot $name))) { throw "Missing release dependency: $name" }
}
Copy-Item -LiteralPath (Join-Path $projectRoot 'Docs/PLAYER_GUIDE.md') -Destination (Join-Path $buildRoot 'README.md')
$files = foreach ($name in ($required + 'README.md')) {
    $item = Get-Item -LiteralPath (Join-Path $buildRoot $name)
    if ($item.PSIsContainer) { Get-ChildItem -LiteralPath $item.FullName -File -Recurse } else { $item }
}
$entries = @($files | Sort-Object FullName | ForEach-Object {
    [ordered]@{path=$_.FullName.Substring($buildRoot.Length + 1).Replace('\','/'); bytes=$_.Length; sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()}
})
$manifest = [ordered]@{product='Echo of Helheim'; version=$version; channel='MVP test release'; platform='Windows x64'; createdUtc=[DateTime]::UtcNow.ToString('o'); hashAlgorithm='SHA-256'; files=$entries}
$manifest | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $buildRoot 'release-manifest.json') -Encoding utf8
New-Item -ItemType Directory -Path $releaseRoot -Force | Out-Null
$zipPath = Join-Path $releaseRoot 'EchoOfHelheim-Windows.zip'
$packagePaths = @($required + 'README.md' + 'release-manifest.json') | ForEach-Object { Join-Path $buildRoot $_ }
Compress-Archive -LiteralPath $packagePaths -DestinationPath $zipPath -Force
$zipHash = (Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash.ToLowerInvariant()
"$zipHash  EchoOfHelheim-Windows.zip" | Set-Content -LiteralPath ($zipPath + '.sha256') -Encoding ascii
[pscustomobject]@{version=$version; files=$entries.Count; zip=$zipPath; bytes=(Get-Item -LiteralPath $zipPath).Length; sha256=$zipHash} | ConvertTo-Json
