using System;
using System.IO;
using System.Net;
using System.Diagnostics;
using System.Windows.Forms;
using System.Text;
using System.Threading;
public static class ConsoleEngine {
 static string root=AppDomain.CurrentDomain.BaseDirectory;
 static string Cache(string name){return Deploy.Safe(root,@".pc-update\"+name);}
 static void Log(string msg){
  try{File.WriteAllText(Deploy.Safe(root,"actualizaciones.log"),DateTime.Now.ToString("s")+" "+msg);}catch{}
 }
 static void Download(string url,Stream output,long max){
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  var req=(HttpWebRequest)WebRequest.Create(url);
  req.UserAgent="PC-Consolizado/"+Release.Current;req.Timeout=18000;req.ReadWriteTimeout=45000;
  using(var response=(HttpWebResponse)req.GetResponse()){
   if(response.ResponseUri.Scheme!="https"||response.ContentLength>max)throw new InvalidDataException();
   using(var input=response.GetResponseStream()){
    byte[] block=new byte[131072];int n;
    while((n=input.Read(block,0,block.Length))>0){
     if(output.Position+n>max)throw new InvalidDataException();
     output.Write(block,0,n);
    }
   }
  }
 }
 static bool Off(){return File.Exists(Path.Combine(root,"sin-actualizaciones.txt"));}
 static int Check(){
  if(Off())return 0;
  try{
   Directory.CreateDirectory(Deploy.Safe(root,".pc-update"));
   using(var guard=File.Open(Cache("checking"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
    if(File.Exists(Cache("ready")))return 0;
    string signed;
    using(var raw=new MemoryStream()){
     Download(Release.Repo+"/releases/latest/download/actualizacion.txt",raw,2048);
     signed=Encoding.ASCII.GetString(raw.ToArray());
    }
    var info=Release.Verify(signed);
    File.WriteAllText(Cache("last"),DateTime.UtcNow.ToString("o"));
    if(info.Version<=Release.Current){Log("Versión al día: "+Release.Current);return 0;}
    using(var dl=new FileStream(Cache("package.zip"),FileMode.Create,FileAccess.ReadWrite,FileShare.None)){
     Download(info.Url,dl,info.Size);dl.Position=0;info.Validate(dl);
    }
    File.WriteAllText(Cache("pending"),signed,Encoding.ASCII);
    File.Move(Cache("pending"),Cache("ready"));
    Log("Preparada para el próximo inicio: "+info.Version);
   }
   return 0;
  }catch(Exception e){Log("No se pudo comprobar o descargar. "+e.Message);return 1;}
 }
 static void Spawn(string args){
  Process.Start(new ProcessStartInfo(Path.Combine(root,"SalaPC.exe"),args){UseShellExecute=false,WorkingDirectory=root});
 }
 static bool Pending(){
  if(Off()||!File.Exists(Cache("ready"))||Deploy.Busy(root))return false;
  bool applied=false;
  using(Deploy.Lock(root)){
   var info=Release.Verify(File.ReadAllText(Cache("ready")));
   if(info.Version>Release.Current){
    using(var zip=File.OpenRead(Cache("package.zip"))){
     info.Validate(zip);
     Deploy.Apply(zip,root,info.Version,false,null);
    }
    applied=true;
   }
   File.Delete(Cache("ready"));File.Delete(Cache("package.zip"));
   Log("Versión instalada: "+info.Version);
  }
  return applied;
 }
 public static int Run(string[] args){
  bool media=Array.IndexOf(args,"--media")>=0;
  if(Array.IndexOf(args,"--buscar")>=0)return Check();
  if(Array.IndexOf(args,"--estado")>=0){MessageBox.Show(Xbox.Info()+"\n\nVersión "+Release.Current,"PC Consolizado");return 0;}
  try{
   if(Pending()){
    if(Array.IndexOf(args,"--aplicar")<0){
     var info=new ProcessStartInfo(Path.Combine(root,"SalaPC.exe"),string.Join(" ",Array.FindAll(args,x=>x=="--media"||x=="--anyfse"||x=="--inicio"))){WorkingDirectory=root,UseShellExecute=false};
     var restarted=Process.Start(info);if(Array.IndexOf(args,"--anyfse")>=0)restarted.WaitForExit();
    }
    return 0;
   }
  }catch(Exception ex){
   Log("Actualización aplazada. "+ex.Message);
   if(Directory.Exists(Path.Combine(root,".pc-transaction")))throw;
   if(ex is InvalidDataException||ex is FormatException||ex is FileNotFoundException){
    try{File.Delete(Cache("ready"));}catch{}
   }
  }
  if(Array.IndexOf(args,"--aplicar")>=0)return 0;
  if(!media&&(Process.GetProcessesByName("Playnite.FullscreenApp").Length>0||Process.GetProcessesByName("Playnite.DesktopApp").Length>0)){
   if(Array.IndexOf(args,"--inicio")>=0)return 0;
   if(MessageBox.Show("Playnite ya está abierto. Ciérralo para entrar a PC Consolizado.\n\n¿Quieres abrir solo Multimedia?","PC Consolizado",MessageBoxButtons.YesNo)!=DialogResult.Yes)return 0;
   media=true;
  }
  var dir=media?Path.Combine(root,"Multimedia"):root;
  var app=Path.Combine(dir,media?"CouchSala.exe":"Playnite.FullscreenApp.exe");
  if(!File.Exists(app))throw new Exception("Extrae todo el ZIP antes de abrir PC Consolizado.");
  var child=Process.Start(new ProcessStartInfo(app){WorkingDirectory=dir,UseShellExecute=false});
  try{
   if(!Off()&&!File.Exists(Cache("ready"))&&File.GetLastWriteTimeUtc(Cache("last"))<DateTime.UtcNow.AddHours(-6))Spawn("--buscar");
  }catch(Exception e){Log(e.Message);}
  if(Array.IndexOf(args,"--anyfse")>=0&&child!=null)child.WaitForExit();
  return 0;
 }
}
