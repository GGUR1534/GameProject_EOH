param([string]$EditorData = 'C:/Program Files/Unity/Hub/Editor/6000.0.33f1/Editor/Data')
$ErrorActionPreference = 'Stop'
$taskRoot = Split-Path -Parent $PSScriptRoot
$artifactDir = Join-Path $taskRoot 'Artifacts'
New-Item -ItemType Directory -Force $artifactDir | Out-Null
$referenceDirs = @(
    "$EditorData/NetStandard/ref/2.1.0",
    "$EditorData/Managed/UnityEngine",
    "$EditorData/Resources/PackageManager/ProjectTemplates/libcache/com.unity.template.3d-cross-platform-17.0.11/ScriptAssemblies"
)
$refs = foreach ($dir in $referenceDirs) { Get-ChildItem -LiteralPath $dir -Filter '*.dll' }
$lines = @('/nologo', '/target:library', '/nostdlib+', '/langversion:9', '/define:UNITY_EDITOR,UNITY_6000_0_OR_NEWER', ('/out:"' + $artifactDir + '/Helheim.CompileCheck.dll"'))
$lines += $refs | ForEach-Object { '/reference:"' + $_.FullName + '"' }
$lines += Get-ChildItem -LiteralPath "$taskRoot/EchoOfHelheim/Assets/Helheim" -Filter '*.cs' -Recurse | ForEach-Object { '"' + $_.FullName + '"' }
$response = Join-Path $artifactDir 'unity-compile.rsp'
Set-Content -LiteralPath $response -Value $lines
$sdk = (dotnet --list-sdks | Select-Object -Last 1) -replace '^([^ ]+).*$', '$1'
$csc = Join-Path 'C:/Program Files/dotnet/sdk' "$sdk/Roslyn/bincore/csc.dll"
dotnet $csc "@$response"
if ($LASTEXITCODE -ne 0) { throw 'Unity source compilation failed.' }
Write-Output 'All Helheim runtime and editor C# sources compiled against installed Unity assemblies.'
