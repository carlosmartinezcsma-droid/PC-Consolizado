param([switch]$Initialize)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$name='PCConsolizado.Release.v1'
$pub='setup\release.pub'
if(![Security.Cryptography.CngKey]::Exists($name)){
 if(!$Initialize -or (Test-Path $pub)){throw 'Falta la clave de publicación original en el perfil de Windows.'}
 $opt=[Security.Cryptography.CngKeyCreationParameters]::new()
 $opt.ExportPolicy=[Security.Cryptography.CngExportPolicies]::None
 $opt.KeyUsage=[Security.Cryptography.CngKeyUsages]::Signing
 $opt.Parameters.Add([Security.Cryptography.CngProperty]::new('Length',[BitConverter]::GetBytes([int]3072),[Security.Cryptography.CngPropertyOptions]::None))
 $key=[Security.Cryptography.CngKey]::Create([Security.Cryptography.CngAlgorithm]::Rsa,$name,$opt)
}else{$key=[Security.Cryptography.CngKey]::Open($name)}
$rsa=[Security.Cryptography.RSACng]::new($key)
try{
 $xml=$rsa.ToXmlString($false)
 if($Initialize -and !(Test-Path $pub)){[IO.File]::WriteAllText("$pwd\$pub",$xml)}
 if($xml -cne [IO.File]::ReadAllText("$pwd\$pub")){throw 'La clave local no corresponde al proyecto.'}
 if($Initialize){'Clave de firma disponible. Solo se exportó la parte pública.';return}
 $version=(Get-Content media\package.json -Raw|ConvertFrom-Json).version
 $zip=Get-Item "dist\PC-Consolizado-$version-Portable.zip"
 $sum=(Get-FileHash -LiteralPath $zip.FullName).Hash
 $record="PC-Consolizado|$version|$($zip.Length)|$sum"
 $sig=$rsa.SignData([Text.Encoding]::ASCII.GetBytes($record),[Security.Cryptography.HashAlgorithmName]::SHA256,[Security.Cryptography.RSASignaturePadding]::Pkcs1)
 [IO.File]::WriteAllText("$pwd\dist\actualizacion.txt",$record+'|'+[Convert]::ToBase64String($sig),[Text.Encoding]::ASCII)
 Get-ChildItem dist\*.exe,dist\*.zip,dist\actualizacion.txt|ForEach-Object {((Get-FileHash $_.FullName).Hash.ToLower()+'  '+$_.Name)}|Set-Content dist\SHA256SUMS.txt -Encoding ascii
}finally{$rsa.Dispose();$key.Dispose()}
