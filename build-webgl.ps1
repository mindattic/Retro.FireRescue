# Builds the playable web version of Fire Rescue with Unity 7 in batch mode. Output: Build\WebGL (the GitHub Page's game).
param([string]$Unity = "C:\Program Files\Unity\Hub\Editor\7000.0.0b1\Editor\Unity.exe")
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$log = Join-Path $root 'Logs\build-webgl.log'
& $Unity -batchmode -nographics -projectPath $root -buildTarget WebGL -executeMethod FireRescue.EditorTools.BuildScript.BuildWebGL -logFile $log | Out-Null
if ($LASTEXITCODE -ne 0) { Get-Content $log -Tail 40; throw "Unity WebGL build failed ($LASTEXITCODE); see $log" }
Write-Host "Built $(Join-Path $root 'Build\WebGL')"
