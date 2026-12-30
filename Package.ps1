$ErrorActionPreference='Stop'
if(Test-Path "$dst\library\games.db"){throw "La biblioteca ya fue usada"}
if(Get-ChildItem $dst -File -Recurse -Include *.log,*.mp3,*.pdb,*.cookie,*.sqlite,*.csv,*.dmp,*.pfx,*.pem,*.key){throw "Se detectaron datos adicionales"}
Copy-Item LEEME.md "$dst\LEEME.md"
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip="dist\PC-Consolizado-$version-Portable.zip"
[IO.Compression.ZipFile]::CreateFromDirectory("$pwd\$dst","$pwd\$zip",[IO.Compression.CompressionLevel]::Optimal,$false)
Compile-Sala /target:winexe /platform:x64 "/out:dist\PC-Consolizado-$version-Xbox-Beta3.exe" "/resource:$zip,Sala.zip" @shared /r:System.Drawing.dll /r:Microsoft.CSharp.dll /r:System.Web.Extensions.dll setup\Setup.cs setup\BraveSetup.cs setup\Xbox.cs setup\XboxTrial.cs
Get-ChildItem dist\*.exe,dist\*.zip|ForEach-Object {((Get-FileHash $_.FullName).Hash.ToLower()+'  '+$_.Name)}|Set-Content dist\SHA256SUMS.txt -Encoding ascii
