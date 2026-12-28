partial class Desk{
 [DllImport("kernel32.dll")]static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
 [StructLayout(LayoutKind.Sequential)]class Mem {public uint length=64,load;public ulong total,avail,page,free,virt,fvirt,ext;}
 [DllImport("kernel32.dll")]static extern bool GlobalMemoryStatusEx([In,Out]Mem s);
 static long lastIdle,lastBusy,lastBytes;
 static double lastAt,cpu,ram,rate;static string memLabel="";
 static Stopwatch runtime=Stopwatch.StartNew();
 static Queue<double> samples=new Queue<double>(),cpuSamples=new Queue<double>();
 static string[] modes{get{return new[]{L("音乐"),L("性能"),L("时钟")};}}
 static void Sample(){
  long a,b,c;
  if(GetSystemTimes(out a,out b,out c)){
   long total=b+c,dt=total-lastBusy;
   if(lastBusy>0&&dt>0){
    cpu=Clamp(100*(1-(a-lastIdle)/(double)dt),0,100);
    cpuSamples.Enqueue(cpu);if(cpuSamples.Count>40)cpuSamples.Dequeue();
   }
   lastBusy=total;lastIdle=a;
  }
  var m=new Mem();
  if(GlobalMemoryStatusEx(m)){ram=m.load;memLabel=string.Format("{0:0.0} / {1:0.0} GB",(m.total-m.avail)/1073741824.0,m.total/1073741824.0);}
  try{
   long bytes=0;
   foreach(var ni in NetworkInterface.GetAllNetworkInterfaces()){
    if(ni.OperationalStatus!=OperationalStatus.Up||ni.NetworkInterfaceType==NetworkInterfaceType.Loopback||ni.NetworkInterfaceType==NetworkInterfaceType.Tunnel)continue;
    var st=ni.GetIPStatistics();bytes+=st.BytesReceived;
   }
   double now=runtime.Elapsed.TotalSeconds;
   if(lastAt>0&&now-lastAt>.15)rate=Math.Max(0,bytes-lastBytes)/(now-lastAt)/1024;
   lastAt=now;lastBytes=bytes;
  }catch{rate=0;}
  samples.Enqueue(rate);if(samples.Count>40)samples.Dequeue();
 }
 static string Speed(){return rate>1024?(rate/1024).ToString("0.0")+" MB/s":rate.ToString("0")+" KB/s";}

 const double Wide=344, Tall=208, Mid=278;
 static Canvas host,liquid,stage;
 static IslandGlass glass;
 static TimeSpan frameStamp;
 static double frameOrigin;
 const double MotionSeconds=.31;
 static ContextMenu islandMenu;
 static FrameworkElement primaryIcon,secondaryIcon,dock;
 static TextBlock value1,value2,label1,label2,detail,transfer,timeRead,cpuDetail;
 const double ColumnGap=144,BarWidth=128;

 static Border meter1,meter2,fill1,fill2;
 static FrameworkElement plot,calendar,controlRow;
 static WaveStrip pulse;
 static System.Windows.Shapes.Polyline graph;
 static System.Windows.Shapes.Polygon under;
 static double phase,playingPhase,miniWidth,goalWidth,phaseStart,phaseAt,motionClock;
 static bool runningMotion;
 static DispatcherTimer openDelay,shutDelay;
 static double Ease(double f){f=Clamp(f,0,1);return f*f*(3-2*f);}
 static double Lerp(double a,double b,double f){return a+(b-a)*f;}
 static void Place(FrameworkElement el,double x,double y,double scale,double alpha){
  if(el==null)return;
  el.Opacity=Clamp(alpha,0,1);el.IsHitTestVisible=alpha>.75;
  var m=el.RenderTransform as MatrixTransform;
  if(m==null||m.IsFrozen)el.RenderTransform=m=new MatrixTransform();
  m.Matrix=new Matrix(scale,0,0,scale,x-el.Width*.5*scale,y-el.Height*.5*scale);
 }
 static TEl Node<TEl>(TEl v,double w,double h) where TEl:FrameworkElement{
  Mount(stage,v,0,0,w,h);return v;
 }
 static FrameworkElement Mark(string d,int size){return Node(LineArt(d,size),size,size);}
 static FrameworkElement LineArt(string d,int size){
  var view=new Viewbox{Child=new Canvas{Width=24,Height=24}};
  var canvas=(Canvas)view.Child;
  canvas.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(d),Stroke=B("#FFE2F4FA"),StrokeThickness=1.65,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round});
  view.Width=view.Height=size;return view;
 }
 static void AddMenu(ContextMenu m,string text,Action action){
  var item=new MenuItem{Header=text};item.Click+=(s,e)=>action();m.Items.Add(item);
 }
 static bool UnderPointer(double pad){
  if(test||!island.IsVisible)return false;
  Pt pt;if(!GetCursorPos(out pt))return false;
  double x=pt.X/dpi-island.Left-Mid,y=pt.Y/dpi-island.Top-6;
  var bounds=glass.outline.Rect;
  return Math.Abs(x)<bounds.Width*.5+pad&&y>=-pad&&y<=bounds.Height+pad;
 }
 // Listen only while a click-open panel is visible. Raw input leaves the
 // original click with its target, including a window in another process.
 [StructLayout(LayoutKind.Sequential)] struct MouseDevice{
  public ushort page,usage;public uint flags;public IntPtr target;
 }
 [StructLayout(LayoutKind.Sequential)] struct RawMouseEvent{
  public uint type,size;public IntPtr device,param;
  public uint flags;public ushort buttons,data;public uint raw;public int x,y;public uint extra;
 }
 [DllImport("user32.dll")]static extern bool RegisterRawInputDevices(ref MouseDevice dev,uint count,uint bytes);
 [DllImport("user32.dll")]static extern uint GetRawInputData(IntPtr handle,uint command,out RawMouseEvent input,ref uint bytes,uint header);
 static bool watching;
 static void WatchOutside(){
  if(test||island==null)return;
  bool want=!done&&!cfg.Hover&&island.IsVisible&&(expanded||pickerOpen);
  if(want==watching)return;
  var device=new MouseDevice{page=1,usage=2,flags=want?0x100u:1u,target=want?new WindowInteropHelper(island).Handle:IntPtr.Zero};
  if(RegisterRawInputDevices(ref device,1,(uint)Marshal.SizeOf(typeof(MouseDevice))))watching=want;
 }
 static void OutsideClick(bool inside){
  if(!cfg.Hover&&!inside&&(expanded||pickerOpen)&&!islandMenu.IsOpen&&!PickerMenuOpen())Expand(false);
 }
 static IntPtr IslandInput(IntPtr h,int msg,IntPtr wp,IntPtr lp,ref bool handled){
  if(msg==0xff&&watching){
   RawMouseEvent e;uint size=(uint)Marshal.SizeOf(typeof(RawMouseEvent));
   if(GetRawInputData(lp,0x10000003,out e,ref size,(uint)(8+2*IntPtr.Size))==size&&e.type==0&&(e.buttons&0x15)!=0){
    Pt p;if(GetCursorPos(out p))OutsideClick(glass.outline.FillContains(island.PointFromScreen(new Point(p.X,p.Y))));
   }
  }
  return IntPtr.Zero;
 }
 static void LeaveIsland(){
  openDelay.Stop();if(cfg.Hover&&(expanded||pickerOpen))shutDelay.Start();
 }
 static bool foldedByClick;
 static void ClickIsland(Point local){
  openDelay.Stop();
  // Match the compact footprint, even while the expanded glass is animating.
  if(expanded&&local.Y>=6&&local.Y<=6+CompactHeight&&Math.Abs(local.X-Mid)<=goalWidth*.5){
   foldedByClick=cfg.Hover;
   shutDelay.Stop();
   Expand(false);
   return;
  }
  if(pickerOpen){SetPicker(false);return;}
  if(!expanded){foldedByClick=false;Expand(true);}
 }
 static void BuildIsland(){
  island=WindowFor(Title+" · "+L("灵动岛"),Mid*2,306);island.KeyDown+=MusicKeyDown;island.Topmost=!test;
  island.SourceInitialized+=(s,e)=>{
   ProtectIsland();
   if(!test)HwndSource.FromHwnd(new WindowInteropHelper(island).Handle).AddHook(IslandInput);
  };
  island.Deactivated+=(s,e)=>{if(!watching)OutsideClick(UnderPointer(0));};
  island.Background=null;island.UseLayoutRounding=false;island.SnapsToDevicePixels=false;
  island.Left=test?-5000:area.Left+(area.Width-island.Width)/2;island.Top=test?-4500:area.Top+cfg.Top;
  host=new Canvas();island.Content=host;
  glass=new IslandGlass();host.Children.Add(glass);
  liquid=new Canvas{Background=Brushes.Transparent,Width=Mid*2,Height=302,Clip=glass.outline};host.Children.Add(liquid);
  islandLight=new PointerLight(liquid,168,"#3085E3FF"){Width=Mid*2,Height=302};liquid.Children.Add(islandLight);
  stage=new Canvas{Width=Mid*2,Height=300};liquid.Children.Add(stage);
  var menu=islandMenu=new ContextMenu();FillIslandMenu(menu);island.ContextMenu=menu;
  openDelay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(65)};
  shutDelay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(215)};
  openDelay.Tick+=(s,e)=>{openDelay.Stop();if(cfg.Hover&&!foldedByClick&&!pickerOpen&&capture==null&&UnderPointer(1)&&!menu.IsOpen&&!NoteInUse()&&!OverTransport())Expand(true);};
  shutDelay.Tick+=(s,e)=>{
   if(!cfg.Hover){shutDelay.Stop();return;}
   if(menu.IsOpen||PickerMenuOpen()||UnderPointer(5))return;
   shutDelay.Stop();Expand(false);
  };
  menu.Closed+=(s,e)=>LeaveIsland();
  host.MouseEnter+=(s,e)=>{shutDelay.Stop();ArmOpen();};
  host.MouseMove+=(s,e)=>ArmOpen();
  host.MouseLeave+=(s,e)=>{foldedByClick=false;LeaveIsland();};
  host.PreviewMouseLeftButtonDown+=(s,e)=>openDelay.Stop();
  host.MouseLeftButtonUp+=(s,e)=>{if(e.Handled||capture!=null)return;ClickIsland(e.GetPosition(host));};
  host.MouseWheel+=(s,e)=>{if(capture==null)Switch((cfg.Mode+(e.Delta>0?2:1))%3);};
  island.IsVisibleChanged+=(s,e)=>{foldedByClick=false;WatchOutside();SyncMeter();UpdateCrawl();};
  BuildContent();
  var beatTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(105)};
  beatTimer.Tick+=(s,e)=>{
   if(done||!island.IsVisible)return;
   if(cfg.Hover&&(expanded||pickerOpen)&&!menu.IsOpen&&!PickerMenuOpen()&&!UnderPointer(6)&&!shutDelay.IsEnabled)shutDelay.Start();
  };if(!test)beatTimer.Start();
 }
 static void Expand(bool show){
  if(done)return;
  if(!show&&pickerOpen)SetPicker(false);
  if(expanded==show)return;
  expanded=show;WatchOutside();phaseAt=runtime.Elapsed.TotalSeconds;phaseStart=phase;StartMotion();
 }
 static void StartMotion(){
  if(!Fluid||test){
   drawer=pickerOpen?1:0;phase=expanded?1:0;miniWidth=goalWidth;playingPhase=ShowPlayhead?1:0;PositionIsland();return;
  }
  if(runningMotion)return;
  frameStamp=TimeSpan.MinValue;motionClock=runtime.Elapsed.TotalSeconds;runningMotion=true;CompositionTarget.Rendering+=OnMorph;
 }
 static void OnMorph(object sender,EventArgs args){
  var stamp=((RenderingEventArgs)args).RenderingTime;
  if(stamp==frameStamp)return;
  if(frameStamp==TimeSpan.MinValue)frameOrigin=runtime.Elapsed.TotalSeconds-stamp.TotalSeconds;
  frameStamp=stamp;
  double now=frameOrigin+stamp.TotalSeconds;
  // Do not turn a delayed first paint or an isolated long frame into a
  // large leap. Never compensate for time before the last direction change.
  double step=now-Math.Max(motionClock,phaseAt);
  if(step>.030&&phase!=(expanded?1:0))phaseAt+=step-.030;
  double dt=Clamp(now-motionClock,.001,.030);motionClock=now;
  double k=Clamp((now-phaseAt)/(MotionSeconds*Math.Max(.25,Math.Abs((expanded?1:0)-phaseStart))),0,1);
  double f=Ease(k);
  phase=Lerp(phaseStart,expanded?1:0,f);
  double timed=ShowPlayhead?1:0;
  miniWidth=Lerp(miniWidth,goalWidth,1-Math.Exp(-dt*17));playingPhase=Lerp(playingPhase,timed,1-Math.Exp(-dt*16));
  double dk=Clamp((now-drawerAt)/((pickerOpen?.23:.18)*Math.Max(.25,Math.Abs((pickerOpen?1:0)-drawerStart))),0,1);
  drawer=Lerp(drawerStart,pickerOpen?1:0,Ease(dk));
  if(done||!Fluid||(k>=1&&dk>=1&&Math.Abs(goalWidth-miniWidth)<.14&&Math.Abs(playingPhase-timed)<.006)){
   CompositionTarget.Rendering-=OnMorph;runningMotion=false;
   drawer=pickerOpen?1:0;phase=expanded?1:0;miniWidth=goalWidth;playingPhase=timed;
  }
  if(!done)PositionIsland();
 }
 static void Switch(int n){
  if(n!=cfg.Mode){
   cfg.Mode=n;if(n!=0)CancelLyrics();UpdateIslandSelection();BuildContent();UpdateGpu();Save();
   if(n==0)MediaUpdate();
   if(Fluid&&!test)stage.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.15,1,TimeSpan.FromMilliseconds(210)));
  }
  if(manager!=null&&manager.IsVisible&&pageIndex==1)RenderPage();
 }
 static Border Meter(out Border b,double width=268){
  b=Pane(B("#FFCEEBF5"),2);b.HorizontalAlignment=HorizontalAlignment.Left;b.Width=1;
  var bg=Pane(B("#25FFFFFF"),2);bg.Child=b;return Node(bg,width,3);
 }
 static void BuildContent(){
  if(crawl!=null)crawl.BeginAnimation(TranslateTransform.XProperty,null);crawl=null;crawling=false;smallControls=null;
  stage.Children.Clear();pulse=null;picker=null;musicKey=null;pickerOpen=false;drawer=drawerStart=drawerAt=0;WatchOutside();
  if(cfg.Mode==1){
   primaryIcon=Mark("M5,5 H19 V19 H5 Z M9,9 H15 V15 H9 Z M9,2 V5 M15,2 V5 M9,19 V22 M15,19 V22 M2,9 H5 M2,15 H5 M19,9 H22 M19,15 H22",17);
   secondaryIcon=Mark("M2,6 H22 V17 H14 L12,15 L10,17 H2 Z M6,10 V13 M10,10 V13 M14,10 V13 M18,10 V13 M5,17 V19 M9,17 V19 M15,17 V19 M19,17 V19",18);
   label1=Node(LeftText("CPU",12),46,20);label2=Node(LeftText(L("内存"),12),46,20);
   value1=Node(Digits("",14),48,21);value2=Node(Digits("",14),48,21);
   value1.TextAlignment=value2.TextAlignment=TextAlignment.Right;
   meter1=Meter(out fill1,BarWidth);meter2=Meter(out fill2,BarWidth);
   cpuDetail=Node(LeftText("",11,"#DAEAF1F7"),BarWidth,18);
   detail=Node(LeftText("",11,"#DAEAF1F7"),BarWidth,18);
   CreateExtraMetrics();RefreshGpu();
   transfer=Node(LeftText("",12,"#F0EDF4FA"),BarWidth,22);
   var a=new Canvas();plot=Node(a,144,32);
   under=new System.Windows.Shapes.Polygon{Fill=new LinearGradientBrush(Color.FromArgb(86,186,224,236),Colors.Transparent,90)};
   graph=new System.Windows.Shapes.Polyline{Stroke=B("#FFAEDDEA"),StrokeThickness=1.45,StrokeLineJoin=PenLineJoin.Round,StrokeEndLineCap=PenLineCap.Round};
   a.Children.Add(under);a.Children.Add(graph);
  }else if(cfg.Mode==0){
   CreateMusicFace();
  }else{
   primaryIcon=Mark("M21,12 A9,9 0 1 1 3,12 A9,9 0 1 1 21,12 M12,6 V12 L16,14",18);
   timeRead=Node(Digits("",30),228,42);
   TextOptions.SetTextFormattingMode(timeRead,TextFormattingMode.Ideal);
   TextOptions.SetTextRenderingMode(timeRead,TextRenderingMode.Grayscale);
   detail=Node(T("",13,"#FFF2F3F6"),304,22);
   calendar=Node(new UniformGrid{Rows=1,Columns=7},304,53);
  }
  var nav=new StackPanel{Orientation=Orientation.Horizontal};
  for(int i=0;i<3;i++){
   int n=i;var item=Tap(new Viewbox{StretchDirection=StretchDirection.DownOnly,Child=T(modes[i],12,n==cfg.Mode?"#FFFFFFFF":"#CCE7EAF1")},()=>Switch(n),modes[i]);
   item.Width=n==1?92:66;item.Height=30;
   var wrap=Pane(n==cfg.Mode?(Brush)Blend("#466AAEFF","#42ABF6FF",45):Brushes.Transparent,10);if(n==cfg.Mode){wrap.BorderThickness=new Thickness(1);wrap.BorderBrush=Rim(.54);}wrap.Child=item;wrap.Margin=new Thickness(4,0,4,0);nav.Children.Add(wrap);
  }
  nav.Children.Add(Glyph("\uE713",()=>ShowSettings(1),L("设置"),40));dock=Node(nav,288,30);
  if(cfg.Mode==0)InstallPicker();
  RefreshIsland();PositionIsland();SyncMeter();
  // Lay out incoming glyphs once when switching modes, before hover input.
  if(island.IsVisible)island.UpdateLayout();
 }

 static void PositionIsland(){
  if(glass==null)return;
  double t=phase;
  double stretch=t*(1-t);
  double across=t+.66*stretch,down=t-.32*stretch;
  double release=Ease((t-.60)/.4);
  double baseWidth=cfg.Mode==0?Lerp(miniWidth,DrawerWidth(),drawer):miniWidth;
  double w=Lerp(baseWidth,Wide,across)+Math.Sin(release*Math.PI)*7;
  double h=Lerp(CompactHeight,Tall+VerseOffset,down)+Math.Sin(release*Math.PI)*2;
  double radius=20+7*t+32*stretch;
  double x=Mid-w*.5;
  glass.Update(new Rect(x,6,w,h),radius,t);
  // All foreground movement uses the same eased phase on both axes.
  // Only the glass silhouette and opacity are allowed their own curves.
  double f=t,a=Ease((t-.22)/.78),b=Ease((t-.39)/.61);
  double tail=Ease((t-.59)/.41);
  if(cfg.Mode==1){
   PlacePerformance(f,b,tail);
  }else if(cfg.Mode==0){
   PlaceMusic(f,tail);
  }else{
   Place(primaryIcon,Mid-Lerp(miniWidth*.5-29,cfg.Clock24?99:116,f),Lerp(26,49,f),1+.8*f,1);
   Place(timeRead,Mid+Lerp(13,19,f),Lerp(26,49,f),.5+.5*f,1);
   Place(detail,Mid-Lerp(43,0,f),Lerp(26,85,f),.38+.62*f,b);
   Place(calendar,Mid-Lerp(43,0,f),Lerp(26,131,f),.24+.76*f,tail);
  }
  Place(dock,Mid,Lerp(26,184+VerseOffset,f),1,Ease((t-.75)/.25));
 }
 static DateTime dateOnStrip;
 static void RefreshIsland(){
  double next;
  if(cfg.Mode==1){
   value1.Text=cpu.ToString("0")+"%";value2.Text=ram.ToString("0")+"%";
   detail.Text=memLabel;transfer.Text=L("下载")+"  "+Speed();downloadMini.Text="↓ "+Speed();
   cpuDetail.Text=cpuSamples.Count>0?LF("近 {0} 次均值    {1:0}%",cpuSamples.Count,cpuSamples.Average()):L("正在采样");
   Animate(fill1,FrameworkElement.WidthProperty,BarWidth*cpu/100,570);
   Animate(fill2,FrameworkElement.WidthProperty,BarWidth*ram/100,570);
   int i=40-samples.Count;var list=new PointCollection();
   double peak=samples.Count==0?1:Math.Max(1,samples.Max());
   foreach(double n in samples)list.Add(new Point(3.67*i++,30-28*n/peak));
   graph.Points=list;
   if(list.Count>1){var fill=list.Clone();fill.Add(new Point(fill.Last().X,32));fill.Add(new Point(fill.First().X,32));under.Points=fill;}
   next=PerformanceWidth();
  }else if(cfg.Mode==0){
   bool clock=ShowPlayhead;
   double s=MediaSeconds();
   if(clock)timeRead.Text=MediaClock(s);
   else if(playingPhase<.01)timeRead.Text="";
   smallTimer.Text=timeRead.Text;
   string app=DisplayPlayer(activePlayer);
   SetMusicTitle(!string.IsNullOrWhiteSpace(current)?current:activePlayer!=""?app:playing?L("正在播放"):L("暂无播放"));
   truncated.Text=track.Text;Badge();next=MusicWidth(clock);if(HasLyrics&&cfg.LyricRow)next=Math.Max(next,288);
   sub.Text=string.IsNullOrWhiteSpace(artist)?L(playerHint):artist+"  ·  "+app;
   if(activePlayer!=""&&current!=""&&artist=="")sub.Text=app+"  ·  "+L(playerHint);
   track.ToolTip=track.Text;sub.ToolTip=sub.Text;
   musicKey.ToolTip=activePlayer!=""?app+" · "+L(playerHint)+" · "+L("切换软件"):L("选择音乐软件");
   smallPlay.Text=play.Text=playing?"\uE769":"\uE768";
   fill1.Width=until>0?214*Clamp(s/until,0,1):0;
  }else{
   var now=DateTime.Now;
   timeRead.Text=ClockFace(now);next=(cfg.ClockSeconds?144:118)+(cfg.Clock24?0:32);
   detail.Text=now.ToString(Locale.EastAsian?"yyyy年M月d日    dddd":"D",Locale.Culture);
   var grid=(UniformGrid)calendar;
   if(grid.Children.Count==0||dateOnStrip!=now.Date){
    dateOnStrip=now.Date;grid.Children.Clear();
    int pos=((int)now.DayOfWeek+6)%7;
    for(int i=0;i<7;i++){
     var col=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
     var day=T(Locale.Culture.DateTimeFormat.GetShortestDayName((DayOfWeek)((i+1)%7)),10,"#CFE8F1F5");day.Margin=new Thickness(0,0,0,5);col.Children.Add(day);
     col.Children.Add(Digits(now.AddDays(i-pos).Day.ToString("00"),13));
     var mark=Pane(i==pos?B("#32D4EDFB"):Brushes.Transparent,10);mark.Child=col;mark.Margin=new Thickness(3,2,3,2);grid.Children.Add(mark);
    }
   }
  }
  if(miniWidth==0){miniWidth=goalWidth=next;playingPhase=ShowPlayhead?1:0;}
  else if(next!=goalWidth||(cfg.Mode==0&&!runningMotion&&playingPhase!=(ShowPlayhead?1:0))){goalWidth=next;StartMotion();}
  else if(cfg.Mode==0&&!runningMotion)PositionIsland();
 }
 static void EnsureIsland(){
  if(!cfg.Island||(!test&&cfg.Full&&VerifiedFullscreen())){if(island.IsVisible){Expand(false);island.Hide();}return;}
  if(!island.IsVisible)island.Show();
  if(island.WindowState==WindowState.Minimized)island.WindowState=WindowState.Normal;
  if(test)return;
  var hwnd=new WindowInteropHelper(island).Handle;
  if(hwnd!=IntPtr.Zero&&(!Native.IsWindowVisible(hwnd)||(Style(hwnd,-20)&8)==0)){
   ProtectIsland();
   Native.SetWindowPos(hwnd,new IntPtr(-1),0,0,0,0,0x53);
  }
 }
}
