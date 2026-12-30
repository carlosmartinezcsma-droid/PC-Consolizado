using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
class Start {
 [STAThread] static int Main(string[] args){
  var root=AppDomain.CurrentDomain.BaseDirectory;
  try{
   if(Directory.Exists(Path.Combine(root,".pc-transaction")))using(Deploy.Lock(root))Deploy.Recover(root);
   // Cargar desde memoria permite renovar el motor sin dejar bloqueada su DLL.
   var engine=Assembly.Load(File.ReadAllBytes(Path.Combine(root,"Consola.dll"))).GetType("ConsoleEngine");
   return (int)engine.GetMethod("Run").Invoke(null,new object[]{args});
  }catch(Exception error){
   if(Array.IndexOf(args,"--buscar")<0)MessageBox.Show(error.GetBaseException().Message+"\nCierra otras instancias y vuelve a abrir PC Consolizado.","PC Consolizado");
   return 1;
  }
 }
}
