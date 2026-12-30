using System;
using System.IO;
using Microsoft.Win32;
class XboxTests{
 static void Assert(bool ok){if(!ok)throw new Exception("Trial test failed");}
 static void Main(){
  Console.WriteLine(Xbox.Info()+" / "+XboxTrial.Block());
  Assert(Xbox.DefaultHome("")&&Xbox.DefaultHome("Microsoft.GamingApp_8wekyb3d8bbwe!Microsoft.Xbox.App")&&!Xbox.DefaultHome("My.Custom!App"));
  Assert(XboxTrial.Eligible(26100,8328,true,false,true));
  Assert(XboxTrial.Eligible(26200,10000,true,false,true));
  Assert(!XboxTrial.Eligible(26200,8327,true,false,true));
  Assert(!XboxTrial.Eligible(26200,9000,true,true,true));
  Assert(!XboxTrial.Eligible(26200,9000,false,false,true));
  Assert(!XboxTrial.Eligible(26200,9000,true,false,false));
  Assert(!XboxTrial.Eligible(19045,10000,true,false,true));
  string exe=@"D:\Música y juegos\PC Consolizado.exe";
  string home="ArtemShpynov.AnyFSE.test_by4wjhxmygwn4!App";
  for(int i=0;i<8;i++){
   string name="PCConsolizadoQA-"+Guid.NewGuid().ToString("N");
   string path=Path.GetFullPath(@"build\"+name+".json");
   const string h="GamingHomeApp",b="StartupToGamingHome";
   try{
    using(var key=Registry.CurrentUser.CreateSubKey(@"Software\"+name)){
     if(i==1)key.SetValue(h,"Original");
     if(i==2)key.SetValue(b,1);
     if(i==3)File.WriteAllText(path,"original");
     if(i==7||i==0){key.SetValue(h,"Microsoft.GamingApp_8wekyb3d8bbwe!Microsoft.Xbox.App");key.SetValue(b,0);}
     object old=key.GetValue(h),boot=key.GetValue(b);
     bool ran=false,failed=false;
     try{
      XboxTrial.Configure(key,path,exe,delegate{
       ran=true;
       Assert(XboxTrial.Correct(File.ReadAllText(path),exe));
       if(i==4||i==7)throw new OperationCanceledException();
       if(i!=5)key.SetValue(h,home);
      },id=>id==home&&i!=6);
     }catch(IOException){failed=true;}catch(OperationCanceledException){failed=true;}
     Assert(failed==(i!=0));
     Assert(ran==(i==0||i>=4));
     if(i==0)Assert(object.Equals(key.GetValue(h),home)&&object.Equals(key.GetValue(b),1));
     else Assert(object.Equals(key.GetValue(h),old)&&object.Equals(key.GetValue(b),boot));
     if(i==3)Assert(File.ReadAllText(path)=="original");
    }
   }finally{Registry.CurrentUser.DeleteSubKey(@"Software\"+name,false);if(File.Exists(path))File.Delete(path);}
  }
  Console.WriteLine("OK eligibility, preservation, UAC cancellation, registration and launch settings (simulated)");
 }
}
