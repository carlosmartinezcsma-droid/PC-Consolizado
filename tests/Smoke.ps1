param([string]$OldZip)
$ErrorActionPreference='Stop'
Set-Location (Split-Path $PSScriptRoot)
$csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$v=(Get-Content media\package.json -Raw|ConvertFrom-Json).version
$test="build\Test-$([Guid]::NewGuid().ToString('N').Substring(0,8))"
New-Item $test -ItemType Directory|Out-Null
$ref=@('/resource:setup\release.pub,release.pub','/r:System.IO.Compression.dll','/r:System.IO.Compression.FileSystem.dll','/r:System.Windows.Forms.dll')
& $csc /nologo /platform:x64 /codepage:65001 "/out:$test\Smoke.exe" @ref setup\Update.cs build\Version.cs tests\Smoke.cs
if($LASTEXITCODE){throw 'compile'}
$files=@($test,"dist\PC-Consolizado-$v-Portable.zip",'dist\actualizacion.txt',"dist\PC-Consolizado-$v-Xbox-Beta2.exe")
if($OldZip){$files+=$OldZip}
& ".\$test\Smoke.exe" @files
if($LASTEXITCODE){throw 'Smoke test failed'}
$root="$pwd\$test\upgrade"
Set-Content "$test\Older.cs" '[assembly:System.Reflection.AssemblyVersion("0.1.99.0")]' -Encoding ascii
& $csc /nologo /target:library /codepage:65001 "/out:$root\Consola.dll" @ref setup\Update.cs setup\Xbox.cs setup\Engine.cs "$test\Older.cs"
if($LASTEXITCODE){throw 'test engine'}
Set-Content "$root\version.pc" '0.1.99' -Encoding ascii
$old=(Get-FileHash "$root\config.json").Hash
$cookie=(Get-FileHash "$root\Multimedia\Perfil\ext-browser\Default\Network\Cookies").Hash
$p=Start-Process "$root\PC Consolizado.exe" -ArgumentList '--aplicar' -WorkingDirectory $root -WindowStyle Hidden -Wait -PassThru
if($p.ExitCode -or (Get-Content "$root\version.pc") -ne $v -or (Get-FileHash "$root\config.json").Hash -ne $old -or (Get-FileHash "$root\Multimedia\Perfil\ext-browser\Default\Network\Cookies").Hash -ne $cookie -or (Get-FileHash "$root\Consola.dll").Hash -ne (Get-FileHash build\Salida\Consola.dll).Hash){Get-Content "$root\actualizaciones.log";throw 'auto update failed'}
"OK signed update from previous engine at $test"

