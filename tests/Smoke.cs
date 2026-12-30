using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Linq;
using System.Text;
using System.Collections.Generic;
class Smoke {
 static void Assert(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("OK "+name);}
 static string Hash(string path){using(var s=File.OpenRead(path))return Release.Hash(s);}
 static void Fixture(string root){
  foreach(string file in new[]{"SalaPC.exe","Playnite.FullscreenApp.exe","Multimedia/CouchSala.exe","Multimedia/resources/app/src/sala.css","config.json","fullscreenConfig.json","library/games.db","ExtensionsData/example/settings.json","Multimedia/Perfil/Local State","Multimedia/Perfil/BraveWeb/Default/Network/Cookies","Multimedia/Perfil/ext-browser/Default/Network/Cookies","Multimedia/Perfil/Crunchyroll/Default/Preferences","Multimedia/resources/app/config.json","Themes/custom/test.txt"}){
   string path=Path.Combine(root,file);Directory.CreateDirectory(Path.GetDirectoryName(path));
   if(!File.Exists(path)||file.EndsWith("config.json")||file.EndsWith("Config.json"))File.WriteAllText(path,"test-"+Guid.NewGuid());
  }
 }
 static Dictionary<string,string> Data(string root){
  return Directory.GetFiles(root,"*",SearchOption.AllDirectories).Where(x=>Deploy.Preserve(x.Substring(root.Length+1))||x.EndsWith("test.txt")).ToDictionary(x=>x,Hash);
 }
 static void Main(string[] args){
  try{Tests(args);}catch(Exception e){Console.Error.WriteLine(e);Environment.Exit(1);}
 }
 static void Tests(string[] args){
  string target=Path.GetFullPath(args[0]),zip=Path.GetFullPath(args[1]),manifest=Path.GetFullPath(args[2]);
  string record=File.ReadAllText(manifest);
  var rel=Release.Verify(record);
  using(var stream=File.OpenRead(zip))rel.Validate(stream);
  Assert(rel.Version==Release.Current,"signature and package");
  bool invalid=false;
  try{Release.Verify(record.Replace("|"+rel.Version+"|","|9.8.7|"));}catch(InvalidDataException){invalid=true;}
  Assert(invalid,"tampered version refused");
  string path=Path.Combine(target,"rollback");Directory.CreateDirectory(path);Fixture(path);
  File.WriteAllText(Path.Combine(path,"Consola.dll"),"previous");
  using(var test=new MemoryStream()){
   using(var z=new ZipArchive(test,ZipArchiveMode.Create,true)){
    foreach(string file in new[]{"alpha.dat","SalaPC.exe","Playnite.FullscreenApp.exe","config.json","library/games.db","Multimedia/Perfil/Local State","Multimedia/Perfil/BraveWeb/Default/Network/Cookies","Consola.dll","version.pc"}){
     using(var sw=new StreamWriter(z.CreateEntry(file).Open()))sw.Write(file=="version.pc"?Release.Current.ToString():"changed");
    }
   }
   test.Position=0;bool failed=false;
   var old=Hash(Path.Combine(path,"Playnite.FullscreenApp.exe"));
   using(var locked=File.Open(Path.Combine(path,"Consola.dll"),FileMode.Open,FileAccess.Read,FileShare.Read)){
    try{Deploy.Apply(test,path,rel.Version,false,null);}catch(IOException){failed=true;}
   }
   Assert(failed&&!File.Exists(Path.Combine(path,"alpha.dat"))&&Hash(Path.Combine(path,"Playnite.FullscreenApp.exe"))==old&&!File.Exists(Path.Combine(path,"version.pc")),"rollback after locked file");
  }
  string upgrade=Path.Combine(target,"upgrade");
  if(args.Length>4)ZipFile.ExtractToDirectory(Path.GetFullPath(args[4]),upgrade);
  Fixture(upgrade);
  var data=Data(upgrade);
  var setup=Assembly.LoadFrom(Path.GetFullPath(args[3])).GetType("Setup").GetMethod("InstallAt",BindingFlags.NonPublic|BindingFlags.Static);
  setup.Invoke(null,new object[]{upgrade,null,true});
  Assert(Deploy.Installed(upgrade)==rel.Version&&File.Exists(Path.Combine(upgrade,"PC Consolizado.exe")),"installer migration");
  Assert(data.All(p=>Hash(p.Key)==p.Value),"settings, library and profiles untouched");
  setup.Invoke(null,new object[]{upgrade,null,false});
  Assert(!File.Exists(Path.Combine(upgrade,"sin-actualizaciones.txt"))&&data.All(p=>Hash(p.Key)==p.Value),"existing installation unchanged");
  string rollback=Path.Combine(upgrade,".pc-update");Directory.CreateDirectory(rollback);
  File.Copy(zip,Path.Combine(rollback,"package.zip"));File.Copy(manifest,Path.Combine(rollback,"ready"));
 }
}
