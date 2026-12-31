param(
    [string]$Editor='C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe'
)
$ErrorActionPreference='Stop'
$project=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
if(!(Test-Path -LiteralPath (Join-Path (Split-Path -Parent $Editor) 'Data\PlaybackEngines\AndroidPlayer\UnityEditor.Android.Extensions.dll'))){
    throw 'Unity Android Build Support is missing.'
}
$inventory=Join-Path $PSScriptRoot 'private-assets.txt'
if (Test-Path -LiteralPath $inventory) {
    $missing=@(Get-Content -LiteralPath $inventory -Encoding utf8 | Where-Object {
        -not (Test-Path -LiteralPath (Join-Path $project $_) -PathType Leaf)
    })
    if ($missing.Count) {
        throw "Missing $($missing.Count) private character files. See docs/BUILD.md."
    }
}
$null=New-Item -ItemType Directory -Path (Join-Path $project 'Builds') -Force
$logDir=New-Item -ItemType Directory -Path (Join-Path $project 'Audit') -Force
$log=Join-Path $logDir.FullName 'EveningAndroid.log'
$apk=Join-Path $project 'Builds\PinkCompanion-1.5.0.apk'
$argsForUnity=@('-batchmode','-force-d3d12','-quit','-projectPath',('"'+$project+'"'),'-buildTarget','Android','-executeMethod','PinkCompanion.EditorTools.PinkCompanionSetup.Android','-logFile',('"'+$log+'"'))
$proc=Start-Process -FilePath $Editor -ArgumentList $argsForUnity -PassThru -WindowStyle Hidden -Wait
if ($proc.ExitCode -ne 0 -or !(Test-Path -LiteralPath $apk) -or !(Select-String -LiteralPath $log -Pattern 'COMPANION Android Succeeded' -Quiet)) {
    throw "Build failed. See $log"
}
Get-Item -LiteralPath $apk | Select-Object FullName,Length,LastWriteTime
