using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Net;
using System.Threading;

sealed class Release {
 public const string Repo="https://github.com/carlosmartinezcsma-droid/PC-Consolizado";
 public static Version Current { get { return new Version(Assembly.GetExecutingAssembly().GetName().Version.ToString(3)); } }
 public Version Version;
 public long Size;
 public string Digest;
 public string Url { get {return Repo+"/releases/download/v"+Version+"/PC-Consolizado-"+Version+"-Portable.zip";} }
 public static Release Verify(string signed){
  if(signed.Length>2048)throw new InvalidDataException();
  var fields=signed.Split('|');
  if(fields.Length!=5 || fields[0]!="PC-Consolizado" || !Regex.IsMatch(fields[1],@"^\d{1,5}\.\d{1,5}\.\d{1,5}$") || !Regex.IsMatch(fields[3],"^[A-F0-9]{64}$"))throw new InvalidDataException();
  using(var key=new RSACryptoServiceProvider(new CspParameters(24)))
  using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("release.pub"))){
   key.PersistKeyInCsp=false;
   key.FromXmlString(reader.ReadToEnd());
   var data=Encoding.ASCII.GetBytes(string.Join("|",fields.Take(4)));
   if(!key.VerifyData(data,CryptoConfig.MapNameToOID("SHA256"),Convert.FromBase64String(fields[4])))throw new InvalidDataException("Firma de actualización incorrecta.");
  }
  var v=new Release{Version=new Version(fields[1]),Size=long.Parse(fields[2]),Digest=fields[3]};
  if(v.Size<=0||v.Size>1800000000L)throw new InvalidDataException();
  return v;
 }
 public void Validate(Stream file){
  if(file.Length!=Size||Hash(file)!=Digest)throw new InvalidDataException("Paquete incorrecto o incompleto.");
  file.Position=0;
 }
 public static string Hash(Stream stream){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");}
}

static class Deploy {
 const string journal=".pc-transaction";
 public static string Safe(string root,string rel){
  var parts=rel.Replace('/','\\').Split('\\');
  string p=Path.GetFullPath(root);
  foreach(string name in parts){
   if(name.Length==0||name.Trim()!=name||name.EndsWith(".")||name.IndexOfAny(Path.GetInvalidFileNameChars())>=0)throw new InvalidDataException("Ruta inválida.");
   p=Path.Combine(p,name);
   if((Directory.Exists(p)||File.Exists(p))&&(File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException("Enlace no admitido: "+name);
  }
  return p;
 }
 public static bool Preserve(string relative){
  var n=relative.Replace('/','\\').ToLowerInvariant();
  if(!n.Contains("\\"))return n.EndsWith(".json")||n.EndsWith(".db")||n.EndsWith(".ini")||n.EndsWith(".log")||n.EndsWith(".config.user");
  if(n.StartsWith(@"multimedia\perfil\")||n.EndsWith(@"\rules.json")||n.EndsWith(@"\config.json")||n.EndsWith(@"\settings.json")||n.EndsWith(".db")||n.EndsWith(".sqlite"))return true;
  return !new[]{"extensions","themes","emulation","resources","locales","localization","templates","multimedia","licenses"}.Contains(n.Split('\\')[0]);
 }
 public static bool IsInstall(string root){
  return File.Exists(Path.Combine(root,"SalaPC.exe"))&&File.Exists(Path.Combine(root,"Playnite.FullscreenApp.exe"))&&File.Exists(Path.Combine(root,@"Multimedia\CouchSala.exe"))&&File.Exists(Path.Combine(root,@"Multimedia\resources\app\src\sala.css"));
 }
 public static Version Installed(string root){
  string path=Safe(root,"version.pc");
  return File.Exists(path)?new Version(File.ReadAllText(path).Trim()):new Version(0,1,0);
 }
 public static bool Busy(string dir){
  string root=Path.GetFullPath(dir).TrimEnd('\\')+"\\";
  foreach(string name in new[]{"Playnite.FullscreenApp","Playnite.DesktopApp","Playnite.BrowserProcess","CouchSala","SalaPad"}){
   foreach(var proc in Process.GetProcessesByName(name))using(proc){
    try{if(proc.MainModule.FileName.StartsWith(root,StringComparison.OrdinalIgnoreCase))return true;}
    catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){return true;}
   }
  }
  return false;
 }
 public static void Clear(string dir){
  if(!Directory.Exists(dir))return;
  if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)throw new IOException("Enlace no admitido.");
  foreach(var file in Directory.GetFiles(dir))File.Delete(file);
  foreach(var sub in Directory.GetDirectories(dir))Clear(sub);
  Directory.Delete(dir);
 }
 public static void Recover(string root){
  string t=Safe(root,journal);
  if(!Directory.Exists(t))return;
  if(!File.Exists(Safe(t,"owned")))throw new IOException("Directorio de actualización ocupado.");
  var ledger=Safe(t,"changes");
  if(!File.Exists(Safe(t,"ok"))&&File.Exists(ledger)){
   foreach(string row in File.ReadAllLines(ledger).Reverse()){
    if(row.Length<3||row[1]!='|')continue;
    var rel=row.Substring(2);if(Preserve(rel))throw new InvalidDataException();
    string to=Safe(root,rel),saved=Safe(t,@"before\"+rel);
    if(row[0]=='R'&&File.Exists(saved))File.Copy(saved,to,true);
    if(row[0]=='N'&&!File.Exists(Safe(t,@"new\"+rel))&&File.Exists(to))File.Delete(to);
   }
   File.WriteAllText(Safe(t,"ok"),"restored");
  }
  Clear(t);
 }
 public static void Apply(Stream file,string dir,Version target,bool manual,IProgress<int> progress){
  if(Busy(dir))throw new IOException("Cierra Playnite y Multimedia de esta instalación y vuelve a intentarlo.");
  Recover(dir);
  var current=Installed(dir);
  if(current>=target)return;
  if(!IsInstall(dir))throw new InvalidDataException("Esta carpeta no corresponde a Sala PC.");
  string t=Safe(dir,journal);Directory.CreateDirectory(t);File.WriteAllText(Safe(t,"owned"),"PC");
  try{
   var changes=new List<string>();
   var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   using(var zip=new ZipArchive(file,ZipArchiveMode.Read,true)){
    int i=0;
    foreach(var e in zip.Entries){
     if(progress!=null&&i++%12==0)progress.Report(i*85/zip.Entries.Count);
     if(e.Name=="")continue;
     string rel=e.FullName.Replace('/','\\');
     if(!seen.Add(rel)||rel.StartsWith(".pc-",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
     if(Preserve(rel)||(!manual&&(rel.Equals("SalaPC.exe",StringComparison.OrdinalIgnoreCase)||rel.Equals("PC Consolizado.exe",StringComparison.OrdinalIgnoreCase))))continue;
     string dest=Safe(dir,rel);
     if(rel.Equals("version.pc",StringComparison.OrdinalIgnoreCase)){
      using(var reader=new StreamReader(e.Open()))if(reader.ReadToEnd().Trim()!=target.ToString())throw new InvalidDataException("Versión incorrecta.");
     }
     if(File.Exists(dest)&&new FileInfo(dest).Length==e.Length){
      using(var old=File.OpenRead(dest))using(var fresh=e.Open())if(Release.Hash(old)==Release.Hash(fresh))continue;
     }
     string staged=Safe(t,@"new\"+rel);
     Directory.CreateDirectory(Path.GetDirectoryName(staged));e.ExtractToFile(staged);
     changes.Add(rel);
    }
   }
   if(!seen.Contains("Consola.dll")||!seen.Contains("version.pc")||!seen.Contains("Playnite.FullscreenApp.exe")||!seen.Contains("SalaPC.exe"))throw new InvalidDataException("Paquete incompleto.");
   if(Busy(dir))throw new IOException("El programa sigue en uso.");
   using(var log=new StreamWriter(Safe(t,"changes"),false,new UTF8Encoding(false))){
    foreach(string rel in changes.OrderBy(n=>n=="version.pc"?2:n=="Consola.dll"?1:0)){
     string dest=Safe(dir,rel),next=Safe(t,@"new\"+rel),old=Safe(t,@"before\"+rel);
     Directory.CreateDirectory(Path.GetDirectoryName(dest));
     bool exists=File.Exists(dest);
     if(exists)Directory.CreateDirectory(Path.GetDirectoryName(old));
     log.WriteLine((exists?"R|":"N|")+rel);log.Flush();((FileStream)log.BaseStream).Flush(true);
     if(exists)File.Replace(next,dest,old);else File.Move(next,dest);
    }
   }
   File.WriteAllText(Safe(t,"ok"),"committed");
   if(progress!=null)progress.Report(100);
  }finally{Recover(dir);}
 }
 public static FileStream Lock(string dir){return File.Open(Safe(dir,".pc-lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}
}
