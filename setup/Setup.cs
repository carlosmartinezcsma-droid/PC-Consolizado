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
 CheckBox startup,automatic,any;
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
  Text="PC Consolizado  ·  "+Release.Current+"  ·  Inicio Xbox beta 3";AutoScaleMode=AutoScaleMode.Dpi;
  Font=new Font("Segoe UI",10);ClientSize=new Size(642,610);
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
  Btn("Guía de AnyFSE",207,290,174,Guide);
  Btn("Ver estado",391,290,145,()=>MessageBox.Show(Xbox.Info(),Text));
  startup=Option("Abrir PC Consolizado al iniciar sesión en el escritorio de Windows",337);
  any=Option("Modo consola portátil · Instalar AnyFSE e iniciar en modo Xbox",368);
  any.CheckedChanged+=delegate{if(any.Checked)startup.Checked=false;};
  startup.CheckedChanged+=delegate{if(startup.Checked)any.Checked=false;};
  detail=Line("",405,52);
  brave=Line("",458,44,10,true);
  bar=new ProgressBar{Left=30,Top=514,Width=580,Height=5};Controls.Add(bar);
  go=Btn("Instalar y abrir",29,535,245,Install);go.BackColor=Color.FromArgb(25,97,191);
  Btn("Cancelar",478,535,132,Close);
  dir=Pick(Programs);RefreshPath();
  FormClosing+=delegate(object sender,FormClosingEventArgs e){if(working)e.Cancel=true;};
 }
 void RefreshPath(){
  bool existing=Deploy.IsInstall(dir);
  bool current=existing&&Deploy.Installed(dir)>=Release.Current;
  summary.Text=!existing?"Nueva instalación para tu usuario":current?"Ya está instalado. Se conservan los archivos.":"Actualizar sin borrar biblioteca, perfiles ni ajustes";
  pathLabel.Text=dir;
  automatic.Checked=!File.Exists(Path.Combine(dir,"sin-actualizaciones.txt"));automatic.Enabled=!current;
  startup.Checked=any.Checked=false;
  string reason=XboxTrial.Block();
  startup.Visible=startup.Enabled=!current&&!Xbox.Unknown&&!Xbox.Configured&&!Xbox.Any&&!Xbox.StartupExists;
  any.Visible=true;any.Enabled=reason.Length==0;
  detail.Top=405;detail.Height=52;
  detail.Text=any.Enabled?"Opcional. AnyFSE puede cambiar el tipo de dispositivo para todo el equipo. Requiere permisos de administrador.":reason;
  any.Top=startup.Enabled?368:337;
  try{
   bool found=BraveSetup.Installed();
   brave.Text=found?"Brave detectado. Se mantendrá tu instalación actual.":"Se descargará e instalará Brave automáticamente para navegar en Sala.";
   go.Text=current?(found?"Abrir PC Consolizado":"Instalar Brave y abrir"):existing?"Actualizar y abrir":"Instalar y abrir";
  }catch{brave.Text="No se pudo comprobar Brave. Se volverá a intentar al abrir.";go.Text="Continuar";}
 }
 void Guide(){
  string exe=Path.Combine(dir,"PC Consolizado.exe");if(!File.Exists(exe))exe=Path.Combine(dir,"SalaPC.exe");
  if(!File.Exists(exe)){MessageBox.Show("Primero instala PC Consolizado. Después abre de nuevo el instalador y elige Guía de AnyFSE.",Text);return;}
  Xbox.Read();
  string guide="En los ajustes de AnyFSE elige un ejecutable personalizado y selecciona:\n\n"+exe+"\n\nArgumento opcional: --anyfse\n\nEn Configuración > Juegos > Modo Xbox elige AnyFSE como inicio y activa la entrada al iniciar sesión si Windows la ofrece. Si no aparece, no se puede garantizar este modo. No se cambiarán tus ajustes automáticamente.\n\n";
  if(Xbox.Configured||Xbox.Any){MessageBox.Show(guide+"Se detectó una configuración previa. Puedes comprobarla desde Inicio > AnyFSE.",Text);return;}
  if(MessageBox.Show(guide+"¿Abrir AnyFSE en Microsoft Store?",Text,MessageBoxButtons.YesNo)==DialogResult.Yes)Xbox.OpenAny();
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
    bool trial=any.Enabled&&any.Checked;
  if(trial&&MessageBox.Show(this,XboxTrial.Warning,"Inicio Xbox experimental",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
  working=true;go.Enabled=browse.Enabled=automatic.Enabled=startup.Enabled=any.Enabled=false;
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
   if(trial){
    summary.Text="Verificando e instalando AnyFSE…";
    detail.Text="Acepta el aviso de Windows solo desde la misma cuenta. Espera a que termine el registro.";
    try{
     await Task.Run(()=>XboxTrial.Install(dir));
     MessageBox.Show(this,"Windows guardó AnyFSE como inicio de PC Consolizado. Reinicia cuando quieras para probarlo. Si Windows lo ignora, revisa Configuración > Juegos > Modo Xbox.",Text);
    }catch(Exception failure){
     MessageBox.Show(this,"PC Consolizado está instalado. La configuración de Xbox no se completó.\n\n"+failure.GetBaseException().Message+"\n\nSi AnyFSE llegó a instalarse, revisa Configuración > Juegos y desinstálalo desde Aplicaciones para revertir sus cambios. No se reinició el PC.",Text);
     working=false;go.Enabled=browse.Enabled=true;RefreshPath();return;
    }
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
