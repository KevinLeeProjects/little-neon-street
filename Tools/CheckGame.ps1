param([switch]$CheckDisplay,[switch]$Bake,[string]$Editor)
# Run from the project root. Keep the console concise, with full diagnostics in Temp.
$ErrorActionPreference='Stop'
Set-Location (Split-Path $PSScriptRoot)
New-Item -ItemType Directory -Force -Path Temp | Out-Null
$log=Join-Path $PWD 'Temp\game-check.log'
try {
    $argsPreview=@('-NoProfile','-ExecutionPolicy','Bypass','-File','Tools\TestPreview.ps1')
    if(!$Bake){$argsPreview+='-SkipBake'}
    if($CheckDisplay){$argsPreview+='-CheckDisplay'}
    & powershell.exe @argsPreview *> $log
    if($LASTEXITCODE){throw 'Preview check failed'}
    Write-Output ('Preview tests passed'+$(if($CheckDisplay){' including display checks'}))
    $version=((Get-Content ProjectSettings\ProjectVersion.txt -First 1) -split ' ')[1]
    if(!$Editor){
        $Editor=@("E:\Unity\$version\Editor","$env:ProgramFiles\Unity\Hub\Editor\$version\Editor") |
            Where-Object {Test-Path "$_\Data\DotNetSdk\dotnet.exe"} | Select-Object -First 1
    }
    $rsp=Get-ChildItem Library\Bee\artifacts -Recurse -Filter Assembly-CSharp.rsp -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if(!$Editor -or !$rsp){throw 'Missing editor or Unity build response file. Unity compile skipped.'}
    $sdk=Join-Path $Editor 'Data\DotNetSdk'
    $compiler=Get-ChildItem "$sdk\sdk\*\Roslyn\bincore\csc.dll" | Sort-Object FullName -Descending | Select-Object -First 1
    $defs=@(Get-Content $rsp.FullName | Where-Object {$_ -notmatch '^-(out|refout|pdb):|^"Assets/Scripts/'})
    $defs+=Get-ChildItem Assets\Scripts -Filter '*.cs' -Recurse | ForEach-Object {'"'+$_.FullName+'"'}
    $defs+=@('-out:"Temp/Assembly-CSharp.dll"','-warnaserror:UAL0010,UAL0013')
    $defs | Set-Content Temp\verify.rsp -Encoding utf8
    & "$sdk\dotnet.exe" $compiler.FullName '@Temp\verify.rsp' *>> $log
    if($LASTEXITCODE){throw 'Unity compile failed'}
    Write-Output 'Unity compiler and analyzer checks passed'
} catch {
    Get-Content $log -Tail 10
    foreach($err in 'Preview\check-error.log','Temp\display-error.log'){
        if((Test-Path $err) -and (Get-Item $err).LastWriteTime -ge (Get-Item $log).LastWriteTime.AddMinutes(-1)){
            Get-Content $err -First 6
        }
    }
    throw
}
