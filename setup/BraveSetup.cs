using System;
using System.IO;
using System.Diagnostics;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Win32;

internal static class BraveSetup {
 const string url="https://github.com/brave/brave-browser/releases/latest/download/BraveBrowserStandaloneSilentSetup.exe";
 const string sub=@"BraveSoftware\Brave-Browser\Application\brave.exe";
 const string paths=@"Software\Microsoft\Windows\CurrentVersion\App Paths\brave.exe";
 internal static bool Installed(){
  foreach(var folder in new[]{Environment.SpecialFolder.ProgramFiles,Environment.SpecialFolder.ProgramFilesX86,Environment.SpecialFolder.LocalApplicationData}){
   var root=Environment.GetFolderPath(folder);
   if(root.Length>0&&File.Exists(Path.Combine(root,sub)))return true;
  }
  foreach(var hive in new[]{RegistryHive.CurrentUser,RegistryHive.LocalMachine})
   foreach(var view in new[]{RegistryView.Registry64,RegistryView.Registry32})
    using(var root=RegistryKey.OpenBaseKey(hive,view))
    using(var key=root.OpenSubKey(paths)){
     if(key==null)continue;
     string file=Convert.ToString(key.GetValue("","")).Trim().Trim('"');
     if(file.Length>3&&file[1]==':'&&file[2]=='\\'&&String.Equals(Path.GetFileName(file),"brave.exe",StringComparison.OrdinalIgnoreCase)&&File.Exists(file))return true;
    }
  return false;
 }
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct FileInfoNative {public uint size;public string path;public IntPtr handle,subject;}
 [StructLayout(LayoutKind.Sequential)]
 struct Trust {public uint size;public IntPtr policy,client;public uint ui,revoke,choice;public IntPtr file;public uint action;public IntPtr state,url;public uint flags,context;public IntPtr signature;}
 [DllImport("wintrust.dll",ExactSpelling=true)]
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 static extern int WinVerifyTrust(IntPtr hwnd,ref Guid action,ref Trust data);
 internal static void Verify(string path){
  var action=new Guid("00AAC56B-CD44-11D0-8CC2-00C04FC295EE");
  var file=new FileInfoNative{size=(uint)Marshal.SizeOf(typeof(FileInfoNative)),path=path};
  IntPtr ptr=Marshal.AllocHGlobal((int)file.size);
  try{
   Marshal.StructureToPtr(file,ptr,false);
   var data=new Trust{size=(uint)Marshal.SizeOf(typeof(Trust)),ui=2,choice=1,file=ptr,revoke=1,flags=0x80};
   if(WinVerifyTrust(new IntPtr(-1),ref action,ref data)!=0)throw new InvalidDataException("Windows no pudo verificar la firma de Brave.");
   using(var cert=new X509Certificate2(X509Certificate.CreateFromSignedFile(path))){
    if(cert.GetNameInfo(X509NameType.SimpleName,false)!="Brave Software, Inc."||
       FileVersionInfo.GetVersionInfo(path).OriginalFilename!="BraveUpdateSetup.exe")
     throw new InvalidDataException("El instalador no corresponde a Brave Software.");
   }
  }finally{Marshal.DestroyStructure(ptr,typeof(FileInfoNative));Marshal.FreeHGlobal(ptr);}
 }
 internal static void Download(string path,IProgress<int> progress){
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  var request=WebRequest.CreateHttp(url);
  request.UserAgent="PC-Consolizado/"+Release.Current;
  request.Timeout=45000;request.ReadWriteTimeout=60000;
  const long limit=512L*1024*1024;
  using(var response=request.GetResponse())
  using(var stream=response.GetResponseStream())
  using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
   long length=response.ContentLength;
   if(response.ResponseUri.Scheme!="https"||length>limit)throw new InvalidDataException();
   int n,last=-1;var buf=new byte[131072];
   while((n=stream.Read(buf,0,buf.Length))>0){
    if(output.Position+n>limit)throw new InvalidDataException();
    output.Write(buf,0,n);
    int pct=length>0?(int)Math.Min(95,output.Position*95/length):0;
    if(pct!=last&&progress!=null){progress.Report(pct);last=pct;}
   }
   if(length>=0&&length!=output.Position)throw new EndOfStreamException();
  }
 }
 internal static void Launch(string file){
  using(var p=Process.Start(new ProcessStartInfo(file){WorkingDirectory=Path.GetDirectoryName(file),UseShellExecute=false,CreateNoWindow=true})){
   if(!p.WaitForExit(300000))throw new TimeoutException("Brave está tardando en instalarse. Comprueba el resultado en Windows.");
   if(p.ExitCode!=0&&!Installed())throw new IOException("Brave devolvió el código "+p.ExitCode+".");
  }
 }
 internal static void Ensure(Func<bool> installed,Action<string,IProgress<int>> download,Action<string> launch,IProgress<int> progress){
  if(installed())return;
  string dir=Path.Combine(Path.GetTempPath(),"PC-Brave-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(dir);
  string file=Path.Combine(dir,"BraveBrowserStandaloneSilentSetup.exe");
  try{
   download(file,progress);
   using(var locked=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.Read)){
    Verify(file);
    if(installed())return;
    launch(file);
   }
   if(!installed())throw new IOException("Windows no confirmó la instalación de Brave.");
  }finally{try{File.Delete(file);Directory.Delete(dir);}catch(IOException){}catch(UnauthorizedAccessException){}}
 }
}
