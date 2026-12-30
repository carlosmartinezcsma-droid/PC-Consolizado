using System.Windows.Automation;
using System.Text.RegularExpressions;
using System;
using System.Diagnostics;
using System.Threading;
using System.Runtime.InteropServices;
class SalaPad {
 [StructLayout(LayoutKind.Sequential)]struct Pad{public uint packet;public ushort b;public byte l,r;public short x,y,u,v;}
 [DllImport("xinput1_4.dll")]static extern int XInputGetState(int index,out Pad p);
 [DllImport("user32")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32")]static extern uint GetWindowThreadProcessId(IntPtr hwnd,out int pid);
 [DllImport("user32")]static extern bool GetWindowRect(IntPtr hwnd,out Rect rect);
 [DllImport("user32")]static extern bool GetCursorPos(out Point pt);
 [DllImport("user32")]static extern bool SetCursorPos(int x,int y);
 [DllImport("user32")]static extern IntPtr WindowFromPoint(Point pt);
 [DllImport("user32")]static extern IntPtr GetAncestor(IntPtr hwnd,int flags);
 [DllImport("user32")]static extern void mouse_event(int flags,int x,int y,int data,IntPtr info);
 [DllImport("user32")]static extern bool SetProcessDPIAware();
 struct Rect{public int x,y,r,b;}
 struct Point{public int x,y;}
 static int host;static volatile int chrome;
 static bool Allowed(out IntPtr w){
  w=GetForegroundWindow();int pid;GetWindowThreadProcessId(w,out pid);
  return pid!=0&&(pid==host||pid==chrome);
 }
 [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
 [DllImport("user32.dll")]static extern void keybd_event(byte key,byte scan,uint flags,UIntPtr extra);
 [DllImport("user32.dll")]static extern uint SendInput(uint n,Input[] input,int size);
 [StructLayout(LayoutKind.Explicit,Size=40)]struct Input {
  [FieldOffset(0)]public int type;
  [FieldOffset(10)]public ushort unicode;
  [FieldOffset(12)]public uint flags;
 }
 static void Key(byte k,bool up){keybd_event(k,0,(uint)((up?2:0)|((k>=33&&k<=40)?1:0)),UIntPtr.Zero);}
 static void PlainCommand(IntPtr w,string cmd,int code){
  int pid;GetWindowThreadProcessId(w,out pid);
  if(pid==0||pid!=chrome||GetForegroundWindow()!=w)return;
  if(cmd=="Exit"){PostMessage(w,16,IntPtr.Zero,IntPtr.Zero);return;}
  if(cmd=="U"&&code>=32&&code<=65535){
   Input down=new Input{type=1,unicode=(ushort)code,flags=4},up=down;up.flags=6;
   SendInput(2,new Input[]{down,up},40);return;
  }
  if(cmd!="K")return;
  if(code==-27){if(watching){Key(18,false);Key(37,false);Key(37,true);Key(18,true);return;}code=27;}
  if(code==-9){Key(16,false);Key(9,false);Key(9,true);Key(16,true);return;}
  if(((code==119||code==120)&&crunchy!=0)||code==9||code==13||code==8||code==27||code==32||(code>=37&&code<=40)){
   Key((byte)code,false);Key((byte)code,true);
  }
 }
 static volatile int crunchy;
 static volatile bool watching;
 static AutomationElement Doc(IntPtr w){
  int id;GetWindowThreadProcessId(w,out id);
  if(id==0||id!=crunchy||id!=chrome||GetForegroundWindow()!=w)return null;
  return AutomationElement.FromHandle(w).FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Document));
 }
 static string Url(AutomationElement doc){
  if(doc==null)return "";
  return doc.GetCurrentPropertyValue(ValuePattern.ValueProperty) as string??"";
 }
 static AutomationElement FindControl(AutomationElement doc,string pattern){
  var list=doc.FindAll(TreeScope.Descendants,new AndCondition(new PropertyCondition(AutomationElement.IsOffscreenProperty,false),new OrCondition(new PropertyCondition(AutomationElement.IsInvokePatternAvailableProperty,true),new PropertyCondition(AutomationElement.IsSelectionItemPatternAvailableProperty,true))));
  foreach(AutomationElement el in list)if(Regex.IsMatch(el.Current.Name.Trim(),pattern,RegexOptions.IgnoreCase))return el;
  return null;
 }
 static bool Act(IntPtr w,AutomationElement doc,string url,string pattern){
  var el=FindControl(doc,pattern);object p;
  if(el==null||w!=GetForegroundWindow()||chrome!=crunchy||crunchy==0||Url(doc)!=url||!el.Current.IsEnabled)return false;
  if(el.TryGetCurrentPattern(SelectionItemPattern.Pattern,out p)){((SelectionItemPattern)p).Select();return true;}
  if(el.TryGetCurrentPattern(InvokePattern.Pattern,out p)){((InvokePattern)p).Invoke();return true;}
  return false;
 }
 static void Quality(){
  string last="";int tries=0;
  while(true){
   Thread.Sleep(2800);
   if(crunchy==0){watching=false;last="";continue;}
   try{
    IntPtr w=GetForegroundWindow();var doc=Doc(w);string url=Url(doc);
    watching=Regex.IsMatch(url,@"^https://(www\.)?crunchyroll\.com/(?:[\w-]+/)?watch/",RegexOptions.IgnoreCase);
    if(url!=last){last=url;tries=0;}
    if(!watching||tries++>=5)continue;
    string gear=@"^(?:player settings|playback settings|settings|ajustes|configuraci[oó]n|configuraciones)(?: de reproducci[oó]n)?$";
    string qual=@"^(?:video quality|quality|calidad(?: de v[ií]deo)?)(?:$|[\s:])";
    if(FindControl(doc,qual)!=null||!Act(w,doc,url,gear))continue;
    tries=6;Thread.Sleep(450);
    if(Act(w,doc,url,qual)){
     Thread.Sleep(400);
     Act(w,doc,url,@"^(?:m[aá]s alta|highest|highest quality|best)(?:$|[\s:])");
     Thread.Sleep(320);
    }
    if(FindControl(doc,qual)!=null)Act(w,doc,url,gear);
   }catch{watching=false;}
  }
 }
 static int pending;
 static AutoResetEvent moveEvent=new AutoResetEvent(false);
 static void MoveFocus(){
  while(true){
   moveEvent.WaitOne();
   int d=Interlocked.Exchange(ref pending,0);
   if(d==0||crunchy==0)continue;
   IntPtr w=GetForegroundWindow();
   try{
    var doc=Doc(w);string url=Url(doc);
    if(!Regex.IsMatch(url,@"^https://(www\.)?crunchyroll\.com/",RegexOptions.IgnoreCase)){PlainCommand(w,"K",(d&5)!=0?-9:9);continue;}
    var focus=AutomationElement.FocusedElement;
    var r=focus.Current.BoundingRectangle;
    var area=doc.Current.BoundingRectangle;
    bool vertical=(d&3)!=0,first=r.IsEmpty||r.Width>area.Width*.95||focus.Current.ControlType==ControlType.Document;
    if(watching&&!first&&(focus.Current.ControlType==ControlType.Slider||focus.Current.ControlType==ControlType.Edit)){PlainCommand(w,"K",d==1?38:d==2?40:d==4?37:39);continue;}
    double x=first?area.Left+area.Width*.18:r.Left+r.Width/2,y=first?area.Top+area.Height*.32:r.Top+r.Height/2;
    double best=double.MaxValue;AutomationElement next=null;
    var els=doc.FindAll(TreeScope.Descendants,new AndCondition(new PropertyCondition(AutomationElement.IsKeyboardFocusableProperty,true),new PropertyCondition(AutomationElement.IsOffscreenProperty,false)));
    foreach(AutomationElement el in els){
     var box=el.Current.BoundingRectangle;
     if(box.Width<12||box.Height<10||box.Height>area.Height*.93)continue;
     double dx=box.Left+box.Width/2-x,dy=box.Top+box.Height/2-y;
     double forward=(vertical?dy:dx)*((d&5)!=0?-1:1);
     if(!first&&forward<9)continue;
     double dist=first?Math.Sqrt(dx*dx+dy*dy):forward+2*Math.Abs(vertical?dx:dy);
     if(dist<best){best=dist;next=el;}
    }
    if(w!=GetForegroundWindow()||crunchy==0||url!=Url(doc))continue;
    if(next!=null){next.SetFocus();continue;}
   }catch{}
   if(crunchy!=0)PlainCommand(w,"K",(d&5)!=0?-9:9);
  }
 }


 static void Probe(){
  new Thread(delegate(){
   try{
    string profile=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"Sala Multimedia\Crunchyroll");
    int match=0;
    using(var query=new System.Management.ManagementObjectSearcher("SELECT ProcessId,CommandLine FROM Win32_Process WHERE Name='chrome.exe'")){
     foreach(System.Management.ManagementObject row in query.Get()){
      string args=row["CommandLine"] as string;
      if(args==null||args.Contains("--type=")||args.Replace("\"","").IndexOf("--user-data-dir="+profile+" ",StringComparison.OrdinalIgnoreCase)<0)continue;
      int id=Convert.ToInt32(row["ProcessId"]);
      try{using(var pr=Process.GetProcessById(id)){if(pr.MainWindowHandle!=IntPtr.Zero){match=id;break;}}}catch{}
     }
    }
    Console.WriteLine("Crunchy:"+match);
   }catch{Console.WriteLine("Crunchy:0");}
  }){IsBackground=true}.Start();
 }

 static void Main(string[] args){
  host=int.Parse(args[0]);new Thread(Quality){IsBackground=true}.Start();SetProcessDPIAware();
  var thread=new Thread(Read){IsBackground=true};thread.Start();
  string line;
  while((line=Console.ReadLine())!=null&&line!="Q"){
   string[] a=line.Split(' ');int x=0,y=0;
   if(a.Length>1&&!int.TryParse(a[1],out x))continue;
   if(a.Length>2&&!int.TryParse(a[2],out y))continue;
   if(a[0]=="Probe"){Probe();continue;}
   if(a[0]=="KB"){keyboard=x==1;continue;}
   if(a[0]=="C"){if(chrome!=x){lastTitle=-2000;episodeTitle=false;EndDot();keyboard=false;lastCr=-1;lastDir=0;pointer=false;}chrome=x;crunchy=y==1?x:0;watching=false;continue;}
   Point p;IntPtr w;Rect r;
   if(!Allowed(out w)||!GetCursorPos(out p)||!GetWindowRect(w,out r))continue;
   if(a[0]=="D"&&crunchy!=0){Interlocked.Exchange(ref pending,x);moveEvent.Set();continue;}
   if(a[0]=="K"||a[0]=="Exit"||a[0]=="U"){PlainCommand(w,a[0],x);continue;}
   if(a[0]=="M"){
    SetCursorPos(Math.Max(r.x+6,Math.Min(r.r-7,p.x+x)),Math.Max(r.y+6,Math.Min(r.b-7,p.y+y)));
   }else if(GetAncestor(WindowFromPoint(p),2)==w&&GetForegroundWindow()==w){
    if(a[0]=="W")mouse_event(2048,0,0,x,IntPtr.Zero);
    if(a[0]=="L"||a[0]=="R"){int k=a[0]=="L"?2:8;mouse_event(k,0,0,0,IntPtr.Zero);mouse_event(k*2,0,0,0,IntPtr.Zero);}
   }
  }
 }
 static volatile bool keyboard;
 static int lastCr=-1,lastDir=0;
 static long nextDir=0,nextWheel=0,lastMarker=0;
 static bool pointer=false;
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern IntPtr CreateWaitableTimerEx(IntPtr a,string name,uint flags,uint access);
 [DllImport("kernel32.dll")]static extern bool SetWaitableTimer(IntPtr h,ref long due,int period,IntPtr callback,IntPtr arg,bool resume);
 [DllImport("kernel32.dll")]static extern uint WaitForSingleObject(IntPtr h,uint timeout);
 static double carryX,carryY;
 static long lastMove;
 static int Step(double n,ref double carry){
  double full=n+carry;
  int px=(int)Math.Round(full);
  carry=full-px;
  return px;
 }
 static void Motion(int x,int y,long now,out int dx,out int dy){
  double mag=Math.Sqrt((double)x*x+(double)y*y);
  if(mag<=6500){dx=dy=0;carryX=carryY=0;lastMove=0;return;}
  long elapsed=lastMove==0?8:Math.Min(18,Math.Max(1,now-lastMove));
  lastMove=now;
  double scale=elapsed*1.65*Math.Pow(Math.Min(1,(mag-6500)/26268),1.55)/mag;
  dx=Step(x*scale,ref carryX);dy=Step(y*scale,ref carryY);
 }
 static void Pause(IntPtr timer,int ms){
  long due=-10000L*ms;
  if(timer!=IntPtr.Zero&&SetWaitableTimer(timer,ref due,0,IntPtr.Zero,IntPtr.Zero,false)){WaitForSingleObject(timer,(uint)(ms+12));return;}
  Thread.Sleep(ms);
 }

 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr w,System.Text.StringBuilder text,int size);
 static long lastTitle=-2000;
 static bool episodeTitle;
 static bool Episode(IntPtr w,long now){
  if(now-lastTitle>750){
   lastTitle=now;
   var title=new System.Text.StringBuilder(512);
   GetWindowText(w,title,title.Capacity);
   episodeTitle=Regex.IsMatch(title.ToString(),@"(?:- Ver en Crunchyroll|- Watch on Crunchyroll|Watch .+ on Crunchyroll| - Assistir na Crunchyroll)",RegexOptions.IgnoreCase);
  }
  return episodeTitle||watching;
 }
 static int wiggle=0;
 static void Reveal(IntPtr w){
  Rect r;
  if(!GetWindowRect(w,out r)||GetForegroundWindow()!=w)return;
  int cx=r.x+(r.r-r.x)/2,cy=r.y+(r.b-r.y)*73/100;
  wiggle=wiggle==0?5:0;
  SetCursorPos(cx+wiggle,cy);
  mouse_event(1,1,0,0,IntPtr.Zero);
 }
 sealed class Indicator:System.Windows.Forms.Form {
  protected override bool ShowWithoutActivation {get{return true;}}
  protected override System.Windows.Forms.CreateParams CreateParams{
   get{var p=base.CreateParams;p.ExStyle|=0x080800A0;return p;}
  }
  public Indicator(){
   AutoScaleMode=System.Windows.Forms.AutoScaleMode.None;
   FormBorderStyle=System.Windows.Forms.FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
   StartPosition=System.Windows.Forms.FormStartPosition.Manual;
   BackColor=System.Drawing.Color.Magenta;TransparencyKey=BackColor;ClientSize=new System.Drawing.Size(36,36);
   DoubleBuffered=true;
  }
  protected override void OnPaint(System.Windows.Forms.PaintEventArgs e){
   var g=e.Graphics;
   g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   g.FillEllipse(System.Drawing.Brushes.MidnightBlue,0,0,35,35);
   g.FillEllipse(System.Drawing.Brushes.White,2,2,31,31);
   g.FillEllipse(System.Drawing.Brushes.DodgerBlue,6,6,23,23);
  }
  protected override void WndProc(ref System.Windows.Forms.Message m){
   if(m.Msg==0x84){m.Result=new IntPtr(-1);return;}
   base.WndProc(ref m);
  }
 }
 static volatile Indicator dot;
 static int pendingDot;
 static volatile bool startedDot;
 static void DisplayDot(IntPtr w){
  if(!startedDot){
   startedDot=true;
   var ui=new Thread(delegate(){
    try{
     Indicator form=new Indicator();
     IntPtr h=form.Handle;dot=form;
     var check=new System.Windows.Forms.Timer{Interval=90};
     check.Tick+=delegate{if(form.Visible&&(keyboard||crunchy==0||Environment.TickCount-lastDot>3500||GetForegroundWindow()!=dotHost))form.Hide();};
     check.Start();System.Windows.Forms.Application.Run();
    }catch{}finally{dot=null;startedDot=false;}
   }){IsBackground=true};
   ui.SetApartmentState(ApartmentState.STA);ui.Start();
  }
  dotHost=w;lastDot=Environment.TickCount;
  Indicator f=dot;
  if(f==null||Interlocked.Exchange(ref pendingDot,1)!=0)return;
  f.BeginInvoke((Action)delegate{
   Interlocked.Exchange(ref pendingDot,0);Point p;
   if(GetForegroundWindow()!=w||!GetCursorPos(out p)||keyboard||crunchy==0||Environment.TickCount-lastDot>3500)return;
   f.Location=new System.Drawing.Point(p.x-18,p.y-18);
   if(!f.Visible)f.Show();
  });
 }
 static volatile int lastDot;
 static IntPtr dotHost;
 static void EndDot(){lastDot=unchecked(Environment.TickCount-5000);}


 static void Direct(IntPtr w,int b,int x,int y,int v,long now){
  int pid;GetWindowThreadProcessId(w,out pid);
  if(pid!=crunchy||pid==0||GetForegroundWindow()!=w)return;
  int hit=b&~(lastCr<0?b&4096:lastCr);lastCr=b;
  if((hit&32768)!=0){PlainCommand(w,"Exit",0);return;}
  if(keyboard){
   if(now>=lastMarker){PlainCommand(w,"K",119);lastMarker=now+500;}
   return;
  }
  if((hit&16)!=0){PlainCommand(w,"K",119);Console.WriteLine("CrKeyboard");return;}
  int d=b&15;
  if(d!=0){
   pointer=false;
   if(d!=lastDir||now>=nextDir){
    EndDot();if(Episode(w,now))Reveal(w);
    nextDir=now+(d==lastDir?190:410);
    PlainCommand(w,"K",(d&1)!=0?38:(d&2)!=0?40:(d&4)!=0?37:39);
   }
  }
  lastDir=d;
  int dx,dy;Motion(x,y,now,out dx,out dy);Point p;Rect r;
  if(!GetCursorPos(out p)||!GetWindowRect(w,out r))return;
  if(d==0&&(dx!=0||dy!=0)){
   pointer=true;
   if(p.x<r.x||p.x>=r.r||p.y<r.y||p.y>=r.b){p.x=(r.x+r.r)/2;p.y=(r.y+r.b)/2;}
   p.x=Math.Max(r.x+6,Math.Min(r.r-7,p.x+dx));p.y=Math.Max(r.y+6,Math.Min(r.b-7,p.y+dy));
   if(w==GetForegroundWindow()&&SetCursorPos(p.x,p.y)&&Episode(w,now))DisplayDot(w);
  }
  if(Math.Abs(v)>10500&&now>=nextWheel&&GetForegroundWindow()==w){
   mouse_event(2048,0,0,v>0?-120:120,IntPtr.Zero);nextWheel=now+80;
  }
  if((hit&(64|2048|128))!=0||((hit&4096)!=0&&pointer)){
   if(w==GetForegroundWindow()&&GetAncestor(WindowFromPoint(p),2)==w){
    mouse_event(2,0,0,0,IntPtr.Zero);mouse_event(4,0,0,0,IntPtr.Zero);
   }
  }else if((hit&4096)!=0)PlainCommand(w,"K",13);
  if((hit&32)!=0)PlainCommand(w,"K",120);
  if((hit&8192)!=0&&GetForegroundWindow()==w){EndDot();Key(16,false);Key(120,false);Key(120,true);Key(16,true);}
  if((hit&16384)!=0)PlainCommand(w,"K",32);
  if((hit&256)!=0)PlainCommand(w,"K",37);
  if((hit&512)!=0)PlainCommand(w,"K",39);
 }


 static void Read(){
  IntPtr timer=CreateWaitableTimerEx(IntPtr.Zero,null,2,0x100002);long[] retry=new long[4];bool wasExternal=false;long pulse=-2000;bool moved=false;int previous=-1;long t=0;var sw=Stopwatch.StartNew();
  while(true){try{
   if(crunchy!=0)Pause(timer,lastMove==0?10:7);else Thread.Sleep(16);IntPtr w;bool allowed=Allowed(out w);int owner;GetWindowThreadProcessId(w,out owner);bool external=chrome!=0&&owner==chrome;if(external!=wasExternal){Console.WriteLine(external?"Foreground:1":"Foreground:0");wasExternal=external;previous=-1;}if(!allowed){lastCr=-1;lastMove=0;previous=-1;Thread.Sleep(90);continue;}
   int b=0,x=0,y=0,v=0,lx=0;bool found=false;
   for(int i=0;i<4;i++){
    if(crunchy!=0&&sw.ElapsedMilliseconds<retry[i])continue;Pad p;if(XInputGetState(i,out p)!=0){retry[i]=sw.ElapsedMilliseconds+900+73*i;continue;}
    found=true;b|=p.b|(p.l>150?1024:0)|(p.r>150?2048:0);
    if(Math.Abs((int)p.x)>8500)lx=p.x;if(crunchy!=0){if((double)p.u*p.u+(double)p.v*p.v>42250000){x=p.u;y=-p.v;}}else{if(Math.Abs((int)p.u)>6500)x=p.u;if(Math.Abs((int)p.v)>6500)y=-p.v;}if(Math.Abs((int)p.y)>8500)v=-p.y;
   }
   if(!found){previous=-1;Thread.Sleep(200);continue;}
   if(crunchy!=0){
    int focused;GetWindowThreadProcessId(w,out focused);
    if(focused==crunchy){
     if((b&15)==0&&Math.Max(Math.Abs(lx),Math.Abs(v))>(lastDir==0?17000:12500)){
      bool vertical=Math.Abs(v)>Math.Abs(lx);
      if(lastDir!=0&&Math.Abs(Math.Abs(v)-Math.Abs(lx))<4800)vertical=(lastDir&3)!=0;
      b|=vertical?(v<0?1:2):(lx<0?4:8);
     }
     try{Direct(w,b,x,y,0,sw.ElapsedMilliseconds);}catch(Exception){lastCr=-1;}
     if(sw.ElapsedMilliseconds-pulse>1200){Console.WriteLine("CrReady");pulse=sw.ElapsedMilliseconds;}
     if(!keyboard){previous=-1;continue;}
    }
   }
   bool moving=x!=0||y!=0||v!=0;
   if(previous!=b||moving||moved||(b!=0&&sw.ElapsedMilliseconds-t>=90)){
    moved=moving;
    Console.WriteLine(b+","+x+","+y+","+v);previous=b;t=sw.ElapsedMilliseconds;
   }
  }catch{Thread.Sleep(200);}}
 }
}


