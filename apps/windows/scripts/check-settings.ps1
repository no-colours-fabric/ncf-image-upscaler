param([Parameter(Mandatory=$true)][string]$TestRoot,[Parameter(Mandatory=$true)][string]$Bundle,[string]$ModelRoot,[switch]$PolicyOnly)
$ErrorActionPreference='Stop'
$app=Split-Path -Parent $PSScriptRoot
$framework=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319'
$references=@('System.dll','System.Core.dll','System.Xaml.dll','System.Web.Extensions.dll','Microsoft.VisualBasic.dll','System.Xml.dll','System.IO.Compression.dll','System.IO.Compression.FileSystem.dll')|ForEach-Object{Join-Path $framework $_}
$references+=@('WindowsBase.dll','PresentationCore.dll','PresentationFramework.dll')|ForEach-Object{Join-Path $framework ('WPF/'+$_)}
New-Item -ItemType Directory -Path $TestRoot -Force|Out-Null
$env:TEMP=(Resolve-Path $TestRoot).ProviderPath;$env:TMP=$env:TEMP
if($PolicyOnly){$ModelRoot=Join-Path (Resolve-Path $TestRoot).ProviderPath 'no-models';New-Item -ItemType Directory -Path $ModelRoot -Force|Out-Null}
if(!$ModelRoot){throw 'Pass a prepared ModelRoot for real inference or use PolicyOnly'}
$exe=Join-Path $TestRoot 'ProcessingSettingsRegression.exe'
$arguments=@('/nologo','/codepage:65001','/target:exe','/platform:x64','/define:CLOSE_REGRESSION,MODELS_REGRESSION,AUTO_PREPARATION_REGRESSION','/main:ProcessingSettingsRegression','/langversion:5',('/out:'+$exe))
$arguments+=$references|ForEach-Object{'/reference:'+$_}
$arguments+=Get-ChildItem (Join-Path $app 'src') -Filter '*.cs'|ForEach-Object{$_.FullName}
$arguments+=Join-Path $app 'tests/ProcessingSettingsRegression.cs'
Get-ChildItem (Join-Path $app 'resources/icons') -Filter '*.svg'|ForEach-Object{$arguments+=('/resource:'+$_.FullName+',NCF.Icons.'+$_.Name)}
& (Join-Path $framework 'csc.exe') @arguments
if($LASTEXITCODE -ne 0){throw 'Processing settings check compile failed'}
$runArgs=@((Resolve-Path $TestRoot).ProviderPath,(Resolve-Path $Bundle).ProviderPath,(Resolve-Path $ModelRoot).ProviderPath)
if($PolicyOnly){$runArgs+='policy-only'}
& $exe @runArgs | Tee-Object -FilePath (Join-Path $TestRoot 'report.txt')
if($LASTEXITCODE -ne 0){throw 'Processing settings check failed'}
