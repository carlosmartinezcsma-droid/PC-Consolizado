$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$fw="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$csc="$fw\csc.exe"
$wpf="$fw\WPF"
function Compile-Sala {
 & $csc /nologo /optimize+ /codepage:65001  @args
 if($LASTEXITCODE){throw 'Falló el compilador'}
}
$game='plugins\LogrosPC'
$play='vendor\playnite.7z'
if((Get-FileHash $play).Hash -ne "c452afea2dfe5029ca65f9b81a18db2e2a7087c67031cd9df59e8a64f7eb4d10"){throw "Playnite incorrecto"}
$dst="build\Salida"
if(Test-Path $dst){throw 'Utiliza una copia limpia para compilar. No empaquetes una sesión de uso.'}
New-Item -ItemType Directory -Force $dst,dist|Out-Null
tar.exe -xf $play -C $dst --exclude "*.mp3" --exclude "*.pdb"
if($LASTEXITCODE){throw 'No se pudo extraer Playnite'}
function Build-Components {
Compile-Sala /target:library /out:build\LogrosPC.dll "/r:$dst\Playnite.SDK.dll" /r:System.Web.Extensions.dll /r:System.Drawing.dll /r:System.Xaml.dll "/r:$wpf\WindowsBase.dll" "/r:$wpf\PresentationCore.dll" "/r:$wpf\PresentationFramework.dll" plugins\LogrosPC\*.cs
Compile-Sala /target:exe /out:build\SalaPad.exe "/r:$wpf\WindowsBase.dll" "/r:$wpf\UIAutomationClient.dll" "/r:$wpf\UIAutomationTypes.dll" media\CouchPad.cs
}
Build-Components
. .\Assemble.ps1

Compile-Sala /target:exe "/out:$dst\Seed.exe" "/r:$dst\LiteDB.dll" setup\Seed.cs
Push-Location $dst
try{& .\Seed.exe;if($LASTEXITCODE){throw 'No se pudo generar el menú'}}finally{Pop-Location}
Move-Item "$dst\Seed.exe" "build\Seed.exe" -Force

Compile-Sala /target:winexe "/out:$dst\SalaPC.exe" /r:System.Windows.Forms.dll setup\Start.cs

. .\Icons.ps1
. .\Package.ps1

