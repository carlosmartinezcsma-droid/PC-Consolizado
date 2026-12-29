using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Diagnostics;
using System.Windows.Forms;
using System.Drawing;
using System.Threading.Tasks;
class Setup:Form{
 readonly string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","SalaPC-0.1.1");
 Label status=new Label{Left=32,Top=104,Width=492,Height=75,ForeColor=Color.LightSteelBlue};
 Button go=new Button{Left=32,Top=199,Height=46,Width=205,Text="Instalar y abrir",FlatStyle=FlatStyle.Flat,BackColor=Color.RoyalBlue};
 ProgressBar bar=new ProgressBar{Left=32,Top=180,Width=477,Height=5};
 Setup(){
  Text="Sala PC  ·  0.1.1";ClientSize=new Size(548,278);StartPosition=FormStartPosition.CenterScreen;
  FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;BackColor=Color.FromArgb(10,22,43);ForeColor=Color.White;Font=new Font("Segoe UI",11);
  Controls.Add(new Label{Left=30,Top=21,Width=480,Height=56,Text="Sala PC",Font=new Font("Segoe UI",27,FontStyle.Bold)});
  Controls.Add(new Label{Left=32,Top=76,Width=477,Height=26,Text="Juegos, aplicaciones y multimedia con mando"});
  status.Text="Instalación para este usuario · 1 GB libre\n"+dir+"\nSe creará un acceso en el escritorio.";
  Controls.AddRange(new Control[]{status,bar,go});AcceptButton=go;
  go.Click+=async (s,e)=>{
   go.Enabled=false;ControlBox=false;
   try{
    if(!File.Exists(Path.Combine(dir,"SalaPC.exe"))){
     status.Text="Preparando Playnite y Multimedia…";
     var progress=new Progress<int>(i=>bar.Value=i);
     await Task.Run(()=>Extract(dir,progress));
    }
    string exe=Path.Combine(dir,"SalaPC.exe");
    string desktop=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
    string shortcut=Path.Combine(desktop,"Sala PC 0.1.1.lnk");
    if(Directory.Exists(desktop)&&!File.Exists(shortcut)){
     try{
      dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
      dynamic link=shell.CreateShortcut(shortcut);
      link.TargetPath=exe;link.WorkingDirectory=dir;link.Save();
     }catch{MessageBox.Show("Instalado sin acceso directo. Abre "+exe);}
    }
    Process.Start(new ProcessStartInfo(exe){WorkingDirectory=dir});Close();
   }catch(Exception ex){MessageBox.Show(ex.Message,"Sala PC");ControlBox=true;go.Enabled=true;}
  };
  if(File.Exists(Path.Combine(dir,"SalaPC.exe"))){go.Text="Abrir Sala PC";status.Text="Ya tienes Sala PC instalada en\n"+dir;}
 }
 static void Extract(string to,IProgress<int> progress){
  if(Directory.Exists(to))throw new IOException("La carpeta ya existe. No se sobrescribirán tus archivos.\n"+to);
  var root=Path.GetFullPath(to+".tmp-"+Guid.NewGuid().ToString("N"))+Path.DirectorySeparatorChar;
  Directory.CreateDirectory(root);
  using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Sala.zip"))
  using(var zip=new ZipArchive(stream,ZipArchiveMode.Read)){
   int n=0,last=-1;
   foreach(var entry in zip.Entries){
    var file=Path.GetFullPath(Path.Combine(root,entry.FullName));
    if(!file.StartsWith(root,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
    Directory.CreateDirectory(Path.GetDirectoryName(file));
    if(entry.Name.Length>0)entry.ExtractToFile(file);
    int now=100*(++n)/zip.Entries.Count;
    if(progress!=null&&last!=now){progress.Report(now);last=now;}
   }
  }
  if(!File.Exists(Path.Combine(root,"SalaPC.exe")))throw new InvalidDataException();
  Directory.Move(root.TrimEnd('\\'),to);
 }
 [STAThread] static int Main(string[] args){
  if(args.Length==2&&args[0]=="--extract"){try{Extract(args[1],null);return 0;}catch{return 1;}}
  Application.EnableVisualStyles();Application.Run(new Setup());return 0;
 }
}
