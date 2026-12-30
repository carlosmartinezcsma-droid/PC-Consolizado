using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows.Threading;
using System.Drawing;
using Playnite.SDK.Models;
static class AutoGames {
 static Guid games; static readonly Guid steam=new Guid("cb91dfc9-b977-43bf-8e70-55f46e410fab");
 static string root=Sala.Steam;
 static string data;
 static Queue<Guid> queue=new Queue<Guid>();
 static DispatcherTimer timer;

 static int errors,updated,installed,total;
 static Dictionary<string,string> manifests;
 static HashSet<string> seen=new HashSet<string>();
 public static bool App(Game g){return Sala.IsApp(g);}
 public static string Initials(Game g){
  var s=String.Concat(Regex.Matches(g.Name??"", @"[\p{L}\d]+").Cast<Match>().Take(3).Select(m=>m.Value.Substring(0,1))).ToUpperInvariant();
  return s.Length==0?"★":s;
 }
 static readonly HashSet<Guid> playing=new HashSet<Guid>();
 static readonly Guid external=new Guid("57ee73da-895f-4d96-8112-a4a124802fca");
 static void Identify(){
  ExternalGames.Sources(Datos.Api.Database.Games.Where(g=>g.IsInstalled&&!App(g)&&(g.PluginId!=Guid.Empty||Sala.IsDusk(g)))
   .Select(g=>new KeyValuePair<string,string>(g.InstallDirectory,g.PluginId.ToString().StartsWith("7e4fbb5e")?g.GameId:null)));
  ExternalGames.Scan();
 }
 public static void Stop(){
  UI(delegate{if(timer!=null)timer.Stop();ExternalGames.Stop();});
 }
 static readonly TimeSpan period=TimeSpan.FromSeconds(60);
 static bool checking,again,libraryChanged,waitingForMenu;
 static System.Windows.Window menu;
 static string reason;
 static void UI(Action action){
  var d=System.Windows.Application.Current.Dispatcher;
  if(d.CheckAccess())action();else d.BeginInvoke(DispatcherPriority.Send,action);
 }
 public static void Play(Guid id,bool start){
  UI(delegate{
   if(start){
    playing.Add(id);
    if(timer!=null)timer.Stop();
    queue.Clear();again=false;
   }else{
    playing.Remove(id);
    if(playing.Count==0&&timer!=null)Request("return");
   }
  });
 }
 public static void AfterLibrary(){
  UI(delegate{
   if(timer==null||playing.Count!=0)return;
   if(checking){libraryChanged=true;return;}
   Request("library");
  });
 }
 // Classify as soon as Playnite imports a title, independently of the metadata queue.
 static void Classify(IEnumerable<Guid> ids){
  var batch=ids.Distinct().ToArray();
  if(batch.Length==0)return;
  System.Windows.Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.Normal,new Action(delegate{
   foreach(var id in batch)try{
    var db=Datos.Api.Database;
    var g=db.Games.Get(id);
    if(g==null)continue;
    var cats=new List<Guid>(g.CategoryIds??new List<Guid>());
    bool app=App(g),should=g.IsInstalled&&!app;
    bool change=should!=cats.Contains(games);
    if(change){
     if(should)cats.Add(games);else cats.RemoveAll(x=>x==games);
     g.CategoryIds=cats;
    }
    if(app&&String.IsNullOrEmpty(g.CoverImage)&&!String.IsNullOrEmpty(g.Icon)){
     g.CoverImage=g.Icon;change=true;
    }
    if(change)db.Games.Update(g);
   }catch(Exception ex){Error(ex);}
  }));
 }
 public static void Start(string path){
  UI(delegate{
   data=path;Directory.CreateDirectory(data);games=Sala.Setup();
   var collection=Datos.Api.Database.Games;
   collection.ItemCollectionChanged+=(s,e)=>Classify(e.AddedItems.Select(x=>x.Id));
   collection.ItemUpdated+=(s,e)=>Classify(e.UpdatedItems.Where(x=>x.NewData!=null&&
     (x.OldData==null||x.OldData.IsInstalled!=x.NewData.IsInstalled||x.OldData.Icon!=x.NewData.Icon||
     (x.NewData.CategoryIds!=null&&x.NewData.CategoryIds.Contains(games))!=(!App(x.NewData)&&x.NewData.IsInstalled))).Select(x=>x.NewData.Id));
   Classify(collection.Select(x=>x.Id));
   menu=System.Windows.Application.Current.MainWindow;
   timer=new DispatcherTimer(DispatcherPriority.Background,System.Windows.Application.Current.Dispatcher);
   timer.Interval=period;
   timer.Tick+=delegate{
    timer.Stop();
    if(menu!=null&&!menu.IsActive){waitingForMenu=true;return;}
    Request("menu");
   };
   if(menu!=null)menu.Activated+=delegate{if(waitingForMenu)Request("activated");};
   ExternalGames.Start(on=>Play(external,on),Error);
   Request("startup");
  });
 }
 static void Request(string why){
  timer.Stop();waitingForMenu=false;
  if(playing.Count!=0)return;
  if(checking){again=true;return;}
  reason=why;checking=true;
  timer.Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(Run));
 }
 static async void Run(){
  try{
   if(playing.Count!=0)return;
   Identify();
   if(playing.Count!=0)return;
   var vm=menu==null?null:menu.DataContext;
   var update=vm==null?null:vm.GetType().GetMethod("UpdateLibrary",new Type[]{typeof(Playnite.SDK.Plugins.LibraryPlugin)});
   var busy=vm==null?null:vm.GetType().GetProperty("ProgressActive");
   Scan();
   foreach(var plugin in Datos.Api.Addons.Plugins.OfType<Playnite.SDK.Plugins.LibraryPlugin>()){
    if(playing.Count!=0)return;
    string shop=plugin.GetType().Assembly.GetName().Name;
    if(shop!="EpicLibrary"&&shop!="SteamLibrary"&&shop!="XboxLibrary")continue;
    try{
     string hash=Stamp(shop);
     if(hash==null)continue;
     string file=Path.Combine(data,shop+".stamp");
     if(File.Exists(file)){
      if(File.ReadAllText(file)==hash)continue;
      if(update==null||busy==null||(bool)busy.GetValue(vm,null)||Datos.Api.ApplicationInfo.InOfflineMode)continue;
      var task=update.Invoke(vm,new object[]{plugin}) as System.Threading.Tasks.Task;
      if(task==null)continue;
      await task;
      if(playing.Count!=0)return;
     }
     File.WriteAllText(file,hash);
    }catch(Exception e){Error(e);}
   }
   if(playing.Count!=0)return;
   libraryChanged=false;
   queue.Clear();
   Tick(null,EventArgs.Empty);
   while(queue.Count>0&&playing.Count==0){
    await Dispatcher.Yield(DispatcherPriority.Background);
    if(playing.Count==0&&queue.Count>0)Tick(null,EventArgs.Empty);
   }
   if(playing.Count==0&&(reason!="menu"||!loggedPeriod)){
    File.WriteAllText(Path.Combine(data,"intervalo.txt"),DateTime.Now.ToString("s")+" "+reason+" seconds="+period.TotalSeconds+" external="+ExternalGames.Hooked+" native="+(update!=null&&busy!=null)+" errors="+errors);
    if(reason=="menu")loggedPeriod=true;
   }
  }catch(Exception e){Error(e);}
  finally{
   checking=false;
   if(playing.Count==0){
    if(again||libraryChanged){again=libraryChanged=false;Request("resume");}
    else timer.Start();
   }
  }
 }
 static bool loggedPeriod;
 static string Stamp(string shop){
  var items=new List<string>();
  if(shop=="SteamLibrary")items.AddRange(manifests.Keys);
  if(shop=="EpicLibrary"){
   string epic=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),"Epic");
   string dir=Path.Combine(epic,@"EpicGamesLauncher\Data\Manifests");
   if(Directory.Exists(dir))foreach(string f in Directory.GetFiles(dir,"*.item"))items.Add(Path.GetFileName(f)+File.GetLastWriteTimeUtc(f).Ticks);
   string list=Path.Combine(epic,@"UnrealEngineLauncher\LauncherInstalled.dat");
   if(File.Exists(list))items.Add(File.GetLastWriteTimeUtc(list).Ticks.ToString());
  }
  if(shop=="XboxLibrary"){
   using(var key=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages")){
    if(key!=null)items.AddRange(key.GetSubKeyNames().Select(k=>k.Split('_')[0]).Distinct());
   }
   foreach(var drive in DriveInfo.GetDrives().Where(d=>d.DriveType==DriveType.Fixed)){
    string dir=Path.Combine(drive.Name,"XboxGames");
    if(Directory.Exists(dir))foreach(string game in Directory.GetDirectories(dir))if(File.Exists(Path.Combine(game,@"Content\MicrosoftGame.config")))items.Add(game);
   }
  }
  items.Sort(StringComparer.Ordinal);
  using(var sha=System.Security.Cryptography.SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(String.Join("\n",items))));
 }
 static void Error(Exception e){errors++;try{if(errors<6)File.AppendAllText(Path.Combine(data,"juegos-error.txt"),e.ToString()+Environment.NewLine);}catch{}}
 static void Scan(){
  manifests=new Dictionary<string,string>();
  foreach(string folder in Sala.Libraries()){
   if(!Directory.Exists(folder))continue;
   try{foreach(var f in Directory.GetFiles(folder,"appmanifest_*.acf")){
    try{
     string id=Path.GetFileNameWithoutExtension(f).Substring(12),raw=File.ReadAllText(f);
     int flags;
     if(!Int32.TryParse(Regex.Match(raw,"\"StateFlags\"\\s+\"([0-9]+)\"").Groups[1].Value,out flags)||(flags&4)==0)continue;
     string sub=Regex.Match(raw,"\"installdir\"\\s+\"([^\"/\\\\]+)\"").Groups[1].Value;
     string path=Path.Combine(folder,"common",sub);
     if(sub!=""&&sub!="."&&sub!=".."&&Directory.Exists(path))manifests[id]=path;
    }catch(IOException){}
   }}catch(IOException){}
  }
 }
 static void Tick(object sender,EventArgs args){
  try{
   if(queue.Count==0){


    installed=total=0;
    var list=Datos.Api.Database.Games.Where(g=>!App(g)).OrderByDescending(g=>g.IsInstalled).ToList();
    foreach(var g in list){
     total++;
     if(g.IsInstalled)installed++;
     bool member=g.CategoryIds!=null&&g.CategoryIds.Contains(games);
     if(!seen.Contains(g.Id.ToString())||member!=g.IsInstalled||(!g.IsInstalled&&g.PluginId==steam&&g.GameId!=null&&manifests.ContainsKey(g.GameId))||String.IsNullOrEmpty(g.Icon)||String.IsNullOrEmpty(g.CoverImage))queue.Enqueue(g.Id);
    }
    if(queue.Count==0)return;
   }
   for(int n=0;n<10&&queue.Count>0;n++){
    var id=queue.Dequeue();
    try{var g=Datos.Api.Database.Games.Get(id);if(g!=null&&!App(g)){Sync(g);seen.Add(id.ToString());}}catch(Exception e){Error(e);}
   }
   if(queue.Count==0)File.WriteAllText(Path.Combine(data,"juegos.txt"),DateTime.Now+" games="+total+" installed="+installed+" updated="+updated+" errors="+errors);
  }catch(Exception e){Error(e);}
 }
 static bool Missing(string file){return String.IsNullOrWhiteSpace(file)||(!file.StartsWith("http",StringComparison.OrdinalIgnoreCase)&&!File.Exists(Datos.Api.Database.GetFullFilePath(file)));}
 static void Sync(Game g){
  bool dirty=false;
  string path;
  bool fromSteam=g.PluginId==steam&&Regex.IsMatch(g.GameId??"","^[0-9]+$");
  if(fromSteam&&!g.IsInstalled&&!g.IsInstalling&&manifests.TryGetValue(g.GameId,out path)){
   g.InstallDirectory=path;g.IsInstalled=true;dirty=true;
  }
  var cats=g.CategoryIds==null?new List<Guid>():new List<Guid>(g.CategoryIds);
  if(g.IsInstalled!=cats.Contains(games)){
   if(g.IsInstalled)cats.Add(games);else cats.Remove(games);
   g.CategoryIds=cats;dirty=true;
  }
  if(dirty){Datos.Api.Database.Games.Update(g);updated++;dirty=false;}
  bool cover=Missing(g.CoverImage),icon=Missing(g.Icon);
  string folder=Path.Combine(root,@"appcache\librarycache",fromSteam?g.GameId:"none");
  string[] files=fromSteam&&Directory.Exists(folder)?Directory.GetFiles(folder,"*",SearchOption.AllDirectories):new string[0];
  string capsule=files.FirstOrDefault(f=>Path.GetFileName(f)=="library_capsule.jpg");
  string small=files.FirstOrDefault(f=>Regex.IsMatch(Path.GetFileName(f),@"^[a-f0-9]{40}\.jpg$"));
  string hero=files.FirstOrDefault(f=>Path.GetFileName(f)=="library_hero.jpg");
  string temp=Path.Combine(data,g.Id+".png");
  try{
   if(cover){
    if(capsule==null){Draw(g,temp,true);capsule=temp;}
    g.CoverImage=Datos.Api.Database.AddFile(capsule,g.Id);dirty=true;
   }
   if(icon){
    if(small==null){Draw(g,temp,false);small=temp;}
    g.Icon=Datos.Api.Database.AddFile(small,g.Id);dirty=true;
   }
   if(g.IsInstalled&&hero!=null&&Missing(g.BackgroundImage)){g.BackgroundImage=Datos.Api.Database.AddFile(hero,g.Id);dirty=true;}
  }finally{
   if(dirty){Datos.Api.Database.Games.Update(g);updated++;}
   if(File.Exists(temp))File.Delete(temp);
  }
 }
 static void Draw(Game g,string file,bool cover){
  int w=cover?440:192,h=cover?660:192;
  var b=g.Id.ToByteArray();
  using(var bmp=new Bitmap(w,h))
  using(var dc=Graphics.FromImage(bmp))
  using(var brush=new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0,0,w,h),Color.FromArgb(42+b[0]%100,50+b[1]%95,110+b[2]%115),Color.FromArgb(9,14,33),65f))
  using(var font=new Font("Segoe UI",cover?124:74,FontStyle.Bold,GraphicsUnit.Pixel))
  using(var caption=new Font("Segoe UI",29,FontStyle.Bold,GraphicsUnit.Pixel))
  using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter}){
   dc.FillRectangle(brush,0,0,w,h);dc.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
   dc.DrawString(Initials(g),font,Brushes.White,new RectangleF(0,0,w,cover?400:h),fmt);
   if(cover){dc.FillRectangle(Brushes.LightSkyBlue,186,338,68,4);dc.DrawString(g.Name,caption,Brushes.White,new RectangleF(24,360,392,255),fmt);}
   bmp.Save(file,System.Drawing.Imaging.ImageFormat.Png);
  }
 }
}


