using System;
using System.IO;
using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Linq;

static class Xbox {
 const string reg=@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\GamingConfiguration";
 [DllImport("api-ms-win-core-apiquery-l2-1-0.dll",ExactSpelling=true,CharSet=CharSet.Ansi)]
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 static extern bool IsApiSetImplemented(string contract);
 [DllImport("gamemode.dll",ExactSpelling=true)]
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 static extern bool IsGamingFullScreenExperienceSupported();
 [DllImport("gamemode.dll",ExactSpelling=true)]
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 static extern bool IsGamingFullScreenExperienceActive();
 public static string Home="",AnyApp="";
 public static bool Boot,Active,Unknown;
 public static bool? Supported;
 public static bool DefaultHome(string home){
  return String.IsNullOrEmpty(home)||String.Equals(home,"Microsoft.GamingApp_8wekyb3d8bbwe!Microsoft.Xbox.App",StringComparison.OrdinalIgnoreCase);
 }
 public static bool Configured { get{return Boot||!DefaultHome(Home);} }
 public static bool Any { get{return Home.StartsWith("ArtemShpynov.AnyFSE",StringComparison.OrdinalIgnoreCase)||AnyApp.Length!=0;} }
 public static bool StartupExists {
  get{
   string folder=Environment.GetFolderPath(Environment.SpecialFolder.Startup);
   return Directory.Exists(folder)&&Directory.GetFiles(folder,"*.lnk").Any(x=>new[]{"PC Consolizado","Sala PC","Playnite","AnyFSE"}.Any(n=>Path.GetFileName(x).StartsWith(n,StringComparison.OrdinalIgnoreCase)));
  }
 }
 public static void Read(){
  Home=AnyApp="";Boot=Active=Unknown=false;Supported=null;
  try{
   Home=Convert.ToString(Registry.GetValue(reg,"GamingHomeApp",""))??"";
   Boot=Convert.ToInt32(Registry.GetValue(reg,"StartupToGamingHome",0))==1;
   using(var packages=Registry.CurrentUser.OpenSubKey(@"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages"))
    if(packages!=null&&packages.GetSubKeyNames().Any(n=>n.StartsWith("ArtemShpynov.AnyFSE",StringComparison.OrdinalIgnoreCase)&&n.EndsWith("_by4wjhxmygwn4",StringComparison.OrdinalIgnoreCase)))AnyApp="ArtemShpynov.AnyFSE_by4wjhxmygwn4!App";
  }catch{Unknown=true;}
  try{
   if(IsApiSetImplemented("api-ms-win-gaming-experience-l1-1-0")){
    Supported=IsGamingFullScreenExperienceSupported();Active=IsGamingFullScreenExperienceActive();
   }
  }catch(Exception){Supported=null;}
 }
 public static string Info(){
  Read();
  string state=Active?"Modo Xbox en uso":Configured?"Inicio de juegos configurado":Home.Length>0?"Xbox de Windows · Sin inicio automático":Supported==true?"Modo Xbox compatible":"Disponibilidad de modo Xbox sin confirmar";
  if(Any)state+=" · AnyFSE detectado";
  if(Boot)state+=" · Inicio Xbox activado";
  return state;
 }
 public static void Settings(){Process.Start(new ProcessStartInfo("ms-settings:gaming-fullscreen"){UseShellExecute=true});}
 public static void OpenAny(){
  if(AnyApp.Length!=0)Process.Start(Path.Combine(Environment.SystemDirectory,"explorer.exe"),@"shell:AppsFolder\"+AnyApp);
  else Process.Start(new ProcessStartInfo("https://apps.microsoft.com/detail/XPFM6KZ5SD704G"){UseShellExecute=true});
 }
}
