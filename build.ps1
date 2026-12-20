param([string]$Game = 'C:\Program Files (x86)\Steam\steamapps\common\Nuclear Option',
      [string]$Out = (Join-Path $PSScriptRoot 'dist'))
$ErrorActionPreference = 'Stop'
$managed = Join-Path $Game 'NuclearOption_Data\Managed'
$core = Join-Path $Game 'BepInEx\core'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$null = New-Item -ItemType Directory -Force -Path $Out
$outFile = Join-Path (Resolve-Path -LiteralPath $Out) 'RuWing.dll'
$opts = @('/nologo','/target:library','/optimize+','/codepage:65001','/noconfig','/nostdlib+',"/out:$outFile")
foreach ($name in @('mscorlib','System','System.Core','netstandard','UnityEngine','UnityEngine.UI','UnityEngine.CoreModule','UnityEngine.UIModule','UnityEngine.TextRenderingModule','UnityEngine.IMGUIModule','UnityEngine.TextCoreFontEngineModule','UnityEngine.TextCoreTextEngineModule','Unity.TextMeshPro','UnityEngine.InputLegacyModule','UnityEngine.ScreenCaptureModule','UnityEngine.ImageConversionModule','Assembly-CSharp')) {
    $opts += "/reference:$managed\$name.dll"
}
$opts += "/reference:$core\BepInEx.dll"
$opts += "/reference:$core\0Harmony.dll"
foreach ($folder in 'Fonts','Data') {
    foreach ($item in (Get-ChildItem (Join-Path $PSScriptRoot $folder) -File | Sort-Object Name)) {
        $opts += "/resource:$($item.FullName),$($item.Name)"
    }
}
$opts += (Get-ChildItem (Join-Path $PSScriptRoot 'Code') -Filter '*.cs' -File | Sort-Object Name).FullName
& $compiler @opts
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed' }
Get-FileHash -LiteralPath $outFile -Algorithm SHA256
