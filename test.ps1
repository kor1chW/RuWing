param([string]$Dll = (Join-Path $PSScriptRoot 'dist\RuWing.dll'))
$ErrorActionPreference = 'Stop'
$null = New-Item -ItemType Directory -Force -Path (Join-Path $PSScriptRoot 'dist')
$testExe = Join-Path $PSScriptRoot 'dist\Check.exe'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $compiler /nologo /codepage:65001 "/out:$testExe" (Join-Path $PSScriptRoot 'Tests\Check.cs')
if($LASTEXITCODE -ne 0) {throw 'Failed to build checks'}
& $testExe (Resolve-Path -LiteralPath $Dll).Path
if($LASTEXITCODE -ne 0) {throw 'Translation checks failed'}
