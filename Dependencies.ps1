$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
function Get-SalaDependency([string]$url,[string]$file,[string]$hash){
 if(!(Test-Path -LiteralPath $file)){Invoke-WebRequest -Uri $url -OutFile $file -UseBasicParsing}
 if((Get-FileHash -LiteralPath $file).Hash -ne $hash){throw "SHA-256 incorrecto para $file"}
}
Get-SalaDependency 'https://github.com/JosefNemec/Playnite/releases/download/10.68/10.68.7z' 'vendor\playnite.7z' 'c452afea2dfe5029ca65f9b81a18db2e2a7087c67031cd9df59e8a64f7eb4d10'
Get-SalaDependency 'https://github.com/electron/electron/releases/download/v45.8.2/electron-v45.8.2-win32-x64.zip' 'vendor\electron.zip' '995589212d0daceb6e37e828dcc565765c343aba9bf2b7acbc4f912c8b1be3b3'
if(Test-Path runtime){throw 'Utiliza una copia limpia del código.'}
New-Item runtime -ItemType Directory|Out-Null
tar.exe -xf vendor\electron.zip -C runtime --exclude "resources/*"
if($LASTEXITCODE){throw 'Fallo al extraer Electron'}
Rename-Item -LiteralPath runtime\electron.exe -NewName CouchSala.exe

