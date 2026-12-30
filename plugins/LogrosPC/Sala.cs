using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using Playnite.SDK.Models;
static class Sala {
 public static readonly string Steam=(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string)??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam");
 public static IEnumerable<string> Libraries(){
  var paths=new HashSet<string>(StringComparer.OrdinalIgnoreCase){Path.Combine(Steam,"steamapps")};
  try{
   foreach(string line in File.ReadAllLines(Path.Combine(Steam,"steamapps","libraryfolders.vdf"))){
    var m=Regex.Match(line,"\"path\"\\s+\"([^\"]+)\"");
    if(m.Success){string path=m.Groups[1].Value.Replace(@"\\",@"\");if(Regex.IsMatch(path,@"^[a-zA-Z]:\\"))paths.Add(Path.Combine(path,"steamapps"));}
   }
  }catch(IOException){}catch(UnauthorizedAccessException){}
  return paths;
 }
 static HashSet<Guid> apps=new HashSet<Guid>();
 public static bool IsApp(Game g){return (g.GameId??"").StartsWith("apphub-windows:")||(g.GameId??"").StartsWith("salapc:")||(g.CategoryIds!=null&&g.CategoryIds.Any(apps.Contains));}
 public static bool IsDusk(Game g){return !String.IsNullOrEmpty(g.InstallDirectory)&&File.Exists(Path.Combine(g.InstallDirectory,"dusklight.exe"));}
 static void Extra(string name,string path,string args,Guid category,bool game=false){
  if(!File.Exists(path))return;
  var db=Datos.Api.Database;
  string key=(game?"local:":"salapc:")+name;
  if(db.Games.Any(x=>x.GameId==key||x.Name==name))return;
  var g=new Game{Name=name,GameId=key,IsInstalled=true,IncludeLibraryPluginAction=false,CategoryIds=new List<Guid>{category},InstallDirectory=args=="ms-settings:"?null:Path.GetDirectoryName(path)};
  g.GameActions=new ObservableCollection<GameAction>{new GameAction{Name="Abrir",Type=GameActionType.File,Path=path,WorkingDir=Path.GetDirectoryName(path),Arguments=args,IsPlayAction=true}};
  db.Games.Add(g);
  string file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".png");
  try{
   using(var ico=System.Drawing.Icon.ExtractAssociatedIcon(path))
   using(var bmp=ico.ToBitmap())bmp.Save(file,System.Drawing.Imaging.ImageFormat.Png);
   g.Icon=g.CoverImage=db.AddFile(file,g.Id);db.Games.Update(g);
  }catch{}finally{if(File.Exists(file))File.Delete(file);}
 }
 static void Detect(Dictionary<string,Guid> cats){
  Extra("Configuración de Windows",Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),"ms-settings:",cats["Apps"]);
  string pf=Environment.GetEnvironmentVariable("ProgramW6432")??Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
  Extra("NVIDIA App",Path.Combine(pf,@"NVIDIA Corporation\NVIDIA app\CEF\NVIDIA app.exe"),"",cats["Apps"]);
  foreach(var drive in DriveInfo.GetDrives().Where(d=>d.DriveType==DriveType.Fixed)){
   try{
    foreach(var dir in drive.RootDirectory.GetDirectories("Eden*")){
     Extra("Eden · "+dir.Name,Path.Combine(dir.FullName,"eden.exe"),"",cats["Emuladores"]);
    }
    foreach(var dir in drive.RootDirectory.GetDirectories("Dusklight*"))Extra("Dusklight",Path.Combine(dir.FullName,"dusklight.exe"),"",cats["Juegos"],true);
    foreach(var dir in drive.RootDirectory.GetDirectories("Fritchii*")){
     foreach(var folder in dir.GetDirectories("Fritchii*").Concat(new[]{dir}))Extra("Fritchii",Path.Combine(folder.FullName,"fritchii.exe"),"",cats["Emuladores"]);
    }
   }catch(UnauthorizedAccessException){}catch(IOException){}
  }
 }

 public static Guid Setup(){
  var db=Datos.Api.Database;
  var cats=new Dictionary<string,Guid>();
  foreach(string name in new[]{"Juegos","Multimedia","Apps","Navegadores","Comunicaciones","Emuladores","Biblioteca"}){
   var settings=new FilterPresetSettings();
   if(name!="Biblioteca"){
    var cat=db.Categories.Add(name);
    cats[name]=cat.Id;
    if(name!="Juegos")apps.Add(cat.Id);
    settings.Category=new IdItemFilterItemProperties(cat.Id);
   }
   var preset=db.FilterPresets.FirstOrDefault(p=>p.Name==name);
   if(preset==null)db.FilterPresets.Add(new FilterPreset{Name=name,Settings=settings,ShowInFullscreeQuickSelection=true});
   else if(name!="Biblioteca"&&(preset.Settings.Category==null||preset.Settings.Category.Ids==null||!preset.Settings.Category.Ids.Contains(cats[name]))){
    preset.Settings.Category=settings.Category;db.FilterPresets.Update(preset);
   }
  }
  var folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Multimedia");
  foreach(string row in new[]{"inicio|Sala Multimedia","youtube|YouTube","web|Brave · Navegador web","crunchyroll|Crunchyroll","max|HBO Max"}){
   var parts=row.Split('|');var key="salapc:"+parts[0];var exe=Path.Combine(folder,"CouchSala.exe");
   var g=db.Games.FirstOrDefault(x=>x.GameId==key);
   if(g!=null&&parts[0]=="web"&&g.Name=="Navegador web"){g.Name=parts[1];db.Games.Update(g);}
   if(g!=null&&g.InstallDirectory==folder)continue;
   bool fresh=g==null;
   if(fresh)g=new Game{Name=parts[1],GameId=key,IsInstalled=true,IncludeLibraryPluginAction=false,CategoryIds=new List<Guid>{cats["Multimedia"]}};
   g.InstallDirectory=folder;
   g.GameActions=new ObservableCollection<GameAction>{new GameAction{Name="Abrir",Type=GameActionType.File,Path=exe,WorkingDir=folder,Arguments=parts[0]=="inicio"?"":"--sala="+parts[0],IsPlayAction=true}};
   if(fresh)db.Games.Add(g);
   var logo=Path.Combine(folder,"resources","app","assets","logos",parts[0]+".png");
   if(fresh&&File.Exists(logo))g.CoverImage=g.Icon=db.AddFile(logo,g.Id);
   db.Games.Update(g);
  }
  Detect(cats);return cats["Juegos"];
 }
}



