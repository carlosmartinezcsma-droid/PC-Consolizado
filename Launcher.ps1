$version=(Get-Content media\package.json -Raw|ConvertFrom-Json).version
if($version -notmatch '^\d+\.\d+\.\d+$'){throw 'Número de versión inválido'}
Set-Content build\Version.cs ('[assembly:System.Reflection.AssemblyVersion("'+$version+'.0")]') -Encoding ascii
$shared=@('setup\Update.cs','build\Version.cs','/resource:setup\release.pub,release.pub','/r:System.IO.Compression.dll','/r:System.IO.Compression.FileSystem.dll','/r:System.Windows.Forms.dll')
Compile-Sala /target:winexe /platform:x64 "/out:$dst\SalaPC.exe" @shared setup\Start.cs
Copy-Item "$dst\SalaPC.exe" "$dst\PC Consolizado.exe"
Compile-Sala /target:library "/out:$dst\Consola.dll" @shared setup\Engine.cs setup\Xbox.cs
Set-Content "$dst\version.pc" $version -Encoding ascii

