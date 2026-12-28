partial class Desk {
 class Player {
  public string name,id,aliases;public string[] files;
  public string exe;public ImageSource icon;
  public Player(string name,string id,string more,params string[] files){
   this.name=name;this.id=id;this.files=files;aliases=name+"|"+id+"|"+more;
  }
  public bool Matches(string s){
   return !string.IsNullOrEmpty(s)&&aliases.Split('|').Any(a=>a.Length>0&&s.IndexOf(a,StringComparison.OrdinalIgnoreCase)>=0);
  }
  public bool Accepts(string path){
   return !string.IsNullOrEmpty(path)&&files.Any(f=>string.Equals(Path.GetFileName(path),f+".exe",StringComparison.OrdinalIgnoreCase));
  }
 }
 static Player[] Catalog(){return new[]{
  new Player("网易云音乐","cloudmusic","网易云|netease.music","cloudmusic"),
  new Player("QQ音乐","qqmusic","QQ 音乐|qq music","QQMusic"),
  new Player("汽水音乐","sodamusic","soda music|soda_music|qishui","SodaMusicLauncher","SodaMusic"),
  new Player("酷狗音乐","kugou","酷狗","KuGou","KuGouMusic"),
  new Player("酷我音乐","kuwo","KwMusic|酷我","KwMusic"),
  new Player("Spotify","spotify","","Spotify"),
  new Player("Apple Music","applemusic","Apple Music","AppleMusic"),
  new Player("iTunes","itunes","","iTunes"),
  new Player("洛雪音乐","lx-music","洛雪|LX Music","lx-music-desktop"),
  new Player("YesPlayMusic","yesplaymusic","","YesPlayMusic"),
  new Player("foobar2000","foobar2000","","foobar2000"),
  new Player("MusicBee","musicbee","","MusicBee"),
  new Player("AIMP","aimp","","AIMP"),
  new Player("Listen 1","listen1","Listen 1","Listen1","Listen 1")
 };}
 static Player[] players=new Player[0];
 static Player[] known=Catalog();
 static bool scanning;
 static double scanAt=-999;
 static void ReleaseCom(object v){if(v!=null&&Marshal.IsComObject(v))try{Marshal.ReleaseComObject(v);}catch{}}
 static void Offer(Player[] defs,string raw){
  if(string.IsNullOrWhiteSpace(raw))return;
  string file=Environment.ExpandEnvironmentVariables(Regex.Replace(raw.Trim(),@",\s*-?\d+$","").Trim('"'));
  var target=defs.FirstOrDefault(x=>x.exe==null&&x.Accepts(file));
  if(target==null||!Regex.IsMatch(file,@"^[A-Za-z]:\\")||!File.Exists(file))return;
  target.exe=Path.GetFullPath(file);
 }
 static IEnumerable<string> Shortcuts(string dir,int depth){
  string[] links,subdirs;
  try{links=Directory.GetFiles(dir,"*.lnk");subdirs=depth>0?Directory.GetDirectories(dir):new string[0];}catch{yield break;}
  foreach(var l in links)yield return l;
  foreach(var s in subdirs){
   bool skip=true;try{skip=(File.GetAttributes(s)&FileAttributes.ReparsePoint)!=0;}catch{}
   if(!skip)foreach(var l in Shortcuts(s,depth-1))yield return l;
  }
 }
 static Player[] Discover(){
  var defs=Catalog();
  foreach(var hive in new[]{Registry.CurrentUser,Registry.LocalMachine})foreach(var branch in new[]{@"SOFTWARE\",@"SOFTWARE\WOW6432Node\"}){
   string root=branch+@"Microsoft\Windows\CurrentVersion\";
   try{
    using(var key=hive.OpenSubKey(root+"Uninstall"))if(key!=null)foreach(string k in key.GetSubKeyNames()){
     try{using(var subkey=key.OpenSubKey(k)){
      var name=subkey.GetValue("DisplayName") as string;
      if(!defs.Any(m=>m.Matches(name)))continue;
      Offer(defs,subkey.GetValue("DisplayIcon") as string);
      string dir=subkey.GetValue("InstallLocation") as string;
      if(!string.IsNullOrEmpty(dir))foreach(var p in defs.Where(d=>d.Matches(name)))foreach(string f in p.files)Offer(defs,Path.Combine(dir,f+".exe"));
     }}catch{}
    }
    foreach(var p in defs.Where(m=>m.exe==null))foreach(string f in p.files)
     using(var key=hive.OpenSubKey(root+@"App Paths\"+f+".exe"))if(key!=null)Offer(defs,key.GetValue(null) as string);
   }catch{}
  }
  object shell=null;
  try{
   shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
   foreach(var dir in new[]{Environment.GetFolderPath(Environment.SpecialFolder.Programs),Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),DeskPath,Common}){
    foreach(var path in Shortcuts(dir,dir==DeskPath||dir==Common?0:5)){
     if(!defs.Any(m=>m.exe==null&&m.Matches(Path.GetFileNameWithoutExtension(path))))continue;
     object shortcut=null;
     try{shortcut=((dynamic)shell).CreateShortcut(path);Offer(defs,(string)((dynamic)shortcut).TargetPath);}catch{}finally{ReleaseCom(shortcut);}
    }
   }
  }catch{}finally{ReleaseCom(shell);}
  foreach(var p in defs.Where(m=>m.exe!=null))LoadBadge(p,p.exe);
  return defs.Where(m=>m.exe!=null).ToArray();
 }
 static void LoadBadge(Player p,string path){
  try{using(var ico=System.Drawing.Icon.ExtractAssociatedIcon(path)){
   var img=Imaging.CreateBitmapSourceFromHIcon(ico.Handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
   img.Freeze();p.icon=img;
  }}catch{}
 }
 static void ScanPlayers(bool force=false){
  if(test||done||scanning||(!force&&runtime.Elapsed.TotalSeconds-scanAt<45))return;
  var dispatch=Application.Current.Dispatcher;scanning=true;scanAt=runtime.Elapsed.TotalSeconds;
  var worker=new Thread(()=>{
   Player[] found=null;
   try{found=Discover();}catch{}
   if(done||dispatch.HasShutdownStarted)return;
   dispatch.BeginInvoke(new Action(()=>{
    scanning=false;if(done||found==null)return;
    players=found;RenderPlayers();MediaUpdate();Status();
   }));
  });worker.IsBackground=true;worker.SetApartmentState(ApartmentState.STA);worker.Start();
 }
 [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,uint msg,IntPtr a,IntPtr b);
 class Running{
  public Player app;public string title="";public IntPtr handle;public int owner;
  public bool? barPlaying;public bool barConnected;public bool audible,hasAudio;public readonly List<int> ids=new List<int>();
  public bool Valid(){
   int pid;return handle!=IntPtr.Zero&&GetWindowThreadProcessId(handle,out pid)!=0&&pid==owner;
  }
 }
 static List<Running> opened=new List<Running>();
 static string activePlayer="",playerHint="";
 static int mediaRevision;
 static void LaunchPlayer(Player p){
  if(test)return;
  var app=opened.FirstOrDefault(r=>r.app.id==p.id&&r.Valid());
  try{
   if(app!=null&&Native.IsWindowVisible(app.handle)){
    if(IsIconic(app.handle))ShowWindow(app.handle,9);
    if(!SetForegroundWindow(app.handle))Native.ShowWindowAsync(app.handle,5);
   }else{
    if(!p.Accepts(p.exe)||!File.Exists(p.exe))throw new FileNotFoundException();
    Process.Start(new ProcessStartInfo(p.exe){UseShellExecute=true,WorkingDirectory=Path.GetDirectoryName(p.exe)});
   }
   mediaRevision++;SetPicker(false);MediaUpdate();
  }catch{Notice(LF("无法打开{0}，正在重新检测音乐软件。",p.name));ScanPlayers(true);}
 }
 static Border musicKey;
 static TextBlock closeNote;
 static TranslateTransform noteShift;
 static Canvas picker;
 static RectangleGeometry reveal;
 static int playerPage;
 static bool pickerOpen;
 static double drawer,drawerAt,drawerStart;
 static bool inlinePicker;
 static int PickerCount(){return players.Length==0?3:Math.Min(3,players.Length-playerPage*3);}
 static double DrawerWidth(){
  return miniWidth+(inlinePicker&&picker!=null?picker.Width:0);
 }
 static bool PickerMenuOpen(){return musicKey!=null&&musicKey.ContextMenu.IsOpen;}
 static bool NoteInUse(){return musicKey!=null&&(musicKey.IsMouseOver||musicKey.IsMouseCaptured||PickerMenuOpen());}
 static void NoteClick(){
  openDelay.Stop();shutDelay.Stop();
  SetPicker(!pickerOpen);
 }
 static void InstallPicker(){
  var holder=new Grid();defaultNote=Symbol("\uE8D6",18);
  appBadge=new Image{Width=23,Height=23,Stretch=Stretch.Uniform,Visibility=Visibility.Hidden};
  defaultNote.RenderTransform=noteShift=new TranslateTransform();
  closeNote=T(L("收起"),Locale.EastAsian?10.5:9);closeNote.RenderTransform=new TranslateTransform(0,12);closeNote.IsHitTestVisible=false;
  holder.Children.Add(defaultNote);holder.Children.Add(appBadge);holder.Children.Add(closeNote);
  musicKey=Node(Tap(holder,NoteClick,L("选择音乐软件")),36,36);
  musicKey.MouseEnter+=(s,e)=>openDelay.Stop();
  musicKey.MouseLeave+=(s,e)=>{if(!musicKey.IsMouseCaptured&&UnderPointer(0))ArmOpen();};
  musicKey.CornerRadius=new CornerRadius(12);
  var menu=new ContextMenu();StyleIslandMenu(menu);
  IslandCommand(menu,"\uE72C",L("刷新播放状态"),()=>{mediaRevision++;MediaUpdate();SetPicker(false);});
  IslandCommand(menu,"\uE721",L("重新检测音乐软件"),()=>ScanPlayers(true));musicKey.ContextMenu=menu;
  picker=Node(new Canvas(),216,46);reveal=new RectangleGeometry(new Rect(0,0,0,46),10,10);
  picker.Clip=reveal;pickerOpen=false;inlinePicker=false;playerPage=0;
  RenderPlayers();SetPicker(false,true);
 }
 static void RenderPlayers(){
  if(cfg.Mode!=0||picker==null)return;
  picker.Children.Clear();playerPage=players.Length==0?0:playerPage%((players.Length+2)/3);
  picker.Height=inlinePicker?32:46;
  picker.Width=inlinePicker?PickerCount()*42+(players.Length>3?26:0):
   PickerCount()*(players.Length>3?64:ColStep)+(players.Length>3?24:0);
  if(players.Length==0){
   var retry=Tap(T(scanning?L("检测中…"):L("重新检测"),12),()=>ScanPlayers(true),L("重新检测"));
   Mount(picker,retry,0,0,picker.Width,picker.Height);if(pickerOpen)PositionIsland();return;
  }
  double step=inlinePicker?42:players.Length>3?64:ColStep;
  for(int i=0;i<PickerCount();i++){
   var p=players[playerPage*3+i];var content=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
   if(p.icon!=null)content.Children.Add(new Image{Source=p.icon,Width=21,Height=21,Stretch=Stretch.Uniform});
   else content.Children.Add(Symbol("\uE8D6",17));
   if(!inlinePicker){var name=T(p.name,10.5);name.Margin=new Thickness(0,3,0,0);content.Children.Add(name);}
   var key=Tap(content,()=>LaunchPlayer(p),L("打开")+" "+p.name);
   var shell=Pane(p.id==activePlayer?B("#25DCF4FF"):Brushes.Transparent,11);shell.Child=key;
   Mount(picker,shell,step*i+(inlinePicker?5:2),0,step-(inlinePicker?10:4),picker.Height);
  }
  if(players.Length>3)Mount(picker,Glyph("\uE76C",()=>{playerPage++;RenderPlayers();},L("下一页"),24),picker.Width-24,(picker.Height-32)/2,24,32);
  if(pickerOpen)PositionIsland();
 }
 static void SetPicker(bool open,bool instant=false){
  if(picker==null||cfg.Mode!=0)return;
  pickerOpen=open;WatchOutside();
  if(open){
   inlinePicker=!expanded&&phase<.5;
   if(!expanded&&!inlinePicker)Expand(true);
   ScanPlayers();RenderPlayers();
  }
  defaultNote.Foreground=B(open?"#FFAAEDFF":"#FFF0F6FC");
  drawerAt=runtime.Elapsed.TotalSeconds;drawerStart=drawer;
  if(instant){drawer=drawerStart=open?1:0;}
  else StartMotion();
 }
 static void PositionPicker(double t,double opacity){
  double keyX=Lerp(Mid-miniWidth*.5+24,Mid-2*TransportStep,t);
  double y=Lerp(26,ButtonY,t);
  // Keep the note and the actual number of app buttons centred as a single group.
  double spacing=players.Length>3?64:ColStep;
  double dest=inlinePicker?Mid-DrawerWidth()*.5+24:Mid-picker.Width*.5;
  double x=Lerp(keyX,dest,drawer);
  double labeled=inlinePicker?0:Ease(drawer);
  noteShift.Y=-9*labeled;closeNote.Opacity=labeled;
  musicKey.Height=36+10*labeled;musicKey.Width=36+16*labeled;
  Place(musicKey,x,y,.89+.11*t,1);
  if(appBadge.Source!=null){
   double mix=Ease(drawer/.48);
   appBadge.Opacity=1-mix;defaultNote.Opacity=mix;
   defaultNote.Visibility=mix>0?Visibility.Visible:Visibility.Hidden;
  }else defaultNote.Opacity=1;
  double start=inlinePicker?x+21:dest+spacing*.5;
  double revealWidth=picker.Width*drawer;
  reveal.Rect=new Rect(0,0,revealWidth,picker.Height);
  Place(picker,start+picker.Width*.5,y,1,Ease((drawer-.15)/.65)*(inlinePicker?1:opacity));
  picker.IsHitTestVisible=pickerOpen&&drawer>.92&&(inlinePicker||opacity>.75);
  controlRow.IsHitTestVisible=!pickerOpen&&drawer<.1&&opacity>.75;
 }
}
