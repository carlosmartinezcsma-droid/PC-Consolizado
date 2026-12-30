param([switch]$Test)
$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
$zip='dist\PC-Consolizado-0.2.3-Portable.zip'
if(!(Test-Path $zip)){throw "Compila primero con Build.ps1"}
New-Item -ItemType Directory -Force build |Out-Null
Set-Content build\XboxVersion.cs '[assembly:System.Reflection.AssemblyVersion("0.2.3.0")]' -Encoding ascii
$csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$shared=@('/nologo','/platform:x64','/optimize+','/codepage:65001','setup\Xbox.cs','setup\XboxTrial.cs','setup\Update.cs','build\XboxVersion.cs','/resource:setup\release.pub,release.pub','/r:System.IO.Compression.dll','/r:System.IO.Compression.FileSystem.dll','/r:System.Windows.Forms.dll','/r:System.Web.Extensions.dll')
if($Test){
 & $csc /out:build\XboxTests.exe @shared tests\XboxTests.cs
 if($LASTEXITCODE){throw "Compile tests"}
 & .\build\XboxTests.exe
 if($LASTEXITCODE){throw "Tests failed"}
}
$out='dist\PC-Consolizado-0.2.3-Xbox-Beta3.exe'
& $csc /target:winexe "/out:$out" @shared "/resource:$zip,Sala.zip" /r:System.Drawing.dll /r:Microsoft.CSharp.dll setup\Setup.cs setup\BraveSetup.cs
if($LASTEXITCODE){throw "Compile installer"}
((Get-FileHash $out).Hash.ToLower()+'  '+(Split-Path $out -Leaf)) | Set-Content dist\SHA256-Xbox-Beta3.txt -Encoding ascii
Get-Content dist\SHA256-Xbox-Beta3.txt
