param(
    [string]$Editor='C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe',
    [switch]$Recreate,
    [switch]$Care,
    [switch]$Words,
    [switch]$Sakura
)
$ErrorActionPreference='Stop'
$project=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$logDir=New-Item -ItemType Directory -Path (Join-Path $project 'Audit') -Force
$careOnly=$Care -or $env:PINK_CARE_ONLY -eq '1'
$branchOnly=$Sakura -or $env:PINK_BRANCH_ONLY -eq '1'
if($branchOnly -and ($Words -or $careOnly)){throw 'Run -Sakura separately.'}
if($Words -and $careOnly){throw 'Run -Words and -Care separately.'}
$method=if ($Words) {'PinkCompanion.EditorTools.WordsValidation.Play'} else {'PinkCompanion.EditorTools.HouseChecks.Run'}
$logName=if ($branchOnly) {'SakuraVerify.log'} elseif ($Words) {'WordsFlow.log'} elseif ($careOnly) {'CareOnlyVerify.log'} else {'CareVerify.log'}
$log=Join-Path $logDir.FullName $logName
$common=@('-batchmode','-force-d3d12','-projectPath',('"'+$project+'"'),'-buildTarget','Android')
if ($Recreate) {
    # A regenerated skinned mesh can keep the previous GPU index buffer in
    # the same Editor process. Always render the saved scene from a fresh load.
    $rebuildLog=Join-Path $logDir.FullName 'CareRecreate.log'
    $rebuildArgs=$common+@('-quit','-executeMethod','PinkCompanion.EditorTools.PinkCompanionSetup.Create','-logFile',('"'+$rebuildLog+'"'))
    $create=Start-Process -FilePath $Editor -ArgumentList $rebuildArgs -PassThru -WindowStyle Hidden -Wait
    if ($create.ExitCode -ne 0 -or !(Select-String -LiteralPath $rebuildLog -SimpleMatch 'COMPANION Scene ready' -Quiet) -or (Select-String -LiteralPath $rebuildLog -Pattern 'Exception:|Shader error in|error CS\d+' -Quiet)){
        throw "Recreation failed. See $rebuildLog"
    }
}
$argsForUnity=$common+@('-executeMethod',$method,'-logFile',('"'+$log+'"'))
$savedCare=$env:PINK_CARE_ONLY
$savedBranch=$env:PINK_BRANCH_ONLY
try {
    if ($Sakura) {$env:PINK_BRANCH_ONLY='1'}
    if ($Care) {$env:PINK_CARE_ONLY='1'}
    $proc=Start-Process -FilePath $Editor -ArgumentList $argsForUnity -PassThru -WindowStyle Hidden -Wait
} finally {
    if ($Care) {$env:PINK_CARE_ONLY=$savedCare}
    if ($Sakura) {$env:PINK_BRANCH_ONLY=$savedBranch}
}
if ($proc.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch 'WARDROBE TEST PASS' -Quiet) -or (Select-String -LiteralPath $log -Pattern 'Exception:|Shader error in|error CS\d+' -Quiet)){
    throw "Wardrobe tests failed. See $log"
}
if ($branchOnly) {
    foreach($test in 'BRANCH night PASS','BRANCH manual outdoor PASS','BRANCH sport gap PASS','BRANCH manual lock PASS','BRANCH sheltered exercise PASS','BRANCH themes PASS'){
        if(!(Select-String -LiteralPath $log -SimpleMatch $test -Quiet)){throw "Missing check $test. See $log"}
    }
} elseif ($Words) {
    foreach($test in 'CHECK Words:','ARM PASS','POM120 PASS','WORDS120 PLAY PASS'){
        if(!(Select-String -LiteralPath $log -SimpleMatch $test -Quiet)){throw "Missing check $test. See $log"}
    }
} elseif ($careOnly) {
    if (!(Select-String -LiteralPath $log -SimpleMatch 'CARE checks passed' -Quiet)) {
        throw "Care checks did not finish. See $log"
    }
} elseif ($env:PINK_SEASON_PREVIEW -eq '1') {
    & python -X utf8 (Join-Path $PSScriptRoot 'check_season_views.py')
    if ($LASTEXITCODE -ne 0) {throw 'Season preview checks failed'}
}
(Select-String -LiteralPath $log -Pattern 'BRANCH |WARDROBE (GPU|TEST|music)|CHECK dialogue UI|CARE (checks passed|full cycle PASS)|TRIP PASS|PHONE PASS|PAGES PASS|HEALTH PASS|CARE (SOFA|MEAL) PASS|SHAWL PASS|MUSIC PASS|CHECK Words:|ARM PASS|POM120 PASS|WORDS120 PLAY PASS').Line
