using System;
using System.IO;
using System.Diagnostics;
using System.Windows.Forms;
class Start{
 [STAThread]static void Main(string[] args){
  try{
   var dir=AppDomain.CurrentDomain.BaseDirectory;
   bool media=args.Length>0&&args[0]=="--media";
   if(!media&&(Process.GetProcessesByName("Playnite.FullscreenApp").Length>0||Process.GetProcessesByName("Playnite.DesktopApp").Length>0)){
    if(MessageBox.Show("Playnite ya está abierto. Ciérralo para entrar a Sala PC.\n\n¿Quieres abrir solo Multimedia?","Sala PC",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
    media=true;
   }
   if(media)dir=Path.Combine(dir,"Multimedia");
   var app=Path.Combine(dir,media?"CouchSala.exe":"Playnite.FullscreenApp.exe");
   if(!File.Exists(app))throw new Exception("Extrae todo el ZIP antes de abrir Sala PC.");
   Process.Start(new ProcessStartInfo(app){WorkingDirectory=dir});
  }catch(Exception e){MessageBox.Show(e.Message,"Sala PC");}
 }
}
