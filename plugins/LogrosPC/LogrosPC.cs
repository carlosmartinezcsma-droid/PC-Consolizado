using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Playnite.SDK;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;
using Playnite.SDK.Controls;
using Microsoft.Win32;
using Map=System.Collections.Generic.Dictionary<string,object>;

public sealed class LocalProgress : GenericPlugin {
 public override Guid Id { get {return new Guid("8358f709-1f33-4d31-aba7-3627dc2d0717");} }
 public LocalProgress(IPlayniteAPI api):base(api) {
  Datos.Api=api; Properties=new GenericPluginProperties();
  AddCustomElementSupport(new AddCustomElementSupportArgs{SourceName="LogrosPC",ElementList=new List<string>{"Resumen","Marca"}});
 }

 public override void OnGameStarting(Playnite.SDK.Events.OnGameStartingEventArgs a){AutoGames.Play(a.Game.Id,true);}
 public override void OnGameStarted(Playnite.SDK.Events.OnGameStartedEventArgs a){AutoGames.Play(a.Game.Id,true);}
 public override void OnGameStartupCancelled(Playnite.SDK.Events.OnGameStartupCancelledEventArgs a){AutoGames.Play(a.Game.Id,false);}
 public override void OnGameStopped(Playnite.SDK.Events.OnGameStoppedEventArgs a){AutoGames.Play(a.Game.Id,false);}
 public override void OnLibraryUpdated(Playnite.SDK.Events.OnLibraryUpdatedEventArgs a){AutoGames.AfterLibrary();}
 public override void OnApplicationStopped(Playnite.SDK.Events.OnApplicationStoppedEventArgs a){AutoGames.Stop();}
 public override void OnApplicationStarted(Playnite.SDK.Events.OnApplicationStartedEventArgs args){AutoGames.Start(GetPluginUserDataPath());}
 public override IEnumerable<GameMenuItem> GetGameMenuItems(GetGameMenuItemsArgs args){
  if(args.Games.Count==1 && PanelLogros.MainPanel!=null){
   Game game=args.Games[0];
   if(Datos.Lista(game).Count>0)yield return new GameMenuItem{Description="Ver trofeos",Action=a=>{
    var p=PanelLogros.MainPanel;if(p!=null)p.Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle,new Action(()=>p.Open(game)));
   }};
  }
 }
 public override Control GetGameViewControl(GetGameViewControlArgs args){if(args.Name=="Marca")return new Marca();return new PanelLogros();}
}
public class Ficha{
 public bool done;public string name,desc;public uint time;
}
public static class Datos {
 public static IPlayniteAPI Api;

 static object Get(Map m,string k){object v;return m!=null&&m.TryGetValue(k,out v)?v:null;}
 static string Local(object v){
  var m=v as Map;
  if(m==null)return v as string??"";
  return (Get(m,"spanish")??Get(m,"latam")??Get(m,"english")??"").ToString();
 }
 public static List<Ficha> Lista(Game g){
  var rows=new List<Ficha>();
  try{
   if(g==null)return rows;
   if(Sala.IsDusk(g))Dusk(rows);
   else if(g.PluginId.ToString()=="cb91dfc9-b977-43bf-8e70-55f46e410fab"){
    uint id;if(uint.TryParse(g.GameId,out id)){
     uint user=Convert.ToUInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam\ActiveProcess","ActiveUser",0));
     if(user==0)user=1141375602;
     Steam(Path.Combine(Sala.Steam,@"appcache\stats"),user.ToString(),id.ToString(),rows);
    }
   }
  }catch(Exception){rows.Clear();}
  return rows;
 }
 static string Str(BinaryReader r){
  var b=new List<byte>();byte c;
  while((c=r.ReadByte())!=0){if(b.Count>65536)throw new InvalidDataException();b.Add(c);}
  return Encoding.UTF8.GetString(b.ToArray());
 }
 static Map Read(BinaryReader r,int depth){
  if(depth>20)throw new InvalidDataException();
  Map a=new Map(StringComparer.OrdinalIgnoreCase);
  while(true){
   byte t=r.ReadByte(); if(t==8)return a;
   string k=Str(r);
   switch(t){
    case 0:a[k]=Read(r,depth+1);break;
    case 1:a[k]=Str(r);break;
    case 2:case 3:case 4:case 6:a[k]=r.ReadUInt32();break;
    case 7:case 10:a[k]=r.ReadUInt64();break;
    default:throw new InvalidDataException("tipo "+t);
   }
  }
 }
 static Map FileMap(string path){
  using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
  using(var r=new BinaryReader(f)){if(f.Length>16777216)throw new InvalidDataException();return Read(r,0);}
 }
 public static int[] Steam(string root,string user,string id,List<Ficha> rows){
  Map app=(Map)FileMap(Path.Combine(root,"UserGameStatsSchema_"+id+".bin"))[id];
  Map stats=(Map)app["stats"];
  Map saved=(Map)FileMap(Path.Combine(root,"UserGameStats_"+user+"_"+id+".bin"))["cache"];
  int total=0,ok=0;
  foreach(var p in stats){
   Map group=p.Value as Map;
   if(group==null||!group.ContainsKey("bits"))continue;
   Map bits=(Map)group["bits"];uint mask=0;
   if(saved.ContainsKey(p.Key))mask=Convert.ToUInt32(((Map)saved[p.Key])["data"]);
   foreach(var pair in bits){
    int i;if(!int.TryParse(pair.Key,out i)||i<0||i>31||!(pair.Value is Map))continue;
    bool earned=(mask&(1u<<i))!=0;total++;if(earned)ok++;
    Map bit=(Map)pair.Value,display=Get(bit,"display") as Map;
    string title=Local(Get(display,"name"));if(title=="")title=Local(Get(bit,"name"));
    string desc=Local(Get(display,"desc"));
    Map times=Get(Get(saved,p.Key) as Map,"AchievementTimes") as Map;
    rows.Add(new Ficha{done=earned,name=title,desc=desc,time=Convert.ToUInt32(Get(times,pair.Key)??0)});
   }
  }
  return new int[]{ok,total};
 }
 public static int[] Dusk(List<Ficha> rows){
  string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"TwilitRealm\Dusklight\achievements.json");
  Map data=new JavaScriptSerializer().Deserialize<Map>(File.ReadAllText(file));int total=0,ok=0;
  var names=new Dictionary<string,string>{{"a_big_heart","Un gran corazón"},{"all_bottles","Todas las botellas"},{"all_fish","Todos los peces"},{"all_hidden_skills","Todas las técnicas secretas"},{"all_letters","Todas las cartas"},{"all_poes","Todos los espectros"},{"back_in_time","Viaje al pasado"},{"bow_100m_hit","Acierto con arco a 100 m"},{"canoe_perfect","Recorrido perfecto en canoa"},{"cave_of_ordeals","Caverna de las Pruebas"},{"cave_of_ordeals_heartless","Caverna de las Pruebas sin corazones"},{"completionist","Completista"},{"cucco_control","Controla un cuco"},{"dark_hammer_one_hit","Martillo oscuro de un golpe"},{"earliest_master_sword","Espada Maestra lo antes posible"},{"early_city","Ciudad anticipada"},{"early_hidden_village","Poblado olvidado anticipado"},{"early_kakariko","Kakariko anticipado"},{"early_master_sword","Espada Maestra anticipada"},{"email_me","Envíame un correo"},{"fishing_rod_ganondorf","La caña de pescar y Ganondorf"},{"forest_temple_no_boomerang","Templo del Bosque sin bumerán"},{"friendly_fire","Fuego amigo"},{"ganondorf_3hit","Ganondorf en tres golpes"},{"goat_18s","Cabras en 18 segundos"},{"goat_20s","Cabras en 20 segundos"},{"goat_30s","Cabras en 30 segundos"},{"heavy_hitter","Golpe contundente"},{"hero_of_twilight","Héroe del Crepúsculo"},{"hylian_loach","Locha de Hyrule"},{"lakebed_before_lanayru","Santuario del Lago antes de Lanayru"},{"long_jump_attack","Ataque en salto largo"},{"no_deaths_clear","Completa el juego sin morir"},{"no_fish_suit","Sin traje zora"},{"null_item","Objeto nulo"},{"plumm_max","Puntuación máxima con Plumm"},{"princess_of_bugs","Princesa de los insectos"},{"rollgoal_8","Rollgoal 8"},{"rollgoal_all","Todos los niveles de Rollgoal"},{"rollstab_triple","Triple estocada en voltereta"},{"snowboard_70s","Descenso en 70 segundos"},{"speedrun_12h","Completa el juego en 12 horas"},{"speedrun_4h","Completa el juego en 4 horas"},{"speedrun_8h","Completa el juego en 8 horas"},{"stallord_skip","Salto de Stallord"},{"star_2_under_30s","Estrella 2 en menos de 30 segundos"},{"star_2_under_40s","Estrella 2 en menos de 40 segundos"},{"steal_from_trill","Roba en la tienda de Trill"},{"three_heart_clear","Completa el juego con tres corazones"},{"untouchable","Intocable"}};
  foreach(var item in data){Map row=item.Value as Map;if(row==null||!row.ContainsKey("unlocked"))continue;
   bool earned=true.Equals(row["unlocked"]);total++;if(earned)ok++;
   string title;if(!names.TryGetValue(item.Key,out title))title=item.Key.Replace('_',' ');
   rows.Add(new Ficha{done=earned,name=title,desc=!earned&&Convert.ToString(Get(row,"progress"))!="0"?"Progreso registrado · "+Get(row,"progress"):""});
  }
  return new int[]{ok,total};
 }
}
public sealed class Marca:PluginUserControl {
 public static string Media(Game g,bool logo){
  if(g==null)return null;
  if(Sala.IsDusk(g))return Path.Combine(g.InstallDirectory,"res")+Path.DirectorySeparatorChar+(logo?"logo.png":"prelaunch-bg.png");
  uint id;if(g.PluginId.ToString()!="cb91dfc9-b977-43bf-8e70-55f46e410fab"||!uint.TryParse(g.GameId,out id))return null;
  string dir=Path.Combine(Sala.Steam,@"appcache\librarycache",id.ToString());
  try{foreach(var f in Directory.EnumerateFiles(dir,logo?"logo.png":"library_hero.jpg",SearchOption.AllDirectories))return f;}catch{}
  return null;
 }
 public static Image Pic(string path,double w,double h){
  if(!File.Exists(path))return null;
  try{
   var b=new System.Windows.Media.Imaging.BitmapImage();b.BeginInit();b.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;b.DecodePixelWidth=(int)(w*1.25);b.UriSource=new Uri(path);b.EndInit();b.Freeze();
   return new Image{Source=b,MaxWidth=w,MaxHeight=h,Stretch=Stretch.Uniform,HorizontalAlignment=HorizontalAlignment.Left};
  }catch{return null;}
 }
 public Marca(){Focusable=false;Loaded+=delegate{Show(GameContext);};}
 public override void GameContextChanged(Game oldGame,Game newGame){Show(newGame);}
 void Show(Game g){
  if(g==null){Content=null;return;}
  var stack=new StackPanel();

  bool app=AutoGames.App(g);
  var img=Pic(Media(g,true),550,220);
  bool fallback=img==null&&!app;
  if(img==null && !String.IsNullOrWhiteSpace(g.Icon))try{img=Pic(Datos.Api.Database.GetFullFilePath(g.Icon),128,128);}catch{}
  if(fallback && img==null)stack.Children.Add(new Border{CornerRadius=new CornerRadius(18),Padding=new Thickness(20,10,20,10),HorizontalAlignment=HorizontalAlignment.Left,Background=new LinearGradientBrush(Colors.DarkSlateBlue,Colors.Teal,45),Child=new TextBlock{Text=AutoGames.Initials(g),FontFamily=new FontFamily("Segoe UI Black"),FontSize=54,Foreground=Brushes.White}});
  if(img!=null){
   img.Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=18,Opacity=0.65,ShadowDepth=3};
   stack.Children.Add(img);
  }
  var title=new TextBlock{Text=g.Name,FontFamily=new FontFamily(fallback?"Bahnschrift SemiBold":"Segoe UI"),FontSize=app?48:fallback?47:24,Foreground=Brushes.White,TextWrapping=TextWrapping.Wrap,MaxWidth=760,Margin=new Thickness(0,17,0,0)};
  title.Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=8,ShadowDepth=2};
  stack.Children.Add(title);Content=stack;
 }
}

public sealed class PanelLogros:PluginUserControl {
 TextBlock label=new TextBlock(), count=new TextBlock();
 Border fill=new Border();
 DispatcherTimer timer=new DispatcherTimer();
 System.Windows.Controls.Primitives.ButtonBase link;
 Grid holder,detail;
 StackPanel items;
 TextBlock head;
 Button prev,next,swap,close;
 int page;bool pending;
 List<Ficha> entries;
 static SolidColorBrush Ink(string hex){return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));}
 static TextBlock Line(string s,double size,string color="#FFFFFF",bool strong=false){
  return new TextBlock{Text=s,FontSize=size,FontFamily=new FontFamily(strong?"Segoe UI Semibold":"Segoe UI"),Foreground=Ink(color),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,3,0,3)};
 }
 Button Make(string title,int width,Action action){
  var b=(Button)Activator.CreateInstance(link.GetType());b.Content=title;b.Width=width;b.Height=64;b.FontSize=21;b.Margin=new Thickness(5);b.Focusable=true;
  b.Click+=delegate(object o,RoutedEventArgs e){e.Handled=true;action();};return b;
 }
 void HideList(){
  if(holder==null||detail==null)return;
  var old=detail;detail=null;holder.Children.Remove(old);entries=null;if(last!=null&&last.IsVisible&&last.Focus())return;if(link!=null&&link.IsVisible)link.Focus();
 }
 static string art=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,@"Themes\Fullscreen\Sala_0ec670be-33ee-47b6-991c-ba639289b114\Images");
 static Image Cup(bool done,int width){
  var icon=Marca.Pic(Path.Combine(art,done?"Trophy_Gold.png":"Trophy_Silver.png"),width,width*1.2);
  if(icon==null)return new Image{Width=width};
  icon.Opacity=done?1:0.38;icon.Width=width;icon.VerticalAlignment=VerticalAlignment.Center;return icon;
 }
 void Page(){
  var list=entries.FindAll(r=>r.done!=pending);
  int pages=(list.Count+3)/4;page=(page+pages)%pages;
  head.Text=(pending?"Pendientes":"Obtenidos")+"   ·   "+list.Count+"                                        "+(page+1)+"  /  "+pages;
  items.Children.Clear();
  for(int i=page*4;i<Math.Min(page*4+4,list.Count);i++){
   var r=list[i];var row=new Grid{Height=144,Margin=new Thickness(27,0,27,0)};
   row.Children.Add(Cup(r.done,50));
   var group=new StackPanel{Margin=new Thickness(82,0,0,0),VerticalAlignment=VerticalAlignment.Center};
   var top=new Grid();var title=Line(r.name,26,"#FFFFFF",true);title.Margin=new Thickness(0,0,160,4);title.TextTrimming=TextTrimming.CharacterEllipsis;title.TextWrapping=TextWrapping.NoWrap;top.Children.Add(title);
   string when=r.done?"Obtenido":"Pendiente";
   if(r.done&&r.time>0)when=new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddSeconds(r.time).ToLocalTime().ToString("dd/MM/yyyy");
   var date=Line(when,19,r.done?"#B4DFFF":"#B5BBC7");date.HorizontalAlignment=HorizontalAlignment.Right;top.Children.Add(date);group.Children.Add(top);
   if(!String.IsNullOrWhiteSpace(r.desc)){var desc=Line(r.desc,21,"#DFE5ED");desc.MaxHeight=84;desc.TextTrimming=TextTrimming.CharacterEllipsis;group.Children.Add(desc);}
   row.Children.Add(group);items.Children.Add(new Border{Child=row,Background=Ink("#14FFFFFF"),CornerRadius=new CornerRadius(14),Margin=new Thickness(0,0,0,9)});
  }
  swap.Content=pending?"Obtenidos":"Pendientes";
  swap.Visibility=list.Count==entries.Count?Visibility.Collapsed:Visibility.Visible;
  prev.Visibility=next.Visibility=pages==1?Visibility.Collapsed:Visibility.Visible;
 }
 void Clicked(object sender,RoutedEventArgs e){
  e.Handled=true;if(detail!=null){HideList();return;}
  Open(GameContext);
 }
 public static PanelLogros MainPanel;
 UIElement last;
 Window win;
 void Shortcut(object sender,System.Windows.Input.KeyEventArgs e){
  if(e.Key==System.Windows.Input.Key.F8 && !e.IsRepeat && win.IsActive){
   e.Handled=true;if(detail!=null)HideList();else Open(GameContext);
  }
 }
 public void Open(Game game){
  if(detail!=null || game==null || link==null)return;
  entries=Datos.Lista(game);if(entries.Count==0){Datos.Api.Dialogs.ShowMessage("No hay datos de trofeos locales para este título.",game.Name);return;}
  last=System.Windows.Input.Keyboard.FocusedElement as UIElement;
  entries.Sort((a,b)=>a.time==b.time?String.Compare(a.name,b.name):b.time.CompareTo(a.time));
  pending=!entries.Exists(r=>r.done);page=0;
  holder=null;
  for(DependencyObject a=link;a!=null;a=VisualTreeHelper.GetParent(a)){
   var root=a as Grid;if(root!=null&&(root.Name=="PART_MainHost"||root.Name=="SalaDetalles")){holder=root;break;}
  }
  if(holder==null)return;
  detail=new Grid{Background=Ink("#FF08111F")};Panel.SetZIndex(detail,9999);Grid.SetRowSpan(detail,20);Grid.SetColumnSpan(detail,20);
  var hero=Marca.Pic(Marca.Media(game,false),1920,1080);
  if(hero!=null)detail.Background=new ImageBrush(hero.Source){Stretch=Stretch.UniformToFill};
  var shade=new LinearGradientBrush(Color.FromArgb(196,6,15,30),Color.FromArgb(246,5,11,21),35);
  detail.Children.Add(new Border{Background=shade});
  var canvas=new Grid{Width=1920,Height=1080};
  var top=Line("Trofeos",54);top.Margin=new Thickness(110,54,0,0);top.VerticalAlignment=VerticalAlignment.Top;canvas.Children.Add(top);
  var now=Line(DateTime.Now.ToString("HH:mm"),32);now.Margin=new Thickness(0,70,118,0);now.HorizontalAlignment=HorizontalAlignment.Right;now.VerticalAlignment=VerticalAlignment.Top;canvas.Children.Add(now);
  var side=new StackPanel{Width=495,Margin=new Thickness(112,202,0,0),HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top};
  var logo=Marca.Pic(Marca.Media(game,true),450,194);if(logo!=null){logo.Margin=new Thickness(0,0,0,34);side.Children.Add(logo);}
  side.Children.Add(Line(game.Name,31,"#FFFFFF",true));
  int n=entries.FindAll(r=>r.done).Count;double ratio=n/(double)entries.Count;
  var percent=Line(ratio.ToString("0%"),70);percent.Margin=new Thickness(0,49,0,9);side.Children.Add(percent);
  side.Children.Add(new Border{Height=7,CornerRadius=new CornerRadius(4),Background=Ink("#44FFFFFF"),Child=new Border{Width=495*ratio,HorizontalAlignment=HorizontalAlignment.Left,CornerRadius=new CornerRadius(4),Background=Ink("#C0E7FF")}});
  var info=Line(n+" de "+entries.Count+" trofeos obtenidos",24,"#E4EEFA");info.Margin=new Thickness(0,23,0,0);side.Children.Add(info);canvas.Children.Add(side);
  var right=new StackPanel{Margin=new Thickness(710,155,110,0),VerticalAlignment=VerticalAlignment.Top};head=Line("",30,"#FFFFFF",true);head.Margin=new Thickness(0,0,0,24);right.Children.Add(head);
  items=new StackPanel{Height=620};right.Children.Add(items);
  var bar=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,27,0,0)};
  prev=Make("Anterior",165,()=>{page--;Page();});
  next=Make("Siguiente",180,()=>{page++;Page();});
  swap=Make("Pendientes",200,()=>{pending=!pending;page=0;Page();});
  close=Make("Volver",155,HideList);
  foreach(var btn in new[]{prev,next,swap,close})bar.Children.Add(btn);
  right.Children.Add(bar);canvas.Children.Add(right);
  detail.Children.Add(new Viewbox{Stretch=Stretch.Uniform,Child=canvas});
  System.Windows.Input.KeyboardNavigation.SetDirectionalNavigation(detail,System.Windows.Input.KeyboardNavigationMode.Cycle);
  System.Windows.Input.KeyboardNavigation.SetTabNavigation(detail,System.Windows.Input.KeyboardNavigationMode.Cycle);
  detail.PreviewKeyDown+=delegate(object o,System.Windows.Input.KeyEventArgs key){if(key.Key==System.Windows.Input.Key.Escape){key.Handled=true;HideList();}};
  Page();holder.Children.Add(detail);detail.UpdateLayout();
  var first=next.Visibility==Visibility.Visible?next:swap.Visibility==Visibility.Visible?swap:close;
  first.Focus();
 }

 public PanelLogros(){
  var box=new StackPanel{Width=320,Margin=new Thickness(0,18,0,0)};
  label.FontFamily=new FontFamily("Segoe UI Semibold");label.FontSize=18;label.Foreground=Brushes.White;
  label.Margin=new Thickness(0,0,0,9);
  var row=new Grid(); count.FontSize=18;count.FontFamily=label.FontFamily;count.Foreground=Brushes.White;count.HorizontalAlignment=HorizontalAlignment.Right; row.Children.Add(label);row.Children.Add(count);box.Children.Add(row);
  var rail=new Border{Height=5,CornerRadius=new CornerRadius(3),Background=new SolidColorBrush(Color.FromArgb(60,255,255,255))};
  fill.HorizontalAlignment=HorizontalAlignment.Left;fill.Background=new SolidColorBrush(Color.FromRgb(178,224,255));fill.CornerRadius=new CornerRadius(3);
  rail.Child=fill;box.Children.Add(rail);Content=box;Focusable=false;
  timer.Interval=TimeSpan.FromSeconds(8);timer.Tick+=delegate{if(IsVisible)Update(GameContext);};
  Loaded+=delegate{
   DependencyObject p=this;while(p!=null&&!(p is System.Windows.Controls.Primitives.ButtonBase))p=VisualTreeHelper.GetParent(p);
   link=p as System.Windows.Controls.Primitives.ButtonBase;if(link!=null){link.Click-=Clicked;link.Click+=Clicked;}
   for(DependencyObject a=link;a!=null;a=VisualTreeHelper.GetParent(a)){
    var grid=a as Grid;if(grid==null)continue;if(grid.Name=="SalaDetalles")break;
    if(grid.Name=="PART_MainHost"){MainPanel=this;win=Window.GetWindow(this);if(win!=null){win.PreviewKeyDown-=Shortcut;win.PreviewKeyDown+=Shortcut;}break;}
   }
   Update(GameContext);timer.Start();};Unloaded+=delegate{if(MainPanel==this)MainPanel=null;if(win!=null)win.PreviewKeyDown-=Shortcut;timer.Stop();if(link!=null)link.Click-=Clicked;};
 }
 public override void GameContextChanged(Game oldContext,Game newContext){if(detail!=null)HideList();Update(newContext);}
 void Update(Game g){
  var rows=Datos.Lista(g);if(link!=null){link.Focusable=rows.Count>0;link.IsHitTestVisible=link.Focusable;}
  if(rows.Count==0){Visibility=Visibility.Collapsed;return;}
  Visibility=Visibility.Visible;int[] result={rows.FindAll(r=>r.done).Count,rows.Count};double ratio=(double)result[0]/result[1];
  label.Text="Trofeos  ›";count.Text=String.Format("{0} / {1}    ·    {2:0}%",result[0],result[1],100*ratio);fill.Width=320*ratio;
 }
}








