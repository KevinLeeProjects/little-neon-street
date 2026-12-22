param([switch]$SkipBake,[switch]$CheckDisplay)
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot)
New-Item -ItemType Directory -Force -Path 'Temp','Preview' | Out-Null
if(!$SkipBake){
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /out:Temp\BakeStreet.exe /r:System.Drawing.dll Tools\BakeStreet.cs
if ($LASTEXITCODE -ne 0){throw 'Baker failed'}
& .\Temp\BakeStreet.exe
if ($LASTEXITCODE -ne 0){throw 'Art import failed'}
}
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ /out:Preview\LittleNeonStreet.exe /r:System.Drawing.dll /r:System.Windows.Forms.dll /resource:Assets\Resources\FirstBlock.bytes,FirstBlock.bytes Assets\Scripts\FirstBlock.cs Assets\Scripts\CounterArt.cs Assets\Scripts\KitchenMotion.cs Assets\Scripts\CookArt.cs Assets\Scripts\FoodCart.cs Assets\Scripts\CartEquipment.cs Assets\Scripts\EquipmentUI.cs Assets\Scripts\CartGrowth.cs Assets\Scripts\GrowthUI.cs Assets\Scripts\GroupOrders.cs Assets\Scripts\GroupOrderUI.cs Assets\Scripts\Trading.cs Assets\Scripts\Tutorial.cs Assets\Scripts\SaveMenu.cs Assets\Scripts\SaveFiles.cs Tools\SaveChecks.cs Tools\TradeChecks.cs Tools\CookingChecks.cs Tools\GroupChecks.cs Tools\EquipmentChecks.cs Tools\TutorialChecks.cs Assets\Scripts\ClassicOwner.cs Assets\Scripts\ClassicWardrobe.cs Assets\Scripts\ClassicHair.cs Assets\Scripts\SeoulHair.cs Assets\Scripts\OwnerSprite.cs Assets\Scripts\CharacterEditor.cs /resource:Assets\Resources\Dusk.png,Dusk.png /resource:Assets\Resources\LastTrain.wav,LastTrain.wav Assets\Scripts\PixelArt.cs Assets\Scripts\StartMenu.cs Tools\PreviewDisplay.cs Tools\DisplayChecks.cs Tools\Preview.cs
if ($LASTEXITCODE -ne 0) {throw 'Build failed'}
$test=Start-Process -FilePath .\Preview\LittleNeonStreet.exe -WorkingDirectory (Resolve-Path '.\Preview').Path -WindowStyle Hidden -ArgumentList '--check' -PassThru -Wait
if ($test.ExitCode -ne 0){throw "Test exit $($test.ExitCode)"}
Write-Output 'Preview checks passed'
if($CheckDisplay){
    $test=Start-Process -FilePath .\Preview\LittleNeonStreet.exe -WorkingDirectory (Resolve-Path '.\Temp').Path -WindowStyle Hidden -ArgumentList '--displaycheck' -PassThru -Wait
    Get-Content -LiteralPath '.\Temp\display-test.txt'
    if ($test.ExitCode -ne 0){throw "Display test exit $($test.ExitCode)"}
}
