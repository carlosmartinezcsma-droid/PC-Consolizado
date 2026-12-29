$ErrorActionPreference='Stop'
if(Test-Path "$dst\library\games.db"){throw "La biblioteca ya fue usada"}
if(Get-ChildItem $dst -File -Recurse -Include *.log,*.mp3,*.pdb,*.cookie,*.sqlite,*.csv,*.dmp){throw "Se detectaron datos adicionales"}
Copy-Item README.md "$dst\LEEME.md"
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip='dist\SalaPC-0.1.0-Portable.zip'
[IO.Compression.ZipFile]::CreateFromDirectory("$pwd\$dst","$pwd\$zip",[IO.Compression.CompressionLevel]::Optimal,$false)
Compile-Sala /target:winexe /platform:x64 /out:dist\SalaPC-0.1.0-Setup.exe "/resource:$zip,Sala.zip" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:Microsoft.CSharp.dll setup\Setup.cs
Get-ChildItem dist\*.exe,dist\*.zip|ForEach-Object {((Get-FileHash $_.FullName).Hash.ToLower()+'  '+$_.Name)}|Set-Content dist\SHA256SUMS.txt -Encoding ascii

