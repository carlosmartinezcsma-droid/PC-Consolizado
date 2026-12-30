using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Diagnostics;
using System.Windows.Forms;
using System.Drawing;
using System.Threading.Tasks;
using System.Linq;

class Setup:Form{
 static readonly string Programs=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs");
 static readonly string DefaultDir=Path.Combine(Programs,"PCConsolizado");
 string dir=DefaultDir;
 Label pathLabel,detail,summary,brave;
 CheckBox startup,automatic;
 Button go,browse;
 ProgressBar bar;
 bool working;
 static string Pick(string parent){
  foreach(var name in new[]{"PCConsolizado","SalaPC-0.1.1","SalaPC"}){
   var path=Path.Combine(parent,name);
   if(Deploy.IsInstall(path))return path;
  }
  return Path.Combine(parent,"PCConsolizado");
 }
 Label Line(string s,int y,int h,int size=10,bool bold=false){
  var t=new Label{Left=28,Top=y,Width=586,Height=h,AutoEllipsis=true,Text=s,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=bold?Color.White:Color.FromArgb(197,219,244)};
  Controls.Add(t);return t;
 }
 Button Btn(string text,int x,int y,int w,Action action){
  var b=new Button{Left=x,Top=y,Width=w,Height=37,Text=text,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(31,62,96),ForeColor=Color.White,Cursor=Cursors.Hand};
  b.FlatAppearance.BorderSize=0; b.Click+=delegate{try{if(!working)action();}catch(Exception ex){MessageBox.Show(ex.Message,Text);}};
  Controls.Add(b);return b;
 }
 CheckBox Option(string text,int y){
  var b=new CheckBox{Text=text,Left=30,Top=y,Width=576,Height=29};Controls.Add(b);return b;
 }
 Setup(){
  Text="PC Consolizado  ·  "+Release.Current;AutoScaleMode=AutoScaleMode.Dpi;
  Font=new Font("Segoe UI",10);ClientSize=new Size(642,568);
  StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;
  BackColor=Color.FromArgb(9,22,43);ForeColor=Color.White;
  Line("PC Consolizado",18,49,24,true);
  summary=Line("",76,25,11,true);
  pathLabel=Line("",106,47);pathLabel.Width=437;
  browse=Btn("Elegir carpeta",477,102,134,()=>{using(var d=new FolderBrowserDialog{Description="Elige una instalación de Sala PC o una carpeta vacía",SelectedPath=Directory.Exists(dir)?dir:Programs})if(d.ShowDialog()==DialogResult.OK){dir=d.SelectedPath;RefreshPath();}});
  automatic=Option("Descargar actualizaciones firmadas y aplicarlas al volver a abrir",158);
  Line("Inicio de Windows",209,28,12,true);
  Line(Xbox.Info(),243,44);
  Btn("Ajustes de Xbox",29,290,168,Xbox.Settings);

  Btn("Ver estado",207,290,145,()=>MessageBox.Show(Xbox.Info(),Text));
  startup=Option("Abrir PC Consolizado al iniciar sesión en el escritorio de Windows",337);
  brave=Line("",373,45,10,true);
  detail=Line("",422,48);
  bar=new ProgressBar{Left=30,Top=475,Width=580,Height=5};Controls.Add(bar);
  go=Btn("Instalar y abrir",29,496,245,Install);go.BackColor=Color.FromArgb(25,97,191);
  Btn("Cancelar",478,496,132,Close);
  dir=Pick(Programs);RefreshPath();
  FormClosing+=delegate(object sender,FormClosingEventArgs e){if(working)e.Cancel=true;};
 }
 void RefreshPath(){
  bool existing=Deploy.IsInstall(dir);
  bool current=existing&&Deploy.Installed(dir)>=Release.Current;
  summary.Text=!existing?"Nueva instalación para tu usuario":current?"Ya está instalado. Se conservan los archivos.":"Actualizar sin borrar biblioteca, perfiles ni ajustes";
  pathLabel.Text=dir;
  automatic.Checked=!File.Exists(Path.Combine(dir,"sin-actualizaciones.txt"));automatic.Enabled=!current;
  startup.Checked=false;
  startup.Visible=startup.Enabled=!current&&!Xbox.Unknown&&!Xbox.Configured&&!Xbox.Any&&!Xbox.StartupExists;
  try{
   bool found=BraveSetup.Installed();
   brave.Text=found?"Brave detectado. Se mantendrá tu instalación actual.":"Se descargará e instalará Brave automáticamente para navegar en Sala.";
   go.Text=current?(found?"Abrir PC Consolizado":"Instalar Brave y abrir"):existing?"Actualizar y abrir":"Instalar y abrir";
  }catch{brave.Text="No se pudo comprobar Brave. Se volverá a intentar al abrir.";go.Text="Continuar";}
  detail.Text="El navegador de Sala usa un perfil separado. Se conserva la configuración de inicio existente.";
 }
 static void Shortcut(string folder,string dir,string args){
  if(!Directory.Exists(folder))return;
  string path=Path.Combine(folder,"PC Consolizado.lnk");
  if(File.Exists(path))return;
  dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
  dynamic link=shell.CreateShortcut(path);link.TargetPath=Path.Combine(dir,"PC Consolizado.exe");
  link.WorkingDirectory=dir;link.Arguments=args;link.Save();
 }
 async void Install(){
  working=true;go.Enabled=browse.Enabled=automatic.Enabled=startup.Enabled=false;
  try{
   bool existing=Deploy.IsInstall(dir);
   bool current=existing&&Deploy.Installed(dir)>=Release.Current;
   if(!current){
    bool auto=automatic.Checked;
    summary.Text=existing?"Actualizando la aplicación…":"Instalando…";
    var report=new Progress<int>(i=>bar.Value=i);
    await Task.Run(()=>InstallAt(dir,report,auto));
    if(dir.StartsWith(Programs+"\\",StringComparison.OrdinalIgnoreCase)||!existing)Shortcut(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),dir,"");
    Xbox.Read();
    if(startup.Checked&&!Xbox.Configured&&!Xbox.Any&&!Xbox.StartupExists&&!Xbox.Unknown)Shortcut(Environment.GetFolderPath(Environment.SpecialFolder.Startup),dir,"--inicio");
   }
   try{
    if(!BraveSetup.Installed()){
     summary.Text="Preparando Brave para Multimedia…";
     brave.Text="Descargando Brave desde su publicación oficial…";bar.Value=0;
     var progress=new Progress<int>(i=>{bar.Value=i;if(i>=95)brave.Text="Verificando e instalando Brave…";});
     await Task.Run(()=>BraveSetup.Ensure(BraveSetup.Installed,BraveSetup.Download,BraveSetup.Launch,progress));
     bar.Value=100;
    }
   }catch(Exception error){
    MessageBox.Show(this,"PC Consolizado está instalado. No se pudo preparar Brave.\n\n"+error.GetBaseException().Message+"\n\nPuedes usar Juegos y volver a ejecutar este instalador para reintentar la instalación del navegador.",Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);
   }
   Process.Start(new ProcessStartInfo(Path.Combine(dir,"SalaPC.exe")){WorkingDirectory=dir});working=false;Close();
  }catch(Exception ex){working=false;MessageBox.Show(ex.GetBaseException().Message,Text);go.Enabled=browse.Enabled=true;RefreshPath();}
 }
 internal static void InstallAt(string dir,IProgress<int> report,bool auto){
  using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Sala.zip")){
   if(Deploy.IsInstall(dir)){
    using(Deploy.Lock(dir)){
     Deploy.Recover(dir);
     if(Deploy.Installed(dir)>=Release.Current)return;
     Deploy.Apply(stream,dir,Release.Current,true,report);
    }
   }else{
    if(Directory.Exists(dir)&&Directory.EnumerateFileSystemEntries(dir).Any())throw new IOException("Elige una carpeta vacía o una instalación reconocida.");
    var root=Path.GetFullPath(dir)+".tmp-"+Guid.NewGuid().ToString("N");
    Directory.CreateDirectory(root);
    try{
     using(var zip=new ZipArchive(stream,ZipArchiveMode.Read,true)){
      int n=0;
      foreach(var entry in zip.Entries){
       if(entry.Name.Length==0)continue;
       string file=Deploy.Safe(root,entry.FullName);
       Directory.CreateDirectory(Path.GetDirectoryName(file));entry.ExtractToFile(file);
       if(report!=null&&++n%14==0)report.Report(n*100/zip.Entries.Count);
      }
     }
     if(!Deploy.IsInstall(root)||Deploy.Installed(root)!=Release.Current)throw new InvalidDataException();
     if(!Directory.Exists(dir))Directory.Move(root,dir);
     else{
      if(Directory.EnumerateFileSystemEntries(dir).Any())throw new IOException("La carpeta dejó de estar vacía.");
      foreach(var folder in Directory.GetDirectories(root))Directory.Move(folder,Path.Combine(dir,Path.GetFileName(folder)));
      foreach(var file in Directory.GetFiles(root).OrderBy(x=>Path.GetFileName(x)=="SalaPC.exe"?1:0))File.Move(file,Path.Combine(dir,Path.GetFileName(file)));
     }
    }finally{Deploy.Clear(root);}
   }
   var flag=Deploy.Safe(dir,"sin-actualizaciones.txt");
   if(!auto&&!File.Exists(flag))File.WriteAllText(flag,"Elimina este archivo para reactivar las actualizaciones.");
   else if(auto&&File.Exists(flag))File.Delete(flag);
  }
 }
 [STAThread] static int Main(string[] args){
  if(args.Length==2&&args[0]=="--extract"){
   if(Directory.Exists(args[1]))return 2;
   try{InstallAt(args[1],null,true);return 0;}catch{return 1;}
  }
  Application.EnableVisualStyles();Application.Run(new Setup());return 0;
 }
}
