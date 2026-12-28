partial class Desk {
 // The compact view is a subset. The expanded layout always has all four metrics.
 static string[] metricNames{get{return new[]{"CPU",L("内存"),"GPU",L("下载")};}}
 static TextBlock[] metricValues;
 static TextBlock gpuLabel,gpuValue,gpuDetail,downloadMini;
 static FrameworkElement gpuIcon;
 static Border gpuMeter,gpuFill;
 static bool HasMetric(int i){return (cfg.PerfMask&(1<<i))!=0;}
 static int MetricCount(){int count=0;for(int i=0;i<4;i++)if(HasMetric(i))count++;return count;}
 static double PerformanceWidth(){
  switch(MetricCount()){case 1:return 142;case 2:return 268;case 3:return 302;default:return 344;}
 }
 static double MetricX(int index){
  int count=MetricCount(),rank=0;
  if(!HasMetric(index))return Mid+((index&1)==0?-72:72);
  for(int i=0;i<index;i++)if(HasMetric(i))rank++;
  return Mid+(rank-(count-1)*.5)*(count==2?ColumnGap:count==3?94:80);
 }
 static void CreateExtraMetrics(){
  gpuIcon=Mark("M2,5 H22 V18 H2 Z M6,18 V21 H15 V18 M17,9 V14 M20,9 V14 M13,11.5 A4,4 0 1 1 5,11.5 A4,4 0 1 1 13,11.5 M9,10 V13",19);
  gpuLabel=Node(LeftText("GPU",12),46,20);
  gpuValue=Node(Digits("",14),48,21);gpuValue.TextAlignment=TextAlignment.Right;
  gpuMeter=Meter(out gpuFill,BarWidth);
  gpuDetail=Node(LeftText("",11,"#DAEAF1F7"),BarWidth,18);
  downloadMini=Node(T("",12),92,20);
 }
 static void RefreshGpu(){
  if(cfg.Mode!=1||gpuValue==null)return;
  gpuValue.Text=GpuText();
  gpuDetail.Text=double.IsNaN(gpu)?(gpuRetry>runtime.ElapsedMilliseconds?L("暂无法读取"):L("正在采样")):
   (gpuSource=="NVIDIA"?"NVIDIA":L("最忙引擎"))+"  ·  "+L("均值")+" "+(gpuSamples.Count==0?gpu:gpuSamples.Average()).ToString("0")+"%";
  Animate(gpuFill,FrameworkElement.WidthProperty,double.IsNaN(gpu)?0:BarWidth*gpu/100,570);
 }
 static void PlaceMetric(int index,FrameworkElement icon,TextBlock label,TextBlock value,Border bar,TextBlock more,double f,double fade,double tail){
  bool show=HasMetric(index),dense=MetricCount()>2;
  double start=MetricX(index),end=Mid+((index&1)==0?-72:72);
  double y=Lerp(26,index<2?40:111,f);
  double alpha=show?1:fade;
  Place(icon,Lerp(start-(dense?31:47),end-64,f),y,1+.23*f,dense?fade:alpha);
  Place(label,Lerp(start+(dense?-9:-8),end-25,f),y,Lerp(dense?.96:1,1.05,f),alpha);
  Place(value,Lerp(start+(dense?10:23),end+28,f),y,Lerp(dense?.9:1,1.09,f),alpha);
  Place(bar,end,Lerp(26,index<2?61:132,f),.03+.97*f,fade);
  Place(more,end,Lerp(26,index<2?80:151,f),.54+.46*f,tail);
 }
 static void PlacePerformance(double f,double fade,double tail){
  PlaceMetric(0,primaryIcon,label1,value1,meter1,cpuDetail,f,fade,tail);
  PlaceMetric(1,secondaryIcon,label2,value2,meter2,detail,f,fade,tail);
  PlaceMetric(2,gpuIcon,gpuLabel,gpuValue,gpuMeter,gpuDetail,f,fade,tail);
  Place(downloadMini,Lerp(MetricX(3),Mid+72,f),Lerp(26,111,f),MetricCount()==4?.91:1,HasMetric(3)?1-Ease(f/.42):0);
  Place(transfer,Mid+72,Lerp(26,111,f),.55+.45*f,fade);
  Place(plot,Mid+72,Lerp(26,143,f),.35+.53*f,tail);
 }
 static string ClockFace(DateTime now){
  string time=now.ToString((cfg.Clock24?"HH:mm":"h:mm")+(cfg.ClockSeconds?":ss":""),Locale.Culture);
  if(cfg.Clock24)return time;
  var tag=now.ToString("tt",Locale.Culture);
  if(string.IsNullOrWhiteSpace(tag))tag=now.Hour<12?"AM":"PM";
  return Locale.EastAsian?tag+" "+time:time+" "+tag;
 }
 static void UpdateModule(){
  RefreshIsland();PositionIsland();Live();
 }
 static bool FlipMetric(int index){
  int next=cfg.PerfMask^(1<<index);
  if(next==0)return false;
  cfg.PerfMask=next;UpdateModule();Save();return true;
 }
 static void ModuleOptions(){
  metricValues=null;
  var section=LeftText(new[]{L("音乐设置"),L("性能设置"),L("时钟设置")}[cfg.Mode],15,"#F7FCFF",true);
  if(cfg.Mode==1){
   var tip=T(L("折叠时至少保留一项，展开显示全部"),11.5,"#C9DEF4");
   tip.MaxWidth=238;tip.TextWrapping=TextWrapping.Wrap;tip.TextAlignment=TextAlignment.Right;
   var grid=new UniformGrid{Columns=4,Rows=1,Margin=new Thickness(-4,9,-4,5)};
   metricValues=new TextBlock[4];
   for(int i=0;i<4;i++){
    int n=i;bool active=HasMetric(i);
    var label=LeftText(metricNames[i],12.5,active?"#EDFAFF":"#C2D5E9",true);
    var check=Symbol(active?"\uE73E":"\uE710",11);
    check.Foreground=B(active?"#9FF6FF":"#98B5D3");
    var stack=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
    stack.Children.Add(Row(new Viewbox{Height=20,HorizontalAlignment=HorizontalAlignment.Left,StretchDirection=StretchDirection.DownOnly,Child=label},check,20));
    var value=metricValues[i]=LeftText("",15,active?"#9CEBFF":"#CDDFEF",true);value.Margin=new Thickness(0,3,0,0);
    var fit=new Viewbox{StretchDirection=StretchDirection.DownOnly,HorizontalAlignment=HorizontalAlignment.Left,Height=24,Child=value};
    stack.Children.Add(fit);
    var tap=Tap(stack,()=>{if(FlipMetric(n))RenderPage();},(active?L("隐藏"):L("显示"))+" "+metricNames[i]);
    tap.Padding=new Thickness(10,0,10,0);Press(tap);tap.Height=60;
    if(active&&MetricCount()==1){tap.ToolTip=L("至少保留一项");tap.Cursor=Cursors.Arrow;}
    var panel=Lens(tap,12,active);panel.Margin=new Thickness(4,0,4,0);grid.Children.Add(panel);
   }
   Block(Row(section,tip,34),grid);
  }else{
   live=LeftText("",12,"#A7E8F9");live.MaxWidth=230;
   if(cfg.Mode==0){
    var heart=Heart(true,true);PaintHearts();
    Block(Row(section,Inline(live,heart),34),
     Setting(L("折叠时显示歌曲封面"),cfg.MusicArt,v=>{cfg.MusicArt=v;UpdateModule();}),
     Setting(L("展开时滚动长歌名"),cfg.MusicScroll,v=>{cfg.MusicScroll=v;ApplyTitleStyle();UpdateCrawl();}),
     Setting(L("显示播放时间和进度条"),cfg.MusicTime,v=>{cfg.MusicTime=v;UpdateModule();}),
     Setting(L("桌面空闲时按空格播放或暂停"),cfg.SpaceMusic,v=>cfg.SpaceMusic=v));
    var lookup=Setting(L("本地无歌词时查询 LRCLIB"),cfg.OnlineLyrics,v=>{cfg.OnlineLyrics=v;UpdateLyrics();});
    ((FrameworkElement)lookup).ToolTip=L("仅发送歌名和歌手，时长在本地比对。");
    Block(Setting(L("展开时显示三行歌词"),cfg.Lyrics,v=>{cfg.Lyrics=v;ToggleLyricDisplay();}),
     Setting(L("折叠时在第二行显示歌词"),cfg.LyricRow,v=>{cfg.LyricRow=v;ToggleLyricDisplay();}),
     lookup,Row(LeftText(L("本地歌词"),14),Inline(Button(L("打开文件夹"),OpenLyrics),Button(L("重新加载"),UpdateLyrics))));
   }else{
    Block(Row(section,live,34),
     Setting(L("使用 24 小时制"),cfg.Clock24,v=>{cfg.Clock24=v;UpdateModule();}),
     Setting(L("显示秒数"),cfg.ClockSeconds,v=>{cfg.ClockSeconds=v;UpdateModule();}));
   }
  }
  Live();
 }
 static void Live(){
  if(manager==null||pageIndex!=1)return;
  if(metricValues!=null&&cfg.Mode==1){
   metricValues[0].Text=cpu.ToString("0")+"%";metricValues[1].Text=ram.ToString("0")+"%";
   metricValues[2].Text=GpuText();metricValues[2].ToolTip=double.IsNaN(gpu)?L("等待 GPU 数据"):gpuSource=="NVIDIA"?L("NVIDIA 独立显卡"):L("Windows 最忙 GPU 引擎");
   metricValues[3].Text=Speed();
  }
  if(live!=null)live.Text=cfg.Mode==2?ClockFace(DateTime.Now):activePlayer!=""?DisplayPlayer(activePlayer):L("暂无播放");
 }
 static void CheckPickerCentre(){
  var actual=players;
  for(int n=1;n<=6;n++){
   players=known.Take(n).ToArray();
   for(int page=0;page<(n+2)/3;page++){
    playerPage=page;RenderPlayers();island.UpdateLayout();
    double spacing=n>3?64:ColStep;
    Assert(Math.Abs(Centre(musicKey).X-spacing*.5+Centre(picker).X+picker.Width*.5-2*Mid)<.01,"centred picker");
    for(int i=0;i<PickerCount();i++){
     var p=Centre(picker)+new Vector(-picker.Width*.5+spacing*(i+.5),0);
     var hit=(DependencyObject)host.InputHitTest(p);
     Assert(picker.Children[i].IsAncestorOf(hit)||picker.Children[i]==hit,"player icon target");
    }
   }
  }
  playerPage=0;players=actual;RenderPlayers();
 }
 static void CheckModules(){
  var initial=cfg.PerfMask;
  gpu=74;gpuSource="NVIDIA";RefreshGpu();rate=123456;
  for(int n=1;n<=15;n++){
   cfg.PerfMask=n;phase=0;UpdateModule();
   var compact=new FrameworkElement[]{value1,value2,gpuValue,downloadMini};
   for(int i=0;i<4;i++)Assert(compact[i].Opacity==(HasMetric(i)?1:0),"metric selection "+n);
   Assert(Decode(Encode()).PerfMask==n&&miniWidth==PerformanceWidth(),"compact metric persistence");
   if(n==15||n==7||n==4)Paint(island,"metrics"+n);
   phase=1;PositionIsland();
   Assert(gpuValue.Opacity==1&&value1.Opacity==1&&value2.Opacity==1&&transfer.Opacity==1&&plot.Opacity==1,"all expanded");
  }
  RenderPage();Paint(manager,"performance");Paint(island,"all-metrics");
  double oldWidth=manager.Width;manager.Width=716;Paint(manager,"performance-narrow");manager.Width=oldWidth;
  cfg.PerfMask=4;Assert(!FlipMetric(2)&&cfg.PerfMask==4&&FlipMetric(0)&&cfg.PerfMask==5,"minimum one metric");
  cfg.PerfMask=initial;rate=0;phase=0;UpdateModule();
  cfg.MusicArt=cfg.MusicScroll=cfg.MusicTime=cfg.Clock24=cfg.ClockSeconds=false;
  var saved=Decode(Encode());
  Assert(!saved.MusicArt&&!saved.MusicScroll&&!saved.MusicTime&&!saved.Clock24&&!saved.ClockSeconds,"module preferences persist");
  var legacy=Encode();legacy.Root.Attribute("MusicTime").Remove();
  Assert(Decode(legacy).MusicTime,"existing layouts keep the timer");
  Assert(ClockFace(new DateTime(2026,12,28,13,7,48))=="下午 1:07","12h clock without seconds");
  cfg.MusicArt=cfg.MusicScroll=cfg.MusicTime=cfg.Clock24=cfg.ClockSeconds=true;
  RenderPage();
 }
}
