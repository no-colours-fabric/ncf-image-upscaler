param([Parameter(Mandatory=$true)][string]$TestRoot)
$ErrorActionPreference='Stop'
$app=Split-Path -Parent $PSScriptRoot
$framework=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319'
$references=@('System.dll','System.Core.dll','System.Xaml.dll','System.Web.Extensions.dll','Microsoft.VisualBasic.dll','System.Xml.dll','System.IO.Compression.dll','System.IO.Compression.FileSystem.dll') | ForEach-Object {Join-Path $framework $_}
$references+=@('WindowsBase.dll','PresentationCore.dll','PresentationFramework.dll') | ForEach-Object {Join-Path $framework ('WPF/'+$_)}
New-Item -ItemType Directory -Path $TestRoot -Force | Out-Null
$env:TEMP=(Resolve-Path -LiteralPath $TestRoot).ProviderPath;$env:TMP=$env:TEMP
$exe=Join-Path $TestRoot 'DiagnosticRegression.exe'
$arguments=@('/nologo','/codepage:65001','/target:exe','/platform:x64','/define:CLOSE_REGRESSION','/main:DiagnosticRegression','/langversion:5',('/out:'+$exe))
$arguments+=$references | ForEach-Object {'/reference:'+$_}
$arguments+=Get-ChildItem -LiteralPath (Join-Path $app 'src') -Filter '*.cs' | ForEach-Object {$_.FullName}
$arguments+=Join-Path $app 'tests/DiagnosticRegression.cs'
Get-ChildItem -LiteralPath (Join-Path $app 'resources/icons') -Filter '*.svg' | ForEach-Object {$arguments+=('/resource:'+$_.FullName+',NCF.Icons.'+$_.Name)}
& (Join-Path $framework 'csc.exe') @arguments
if($LASTEXITCODE -ne 0){throw 'Diagnostic regression compilation failed'}
& $exe (Resolve-Path -LiteralPath $TestRoot).ProviderPath
if($LASTEXITCODE -ne 0){throw 'Diagnostic regression failed'}
