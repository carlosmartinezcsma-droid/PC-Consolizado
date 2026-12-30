using System;
using System.IO;
class BraveTests{
 static void Main(string[] args){
  Console.WriteLine("Brave detected: "+BraveSetup.Installed());
  Action<string,IProgress<int>> fail=(f,p)=>{throw new Exception("unexpected download");};
  Action<string> skip=f=>{throw new Exception("unexpected launch");};
  BraveSetup.Ensure(()=>true,fail,skip,null);
  Console.WriteLine("OK existing installation skipped");
  bool done=false;
  Action<string,IProgress<int>> copy=(f,p)=>File.Copy(args[0],f);
  BraveSetup.Ensure(()=>done,copy,f=>done=true,null);
  Console.WriteLine("OK genuine download verified, simulated installer");
  int count=0;
  BraveSetup.Ensure(()=>++count>1,copy,skip,null);
  Console.WriteLine("OK concurrent install skipped");
  try{BraveSetup.Ensure(()=>false,(f,p)=>File.WriteAllText(f,"invalid"),skip,null);throw new Exception("untrusted file accepted");}
  catch(InvalidDataException){Console.WriteLine("OK invalid file rejected");}
 }
}
