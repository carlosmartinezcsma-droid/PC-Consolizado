using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Threading;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using System.Collections.Generic;
using Microsoft.Win32;
using System.Web.Script.Serialization;

static class ExternalGames {
 delegate void Notice(IntPtr hook,uint evt,IntPtr window,int obj,int child,uint thread,uint time);
 [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint first,uint last,IntPtr dll,Notice cb,uint pid,uint thread,uint flags);
 [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr h);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out int pid);
 [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access,bool inherit,int pid);
 [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h,int flags,StringBuilder name,ref int len);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)] static extern int GetPackageFamilyName(IntPtr h,ref int len,StringBuilder name);
 [DllImport("psapi.dll")] static extern bool EnumProcesses([Out]int[] ids,int bytes,out int count);
 static readonly Notice callback=Foreground;
 static IntPtr hook;
 static Dispatcher ui;
 static Action<bool> change;
 static Action<Exception> error;
 static HashSet<string> folders=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 static HashSet<string> packages=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 static readonly Dictionary<int,Watch> active=new Dictionary<int,Watch>();
 static readonly StringComparison ci=StringComparison.OrdinalIgnoreCase;
 static DispatcherTimer settle;
 static string epicDir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),@"Epic\EpicGamesLauncher\Data\Manifests");
 static DateTime epicChanged;
 static string[] epic=new string[0];
 sealed class Watch:WaitHandle {
  public RegisteredWaitHandle registration;
  public Watch(IntPtr handle){SafeWaitHandle=new Microsoft.Win32.SafeHandles.SafeWaitHandle(handle,true);}
  public void End(){if(registration!=null)registration.Unregister(null);Dispose();}
 }
 public static bool Hooked{get{return hook!=IntPtr.Zero;}}
 public static void Start(Action<bool> notify,Action<Exception> report){
  ui=Dispatcher.CurrentDispatcher;change=notify;error=report;
  settle=new DispatcherTimer(DispatcherPriority.Background,ui){Interval=TimeSpan.FromMilliseconds(550)};
  settle.Tick+=delegate{settle.Stop();if(active.Count==0){Scan();if(active.Count==0)change(false);}};
  hook=SetWinEventHook(3,3,IntPtr.Zero,callback,0,0,2);
  if(!Hooked)error(new Exception("No se pudo observar la ventana activa"));
 }
 public static void Stop(){
  if(hook!=IntPtr.Zero)UnhookWinEvent(hook);
  hook=IntPtr.Zero;
  if(settle!=null)settle.Stop();
  foreach(var w in active.Values)w.End();
  active.Clear();
 }
 public static void Sources(IEnumerable<KeyValuePair<string,string>> games){
  var f=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  var p=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var pair in games){
   if(!String.IsNullOrWhiteSpace(pair.Value))p.Add(pair.Value);
   var path=pair.Key;
   if(String.IsNullOrWhiteSpace(path)||path.Length<5||path[1]!=':'||path[2]!='\\')continue;
   path=path.TrimEnd('\\');
   if(path.LastIndexOf('\\')<=2||path.StartsWith(@"C:\Windows\",ci))continue;
   f.Add(path+"\\");
  }
  folders=f;packages=p;
 }
 static void Epic(){
  try{
   if(!Directory.Exists(epicDir))return;
   var time=Directory.GetLastWriteTimeUtc(epicDir);
   if(time==epicChanged)return;
   var paths=new List<string>();
   foreach(var file in Directory.GetFiles(epicDir,"*.item")){
    try{
     var m=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(File.ReadAllText(file));
     object loc,exe;
     if(m.TryGetValue("InstallLocation",out loc)&&m.TryGetValue("LaunchExecutable",out exe)&&!String.IsNullOrWhiteSpace(exe as string)&&loc is string&&((string)loc).Length>5)paths.Add(((string)loc).TrimEnd('\\')+"\\");
    }catch(Exception){}
   }
   epic=paths.ToArray();epicChanged=time;
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 static bool Match(string path,string family){
  var name=Path.GetFileNameWithoutExtension(path);
  if(name.Equals("steam",ci)||name.Equals("steamwebhelper",ci)||name.Equals("EpicGamesLauncher",ci)||name.Equals("EpicWebHelper",ci)||name.Equals("XboxPcApp",ci)||name.Equals("GameBar",ci)||name.Equals("GameLaunchHelper",ci)||name.Equals("UnityCrashHandler64",ci)||name.Equals("CrashReportClient",ci)||name.Equals("launcher",ci)||name.EndsWith("Redist",ci))return false;
  if(family!=null&&packages.Contains(family))return true;
  if(path.StartsWith(@"C:\Windows\",ci))return false;
  if(path.IndexOf(@"\steamapps\common\",ci)>=0&&path.IndexOf(@"\Steamworks Shared\",ci)<0&&path.IndexOf(@"\SteamVR\",ci)<0)return true;
  if(path.IndexOf(@"\XboxGames\",ci)>=0&&path.IndexOf(@"\Content\",ci)>=0)return true;
  if(path.IndexOf(@"\Epic Games\",ci)>=0&&path.IndexOf(@"\Launcher\",ci)<0&&path.IndexOf(@"\Epic Online Services\",ci)<0)return true;
  return folders.Any(f=>path.StartsWith(f,ci))||epic.Any(f=>path.StartsWith(f,ci));
 }
 static void Foreground(IntPtr h,uint e,IntPtr window,int obj,int child,uint thread,uint time){
  try{int id;GetWindowThreadProcessId(window,out id);if(id>0){Epic();Inspect(id);}}catch(Exception ex){error(ex);}
 }
 public static void Scan(){
  if(ui==null)return;
  Epic();
  int count;var ids=new int[4096];
  if(EnumProcesses(ids,ids.Length*4,out count))for(int i=0;i<count/4;i++)if(ids[i]>4)Inspect(ids[i]);
 }
 static void Inspect(int id){
  if(active.ContainsKey(id))return;
  var h=OpenProcess(0x101000,false,id);
  if(h==IntPtr.Zero)return;
  try{
   int n=2048;var buf=new StringBuilder(n);
   if(!QueryFullProcessImageName(h,0,buf,ref n))return;
   string path=buf.ToString(),family=null;
   if(packages.Count>0&&path.IndexOf(@"\WindowsApps\",ci)>=0){
    n=256;buf.Clear();if(GetPackageFamilyName(h,ref n,buf)==0)family=buf.ToString();
   }
   if(!Match(path,family))return;
   var w=new Watch(h);h=IntPtr.Zero;
   try{
    w.registration=ThreadPool.RegisterWaitForSingleObject(w,delegate(object state,bool timed){
     if(ui.HasShutdownStarted)return;
     ui.BeginInvoke(DispatcherPriority.Send,new Action(delegate{
      Watch old;if(!active.TryGetValue(id,out old)||old!=w)return;
      active.Remove(id);w.End();
      if(active.Count==0)settle.Start();
     }));
    },null,Timeout.Infinite,true);
   }catch{w.End();throw;}
   active.Add(id,w);settle.Stop();
   if(active.Count==1)change(true);
  }finally{if(h!=IntPtr.Zero)CloseHandle(h);}
 }
}
