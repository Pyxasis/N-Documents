param(
    [string]$ServerPath = (Join-Path (Split-Path -Parent $PSScriptRoot) 'scp-sl-server'),
    [switch]$Install
)

$ErrorActionPreference = 'Stop'

$managed = Join-Path $ServerPath 'SCPSL_Data\Managed'
$appData = [Environment]::GetFolderPath([Environment+SpecialFolder]::ApplicationData)
$exiledApi = Join-Path $appData 'SCP Secret Laboratory\LabAPI\dependencies\global\Exiled.API.dll'
$exiledEvents = Join-Path $appData 'EXILED\Plugins\Exiled.Events.dll'
$output = Join-Path $PSScriptRoot 'N-Documents.dll'
$compiler = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$assemblyCSharp = Join-Path $managed 'Assembly-CSharp.dll'
$commandSystem = Join-Path $managed 'CommandSystem.Core.dll'
$mirror = Join-Path $managed 'Mirror.dll'
$unityCore = Join-Path $managed 'UnityEngine.CoreModule.dll'
$unityPhysics = Join-Path $managed 'UnityEngine.PhysicsModule.dll'
$netstandard = Join-Path $managed 'netstandard.dll'
$labApi = Join-Path $managed 'LabApi.dll'

$required = @($exiledApi, $exiledEvents, $assemblyCSharp, $commandSystem, $mirror, $unityCore, $unityPhysics, $netstandard, $labApi)
$missing = $required | Where-Object { -not (Test-Path -LiteralPath $_) }
if ($missing) {
    throw "Missing build dependencies:`n$($missing -join "`n")`nInstall EXILED and pass -ServerPath if your dedicated server is elsewhere."
}

& $compiler /nologo /target:library /optimize+ /out:$output `
    /reference:$exiledApi `
    /reference:$exiledEvents `
    /reference:$assemblyCSharp `
    /reference:$commandSystem `
    /reference:$mirror `
    /reference:$unityCore `
    /reference:$unityPhysics `
    /reference:$netstandard `
    /reference:$labApi `
    (Join-Path $PSScriptRoot 'NDocuments.cs') `
    (Join-Path $PSScriptRoot 'Documents.cs') `
    (Join-Path $PSScriptRoot 'ScpArchive.cs')

if ($LASTEXITCODE -ne 0) { throw "C# compiler failed with exit code $LASTEXITCODE" }

if ($Install) {
    $plugins = Join-Path $appData 'EXILED\Plugins'
    New-Item -ItemType Directory -Force -Path $plugins | Out-Null
    Copy-Item -LiteralPath $output -Destination (Join-Path $plugins 'N-Documents.dll') -Force
    Write-Host "Built and installed $output"
} else {
    Write-Host "Built $output"
}
