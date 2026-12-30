using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Security.Principal;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using Microsoft.Win32;

// Only the interactive beta installer calls this module. Never called by the updater.
static class XboxTrial {
 [DllImport("advapi32.dll")]
 static extern bool GetTokenInformation(IntPtr token,int info,out int value,int length,out int returned);
 const string Base="ArtemShpynov.AnyFSE_by4wjhxmygwn4!App";
 const string Reg=@"Software\Microsoft\Windows\CurrentVersion\GamingConfiguration";
 const string Win=@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion";
 const string Family="ArtemShpynov.AnyFSE_by4wjhxmygwn4";
 const string Url="https://github.com/ashpynov/AnyFSE/releases/download/v0.90.27/AnyFSE.Installer.0.90.27.exe";
 const string Hash="9B9C5A53D0E0D230B864C9F503FD7EA99D070756D1153E1D5BF836322F49669D";
 static string Packages=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Packages");
 static string Config=Path.Combine(Packages,Family,@"LocalState\AnyFSE.json");
 public const string Warning="Prueba opcional para Windows 11. Instala AnyFSE 0.90.27 desde GitHub con permisos de administrador. Usa tu misma cuenta en el aviso de Windows.\n\nAnyFSE puede cambiar DeviceForm para identificar todo el PC como consola portátil, activar temporalmente el modo desarrollador y registrar una tarea. Puede afectar a otros usuarios y funciones de Windows. No se garantiza que aparezca el modo Xbox.\n\nSe elegirá PC Consolizado como inicio Xbox de tu cuenta. No reinicia el equipo. Para deshacerlo, desactiva el inicio Xbox y desinstala AnyFSE. Se recomienda un punto de restauración previo.\n\n¿Continuar con la prueba?";
 public static bool Eligible(int build,int ubr,bool api,bool existing,bool admin){
  return (build==26100||build==26200)&&ubr>=8328&&api&&!existing&&admin;
 }
 public static string Block(){
  try{
   Xbox.Read();
   if(Xbox.Unknown)return "No se pudo leer la configuración de Windows. Se conserva el inicio.";
   if(Xbox.Any)return "Ya se detectó AnyFSE. Se conservan su configuración y su aplicación de inicio.";
   if(Xbox.Boot)return "Ya hay un arranque Xbox activado. No se cambiará.";
   if(Xbox.Configured)return "Ya hay otra aplicación de inicio de juegos. No se cambiará.";
   if(Xbox.Active)return "Vuelve al escritorio de Windows y abre de nuevo el instalador para configurar el inicio.";
   if(Xbox.StartupExists)return "Se conserva el acceso de inicio existente de Playnite, AnyFSE o PC Consolizado.";
   using(var key=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\AnyFSE"))
    if(key!=null)return "Ya existe AnyFSE.";
   if(Directory.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"AnyFSE"))||
      Directory.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),"AnyFSE"))||
      Directory.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AnyFSE"))||
      Directory.GetDirectories(Packages,"ArtemShpynov.AnyFSE*").Any(p=>!p.Equals(Path.GetDirectoryName(Path.GetDirectoryName(Config)),StringComparison.OrdinalIgnoreCase)||
       Directory.EnumerateFileSystemEntries(p).Any(d=>Path.GetFileName(d)!="LocalState"||!Directory.Exists(d)||Directory.EnumerateFileSystemEntries(d).Any()))||
      Registry.GetValue(Win+@"\OEM","DeviceForm_AnyFSE",null)!=null||
      Registry.GetValue(@"HKEY_CURRENT_USER\"+Reg,"StartupToGamingHome_Restore",null)!=null)
    return "Se detectaron archivos o ajustes previos de AnyFSE. Se conservan.";
   using(var user=WindowsIdentity.GetCurrent()){
    int elevation,bytes;
    bool admin=new WindowsPrincipal(user).IsInRole(WindowsBuiltInRole.Administrator)||
      (GetTokenInformation(user.Token,18,out elevation,4,out bytes)&&elevation==3);
    if(!admin)return "Esta prueba requiere una cuenta administradora.";
    if(!object.Equals(Registry.GetValue(Win,"InstallationType",""),"Client")||
       !Eligible(Convert.ToInt32(Registry.GetValue(Win,"CurrentBuild",0)),Convert.ToInt32(Registry.GetValue(Win,"UBR",0)),Xbox.Supported.HasValue,false,admin))
     return "La prueba requiere Windows 11 26100 o 26200, revisión 8328 o posterior y API Xbox.";
   }
   return "";
  }catch{return "No se pudo verificar el estado. Se conserva el inicio actual.";}
 }
 internal static string Seed(string exe){
  return new JavaScriptSerializer().Serialize(new {Launcher=new {Path=exe,StartCommand=exe,StartArg="--anyfse",Name="PC Consolizado",CustomSettings=true,ProcessName="Playnite.FullscreenApp.exe",ProcessNameAlt="Playnite.DesktopApp.exe"},as_admin=false});
 }
 public class Settings {public Launch Launcher {get;set;} public bool as_admin {get;set;}}
 public class Launch {public string StartCommand {get;set;} public string StartArg {get;set;} public string ProcessName {get;set;} }
 internal static bool Correct(string json,string exe){
  var s=new JavaScriptSerializer().Deserialize<Settings>(json);
  return s!=null&&!s.as_admin&&s.Launcher!=null&&s.Launcher.StartCommand==exe&&s.Launcher.StartArg=="--anyfse"&&s.Launcher.ProcessName=="Playnite.FullscreenApp.exe";
 }
 static void Check(){var reason=Block();if(reason.Length>0)throw new InvalidOperationException(reason);}
 public static void Install(string dir){
  Check();
  string exe=Path.Combine(dir,"PC Consolizado.exe");
  if(!File.Exists(exe)||exe.StartsWith(@"\\")||new DriveInfo(Path.GetPathRoot(exe)).DriveType!=DriveType.Fixed||exe.Length>=240)
   throw new IOException("Elige una ruta corta en un disco local fijo.");
  var tmp=Path.Combine(Path.GetTempPath(),"PC-Xbox-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(tmp);
  string file=Path.Combine(tmp,"AnyFSE.Installer.0.90.27.exe");
  try{
   ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
   var request=WebRequest.CreateHttp(Url);request.Timeout=30000;request.ReadWriteTimeout=30000;
   using(var response=request.GetResponse())
   using(var input=response.GetResponseStream())
   using(var output=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
    if(response.ResponseUri.Scheme!="https")throw new IOException("Se requiere HTTPS.");
    int n;byte[] bytes=new byte[65536];
    while((n=input.Read(bytes,0,bytes.Length))>0){
     if(output.Position+n>2547744)throw new IOException("Tamaño de AnyFSE inesperado.");
     output.Write(bytes,0,n);
    }
   }
   using(var locked=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.Read)){
    if(Release.Hash(locked)!=Hash)throw new IOException("La descarga de AnyFSE no coincide con la versión verificada.");
    Check();
    using(var key=Registry.CurrentUser.CreateSubKey(Reg)){
     Configure(key,Config,exe,delegate{
      using(var child=Process.Start(new ProcessStartInfo(file,"/s"){Verb="runas",UseShellExecute=true,WorkingDirectory=tmp})){
       child.WaitForExit();
       if(child.ExitCode!=0)throw new IOException("AnyFSE no completó la instalación.");
      }
     },delegate(string home){
      using(var packages=Registry.CurrentUser.OpenSubKey(@"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages")){
       if(packages==null)return false;
       var name=home.Split('_')[0]+"_";
       var found=packages.GetSubKeyNames();
       return found.Any(x=>x.StartsWith(name)&&x.EndsWith("_by4wjhxmygwn4"))&&found.Any(x=>x.StartsWith("ArtemShpynov.AnyFSE_")&&x.EndsWith("_by4wjhxmygwn4"));
      }
     });
    }
   }
  }finally{try{File.Delete(file);Directory.Delete(tmp);}catch{}}
 }
 internal static void Configure(RegistryKey key,string path,string exe,Action install,Func<string,bool> registered){
  const string home="GamingHomeApp",boot="StartupToGamingHome";
  object previous=key.GetValue(home),priorBoot=key.GetValue(boot);
  if((previous!=null&&(!(previous is string)||!Xbox.DefaultHome((string)previous)))||(priorBoot!=null&&!object.Equals(priorBoot,0))||File.Exists(path))throw new IOException("Se conserva la configuración existente.");
  string json=Seed(exe);
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  using(var output=new StreamWriter(new FileStream(path,FileMode.CreateNew),new UTF8Encoding(false)))output.Write(json);
  bool selected=false,started=false;
  try{
   if(!object.Equals(key.GetValue(home),previous)||!object.Equals(key.GetValue(boot),priorBoot))throw new IOException("El inicio cambió.");
   // AnyFSE's installer registers a per-launcher HomeApp only if its base ID is selected.
   key.SetValue(home,Base);selected=true;
   install();
   string id=key.GetValue(home) as string;
   if(id==null||!id.StartsWith("ArtemShpynov.AnyFSE.")||!id.EndsWith("_by4wjhxmygwn4!App")||!registered(id)||
      !Correct(File.ReadAllText(path),exe)||!object.Equals(key.GetValue(boot),priorBoot)||!object.Equals(key.GetValue(home),id))
    throw new IOException("No se confirmó el registro del inicio Xbox. No se activó el arranque automático.");
   key.SetValue(boot,1,RegistryValueKind.DWord);started=true;
   if(!object.Equals(key.GetValue(boot),1))throw new IOException("Windows no guardó el inicio.");
  }catch{
   if(started&&object.Equals(key.GetValue(boot),1)){if(priorBoot==null)key.DeleteValue(boot,false);else key.SetValue(boot,priorBoot);}
   string now=key.GetValue(home) as string;
   if(selected&&(now==Base||(now!=null&&now.StartsWith("ArtemShpynov.AnyFSE.")&&now.EndsWith("_by4wjhxmygwn4!App")))){
    if(previous==null)key.DeleteValue(home,false);else key.SetValue(home,previous);
   }
   if(File.Exists(path)&&File.ReadAllText(path)==json)File.Delete(path);
   throw;
  }
 }
}
