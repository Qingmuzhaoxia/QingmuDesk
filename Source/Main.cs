partial class Desk{
 static void Status(){
  Log("v5.4.3 language="+Locale.Codes[Locale.Index]+" active="+active+" native="+Native.IsWindowVisible(IconList())+" cards="+frames.Count+" membership="+string.Join(",",frames.Select(f=>Members(f.model).Count))+" total="+items.Count+" loose="+items.Count(Loose)+" rendered="+scene.Children.Count+" attached="+Attached()+" host="+Class(Parent())+" shown="+Native.IsWindowVisible(Handle())+" cloaked="+Cloaked(Handle())+" hit="+AtSurface()+" returns="+returns+" verified="+verified+" error="+issue+" repairs="+repairs+" previews="+Pictures.Count+" desktopMenu="+DesktopMenu.state+" guard="+(guard!=null&&!guard.HasExited)+" island="+cfg.Mode+" safe="+!items.Any(v=>Loose(v)&&!Clear(Foot(v.position)))+" glass="+(backdrop!=null)+" peekRequest="+peekProtected+" peekResult="+peekResult+" islandShown="+(island!=null&&island.IsVisible)+" gpu="+GpuText()+" meter="+meterState+" control="+transportPath+" actions="+barActions+" lastCommand="+lastCommand+" media="+Mode+" players="+string.Join(",",players.Select(p=>p.id))+" selected="+activePlayer+" playing="+playing+" artwork="+(cover!=null?"album":current.Length>0?"disc":"none")+" seek="+SeekBar.reason+" clock="+clockKind+" lyrics="+lyricSource+" heart="+(favorite.HasValue?"known":"unknown")+" heartControl="+favoriteAvailable+" heartProbe="+heartProbe+" heartResult="+heartResult+" musicTime="+cfg.MusicTime+" durationKnown="+(until>0)+" timed="+ShowPlayhead+" "+Report());
 }
 static void TrayClick(Forms.MouseButtons button){
  if(button==Forms.MouseButtons.Left)ShowSettings(pageIndex);
  else if(button==Forms.MouseButtons.Right)OpenTray();
 }
 static void Tray(){
  tray=new Forms.NotifyIcon{Text=TrayHint,Icon=System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location)};
  tray.MouseClick+=(s,e)=>TrayClick(e.Button);tray.Visible=true;
 }
 static void ToggleDesktop(){
  cfg.Enabled=!cfg.Enabled;Reload(false);Save();if(manager!=null&&manager.IsVisible)RenderPage();
 }
 static bool reading,retryGrid;
 static long retryAt,firstMiss,confirmAfter;
 static HashSet<string> pendingKeys;
 static void ResetRetry(){
  retryAt=firstMiss=confirmAfter=0;retryGrid=false;pendingKeys=null;
 }
 static void RetryRead(bool grid){
  long now=runtime.ElapsedMilliseconds;
  if(firstMiss==0)firstMiss=Math.Max(1,now);
  retryGrid|=grid;
  if(retryAt==0)retryAt=now+(now-firstMiss<2000?240:1200);
  // Never leave native icons hidden without a working replacement.
  if(active&&now-firstMiss>3000&&(!Attached()||!Native.IsWindowVisible(Handle())))Pause();
 }
 static bool ReadyForUpdate(bool grid,long now){
  if(!readOK){
   pendingKeys=null;RetryRead(grid);return false;
  }
  var keys=new HashSet<string>(inventory.Select(t=>t.key));
  if(active&&items.Any(t=>!keys.Contains(t.key))){
   // Explorer can return a shorter but internally consistent list mid-refresh.
   if(pendingKeys==null||!pendingKeys.SetEquals(keys)){
    pendingKeys=keys;confirmAfter=now+420;
   }
   if(now<confirmAfter){RetryRead(grid);return false;}
  }
  ResetRetry();return true;
 }
 static void Reload(bool grid){
  if(test||done)return;
  if(!cfg.Enabled){ResetRetry();Pause();Status();return;}
  if(capture!=null||reading){RetryRead(grid);return;}
  reading=true;
  try{
   grid|=retryGrid;retryAt=0;
   if(grid||view==null)ReadGrid();else Positions();
   if(!ReadyForUpdate(grid,runtime.ElapsedMilliseconds))return;
   bool changed=items.Count!=inventory.Count||!new HashSet<string>(items.Select(x=>x.key)).SetEquals(inventory.Select(x=>x.key));
   if(changed||grid||!active){
    Adopt();SyncAll();if(active)Save();Status();
   }else Pictures.Update(false);
  }finally{reading=false;}
 }
 static void Exit(){
  if(done)return;if(pendingHeartWindow!=null)pendingHeartWindow.Dispose();Release(true);done=true;CancelLyrics();UpdateGpu();WatchOutside();SyncMeter();meterWake.Set();Restore();Unmount();Save();if(tray!=null){tray.Visible=false;tray.Dispose();}
  Log("stopped native="+Native.IsWindowVisible(IconList()));Application.Current.Shutdown();
 }
 static void Assert(bool ok,string tag){if(!ok)throw new Exception(tag);}
 static Point Centre(FrameworkElement el){
  return el.RenderTransform.Transform(new Point(el.Width*.5,el.Height*.5));
 }
 static void CheckFlight(params FrameworkElement[] nodes){
  phase=0;PositionIsland();var start=nodes.Select(Centre).ToArray();
  phase=1;PositionIsland();var end=nodes.Select(Centre).ToArray();
  for(int n=0;n<=120;n++){
   phase=Ease(1-Math.Abs(60-n)/60.0);PositionIsland();
   for(int j=0;j<nodes.Length;j++){
    var expected=start[j]+(end[j]-start[j])*phase;
    Assert((Centre(nodes[j])-expected).Length<.001,"nonlinear path "+cfg.Mode+" at "+n+" node "+j);
   }
   if(cfg.Mode==1){
    var p=Centre(primaryIcon);var q=Centre(secondaryIcon);
    Assert(((p-start[0])-(q-start[1])).Length<.001,"unequal icon motion");
    Assert(Math.Abs(q.Y-p.Y)<.001&&Math.Abs(q.X-p.X-ColumnGap)<.001,"row alignment");
   }
  }
 }
 static void Check(){
  try{
   var r=Cells(0,0,3,3);
   var box=BoxGrid(new Rect(area.Left+pitchX*.91+4,area.Top+1.03*pitchY+4,r.Width,r.Height));
   Assert(box==Cells(1,1,3,3),"whole cell");
   var res=ResizeGrid(frames[0].model.Bounds,2,new Vector(.72*pitchX,0),frames[0].model);
   Assert(Math.Abs(res.Width-frames[0].model.Bounds.Width-pitchX)<.03,"one column resize");
   Assert(items.Where(Loose).All(t=>Clear(Foot(t.position)))&&Active().All(c=>Clear(c.Bounds)),"island exclusion");
   var drop=Landing(items.First(Loose),new Point(area.Left+area.Width*.5,area.Top+18));
   Assert(Clear(Foot(drop)),"nearest drop");
   Assert(active&&frames.Count==2&&items.Count==85,"initial inventory");
   var f=frames[0];Assert(f.members.Count==12,"group migration");
   Assert(f.Hit(new Point(10,10))==5&&f.Hit(new Point(22,22))==0&&f.Hit(new Point(1,44))==1&&f.Hit(new Point(-3,44))==1,"edge hit");
   Assert(f.inner.Height+FrameBox.top+8<=f.root.Height&&f.ch>=cfg.Size+21,"padding");
   Assert(items.Where(Loose).Select(t=>t.position).Distinct().Count()==items.Count(Loose),"loose positions");
   Assert(items.Where(Loose).All(t=>!Active().Any(c=>Foot(t.position).IntersectsWith(c.Bounds))),"overlap");
   Assert(Decode(Encode()).Cards[0].Id==f.model.Id&&Encode().Root.Elements("Item").Count()==85,"persistence");
   board.UpdateLayout();Assert(((DockPanel)f.title.Child).Children.Count==2,"clean header");Snapshot(f.root,"card");
   f.near=true;f.Look();board.UpdateLayout();Snapshot(f.root,"edges");
   Pictures.Check();CheckArrange();
   var moved=items.First(Loose);Assign(moved,f.model,new Point(),0);SyncAll();
   Assert(f.members.Count==13&&f.members[0]==moved,"insert");
   Assign(moved,null,moved.home,0);SyncAll();Assert(f.members.Count==12,"remove");
   var g=new Gesture{entry=moved,start=new Point(100,100),ready=true};capture=g;
   Drag(g,new Point(area.Width/2,22));Assert(g.ghost!=null&&g.preview!=null&&moved.tile.Opacity==0&&Clear(Foot(g.drop)),"bare drag and grid preview");
   Drag(g,new Point(area.Width/2,4*pitchY));
   Drag(g,new Point(area.Width/2+pitchX,5*pitchY));
   var projected=g.drop;
   Release(false,new Point(area.Width/2+pitchX,5*pitchY));
   Assert(projected==moved.position,"projected icon landing");
   var original=f.model.Bounds;
   var move=new Gesture{frame=f,before=original,start=new Point(),ready=true};capture=move;
   Drag(move,new Point(.78*pitchX,0));
   Assert(move.target==Cells(1,0,3,4)&&move.preview!=null&&f.model.Bounds==original&&move.boxes[f]==move.target,"card follows pointer");
   Release(true);Assert(f.model.Bounds==original,"cancel card");
   move=new Gesture{frame=f,before=original,start=new Point(),ready=true};capture=move;
   Drag(move,new Point(.78*pitchX,0));Drag(move,new Point(1.8*pitchX,0));
   var goal=move.target;Release(false,new Point(1.8*pitchX,0));
   Assert(goal==f.model.Bounds&&goal==Cells(2,0,3,4),"projected card landing");
   f.model.Bounds=original;SyncAll();
   move=new Gesture{frame=f,before=original,start=new Point(),ready=true,resize=true,side=2};capture=move;
   Drag(move,new Point(.65*pitchX,0));ResizeStep(null,EventArgs.Empty);
   Assert(f.root.Width>original.Width&&f.root.Width<move.target.Width&&f.model.Bounds==original,"in between resize frames");
   Release(false,new Point(.65*pitchX,0));Assert(f.model.Bounds==Cells(0,0,4,4),"resize landing");
   f.model.Bounds=original;SyncAll();
   var old=f.model.Bounds;f.model.Bounds=new Rect(10,10,155,171);f.Layout(true);
   Assert(f.rows>0&&f.cols>=1&&f.scrollMark.Visibility==Visibility.Visible,"scroll");
   f.model.Bounds=old;SyncAll();
   for(int n=68;n<=86;n++){cfg.Pitch=n;cfg.Size=22+(n%15);SyncAll();Assert(active&&f.ch>=cfg.Size+22,"grid scale");
    CheckIconSize(VisibleGroup(f).First().tile,"card footprint");CheckIconSize(items.First(Loose).tile,"desktop footprint");
    Assert(f.cw>=IconWidth&&f.ch>=IconHeight,"tile fits card");
   }
   cfg.Pitch=73;cfg.Size=28;SyncAll();
   LaunchPanel(true);Assert(manager==null&&launched,"login does not open panel");launched=false;
   LaunchPanel(false);CheckLogin();CheckCardOrder();Paint(manager,"studio");CheckLight();
   PlayOpening();
   if(HasBranding){
    IntroFrame(.77);Paint(manager,"ink");IntroFrame(1.31);Paint(manager,"signature");
    IntroFrame(1.64);Paint(manager,"dock");IntroFrame(2.01);manager.UpdateLayout();Paint(manager,"signature-finish");
    Assert(splashArt.Children.Count==1&&brandBadge.Child is Signature&&signature.Opacity==1&&
     (signature.TranslatePoint(new Point(104,104),shell)-brandBadge.TranslatePoint(new Point(21,21),shell)).Length<1.5,"continuous blue logo "+signature.TranslatePoint(new Point(104,104),shell)+" expected "+brandBadge.TranslatePoint(new Point(21,21),shell));
    EndOpening();Assert(opening==null&&brandBadge.Opacity==1,"skip intro");
   }else{
    Assert(opening==null&&brandBadge.Child is Image&&typeof(Desk).Assembly.GetManifestResourceInfo("QingmuDesk.ico")==null,"unbranded build");
   }
   Assert(Decode(Encode()).Intro&&MarkImage().PixelWidth>=128,"intro and icon");
   NewFrame();Assert(frames.Count==3,"add");DeleteFrame(frames[2].model);
   ShowSettings(2);Paint(manager,"layout");ShowSettings(1);Paint(manager,"controls");Switch(0);Switch(2);Switch(1);
   cfg.Smooth=false;
   CheckFlight(primaryIcon,secondaryIcon,label1,label2,value1,value2,meter1,meter2,detail,cpuDetail,transfer,plot,dock);
   for(int n=0;n<40;n++)cpuSamples.Enqueue(37);
   for(int n=0;n<40;n++)samples.Enqueue(15+10*Math.Cos(n*.7)+4*Math.Sin(n*3));
   cpu=100;ram=100;RefreshIsland();CheckModules();
   phase=0;PositionIsland();Paint(island,"mini");
   phase=.35;PositionIsland();Paint(island,"early");
   phase=.55;PositionIsland();Paint(island,"tween");
   phase=.82;PositionIsland();Paint(island,"late");
   phase=1;PositionIsland();Paint(island,"expanded");
   Switch(2);CheckFlight(primaryIcon,timeRead,detail,calendar,dock);
   cfg.Clock24=false;cfg.ClockSeconds=true;UpdateModule();Paint(island,"twelve");
   cfg.Clock24=true;cfg.ClockSeconds=false;UpdateModule();Assert(timeRead.Text.Length==5,"seconds hidden");
   cfg.ClockSeconds=true;UpdateModule();
   Paint(island,"smallclock");phase=.52;PositionIsland();Paint(island,"halfclock");phase=1;PositionIsland();Paint(island,"clock");
   Switch(0);phase=0;playing=false;RefreshIsland();PositionIsland();Paint(island,"idle");
   CheckFlight(primaryIcon,controlRow,titleViewport,sub,dock,musicKey,picker);
   players=Discover();RenderPlayers();phase=0;PositionIsland();island.UpdateLayout();
   var hit=(DependencyObject)host.InputHitTest(Centre(musicKey));
   Assert(hit==musicKey||musicKey.IsAncestorOf(hit),"compact note hit");
   CheckWave();Paint(island,"levels");
   double keyOrigin=Centre(musicKey).X;
   NoteClick();island.UpdateLayout();Paint(island,"inline");
   Assert(!expanded&&pickerOpen&&picker.IsHitTestVisible&&Centre(musicKey).X<keyOrigin&&glass.outline.Rect.Height==40,"compact selector");
   for(int j=0;j<Math.Min(players.Length,3);j++){
    var target=(DependencyObject)host.InputHitTest(new Point(Centre(picker).X-picker.Width/2+42*(j+.5),26));
    Assert(target!=null&&picker.Children[j].IsAncestorOf(target),"app target");
   }
   NoteClick();Assert(!pickerOpen&&!expanded&&Centre(musicKey).X==keyOrigin,"return to compact");
   Expand(true);
   Assert(players.Select(p=>p.id).Distinct().Count()==players.Length&&players.All(p=>p.Accepts(p.exe)&&File.Exists(p.exe)),"catalog");
   SetPicker(true);Paint(island,"players");
   Assert(picker.IsHitTestVisible&&!controlRow.IsHitTestVisible&&reveal.Rect.Width==picker.Width,"picker opens");
   CheckPickerCentre();
   SetPicker(false);Assert(controlRow.IsHitTestVisible&&!picker.IsHitTestVisible,"picker closes");
   Expand(false);
   string sampleName,sampleArtist;
   Assert(ParseTitle(known[0],"测试曲目 - 测试歌手 - 网易云音乐",out sampleName,out sampleArtist)&&sampleName=="测试曲目"&&sampleArtist=="测试歌手","title fallback");
   Assert(!ParseTitle(known[0],"网易云音乐",out sampleName,out sampleArtist),"app without media");
   Candidate other=new Candidate{id="",system=true},unusedPlayer=new Candidate{id="qqmusic"};
   var mainPlayer=new Candidate{id="cloudmusic",live=true};
   var all=new List<Candidate>{other,unusedPlayer,mainPlayer};
   var policy=new PlayerFollow();
   mainPlayer.live=false;unusedPlayer.system=true;
   Assert(policy.Choose(all)==mainPlayer,"catalog order");
   unusedPlayer.live=true;Assert(policy.Choose(all)==unusedPlayer,"new playback");
   unusedPlayer.live=false;Assert(policy.Choose(all)==unusedPlayer,"pause keeps badge");
   mainPlayer.live=true;Assert(policy.Choose(all)==mainPlayer,"switch when playing");
   unusedPlayer.live=true;Assert(policy.Choose(all)==unusedPlayer&&policy.Choose(all)==unusedPlayer,"most recent playback wins");
   mainPlayer.live=unusedPlayer.live=false;
   Assert(policy.Choose(all)==unusedPlayer,"both paused");
   all.Remove(unusedPlayer);Assert(policy.Choose(all)==mainPlayer,"closed app");
   all.Add(unusedPlayer);Assert(policy.Choose(all)==mainPlayer,"restart without playback");
   unusedPlayer.run=new Running();unusedPlayer.run.ids.Add(77);unusedPlayer.live=true;
   Assert(policy.Choose(all)==unusedPlayer,"process route");
   unusedPlayer.run=null;
   Assert(policy.Choose(all)==mainPlayer&&policy.Choose(all)==mainPlayer,"stale session after exit");
   activePlayer="cloudmusic";current="测试曲目";artist="测试歌手";playerHint="未检测到播放";RefreshIsland();Expand(true);Paint(island,"fallback");Expand(false);
   Assert(policy.Choose(new List<Candidate>{new Candidate{id="",system=true,live=true}})==null,"browser excluded");
   var isolated=new Route("cloudmusic",new[]{44,45},false);
   Assert(isolated.Accept(44)&&isolated.Accept(45)&&!isolated.Accept(99)&&!isolated.Accept(0)&&!new Route("cloudmusic",new[]{44},true).Accept(44),"pid isolation");
   Assert(PreviewWindow("TaskListThumbnailWnd")&&PreviewWindow("Shell_TrayWnd"),"peek exemption");
   phase=0;PositionIsland();Paint(island,"paused");
   Assert(smallControls.IsHitTestVisible&&(appBadge.Visibility==Visibility.Visible||!players.Any(p=>p.id==activePlayer&&p.icon!=null)),"paused transport");
   CheckInteraction();double wx=Centre(primaryIcon).X;
   Assert(Math.Abs(wx-WaveHalf-Centre(musicKey).X-10-MusicGap)<.01&&Math.Abs(Centre(truncated).X-truncated.Width/2-wx-WaveHalf-MusicGap-ArtSpan)<.01,"balanced waveform");
   Assert(Math.Abs(Centre(smallControls).X-ControlsHalf-Centre(truncated).X-truncated.Width/2-MusicGap)<.01,"balanced title");
   current="";RefreshIsland();Paint(island,"opened");
   current="测试曲目";RefreshIsland();
   double textWidth=truncated.Width,initialTitleX=Centre(truncated).X;
   NoteClick();Paint(island,"inlineRich");
   double prevX=double.PositiveInfinity;
   for(int i=0;i<=60;i++){
    drawer=Ease(i/60.0);PositionIsland();
    Assert(Centre(musicKey).X<=prevX&&Centre(musicKey).Y==26,"leftward note");
    prevX=Centre(musicKey).X;
    Assert(truncated.Opacity==1&&truncated.Width==textWidth&&truncated.Text==current,"title stays visible");
    Assert(Math.Abs(Centre(truncated).X-initialTitleX-drawer*picker.Width*.5)<.001,"title translates with row");
    Assert(Math.Abs(glass.outline.Rect.Width-miniWidth-drawer*picker.Width)<.001&&glass.outline.Rect.Height==40,"width only");
    Assert(Math.Abs(Centre(truncated).X-textWidth*.5-Centre(primaryIcon).X-WaveHalf-MusicGap-ArtSpan)<.001,"waveform gap stable");
    Assert(reveal.Rect.Width==0||Centre(picker).X-picker.Width*.5+reveal.Rect.Width<=Centre(primaryIcon).X-25+.001,"drawer clear of waveform");
   }
   Assert(reveal.Rect.Width==picker.Width,"fully exposed apps");
   NoteClick();
   playing=true;current="海风掠过清晨的甲板 · 第一乐章（长标题滚动测试）";RefreshIsland();PositionIsland();Paint(island,"compact");
   Assert(appBadge.Visibility==Visibility.Visible||!players.Any(p=>p.id==activePlayer&&p.icon!=null),"player badge");
   for(int j=0;j<4;j++){
    var x=Centre(smallControls).X+(j-1.5)*28;var pressed=(DependencyObject)host.InputHitTest(new Point(x,26));
    var key=((UniformGrid)smallControls).Children[j];
    Assert(pressed==key||key.IsAncestorOf(pressed),"transport hit");
   }
   Expand(true);Paint(island,"wide");
   for(int j=0;j<4;j++){
    var key=((UniformGrid)controlRow).Children[j];
    var pt=Centre(controlRow)+new Vector((j-1.5)*TransportStep,0);
    var pressed=(DependencyObject)host.InputHitTest(pt);
    Assert(pressed==key||key.IsAncestorOf(pressed),"expanded transport hit");
   }
   Assert(overflowTitle>0&&crawling&&Centre(primaryIcon).X==Mid&&Centre(titleViewport).X==Mid+26&&Centre(sub).X==Mid+26,"marquee and centering");
   cfg.MusicScroll=false;ApplyTitleStyle();UpdateCrawl();Assert(!crawling&&track.MaxWidth==titleViewport.Width,"marquee disabled");
   cfg.MusicScroll=true;ApplyTitleStyle();UpdateCrawl();Assert(crawling,"marquee resumes");
   Expand(false);Assert(!crawling,"scroll stops");
   cfg.MusicArt=false;UpdateModule();Assert(sleeve.Opacity==0&&smallControls.IsHitTestVisible,"compact art hidden");
   Expand(true);Assert(sleeve.Opacity==1,"expanded art available");
   Expand(false);cfg.MusicArt=true;UpdateModule();
   activePlayer=current=artist=playerHint="";phase=0;
   playing=timelineValid=true;until=210;baseSeconds=87;anchorTime=runtime.Elapsed.TotalSeconds;RefreshIsland();PositionIsland();Paint(island,"elapsed");
   CheckFlight(primaryIcon,controlRow,titleViewport,sub,timeRead,meter1,dock,musicKey);
   NoteClick();Paint(island,"inlineTimed");
   Assert(smallTimer.Opacity==1&&truncated.Opacity==1&&glass.outline.Rect.Width<=2*Mid-16,"timer and title stay visible");NoteClick();
   Assert(timeRead.Text=="1:27"&&miniWidth<=360&&miniWidth>RowBase,"music position");
   phase=.66;PositionIsland();Paint(island,"musictween");
   phase=1;PositionIsland();Paint(island,"music");
   playing=false;RefreshIsland();Assert(miniWidth==134&&playingPhase==0,"music pause");
   ShowWindow(Handle(),0);FocusShell();Assert(Attached()&&Native.IsWindowVisible(Handle()),"show desktop");
   Unmount();FocusShell();Assert(Attached()&&Native.IsWindowVisible(Handle()),"recreate child");
   TrayFace.Check();CheckTray();
   Log("PASS isolated startup enable/disable, ownership and login launch, module settings, GPU, 15 compact layouts, centred picker, studio signature, card order, stable drag and boundary hysteresis, fixed icon size and preview, tray menu layout, image thumbnail and hover preview, stable refresh snapshots, compact hit zone, picker collapse, hover suppression, tray restore, marquee selection, group drag, cancel, locked and sliding cards, preview=release, gaps after reload, legacy migration, collapsed exclusion, outside click, artwork, clean header, compact and expanded buttons, global light, gap, sidebar, leave, re-entry, hit testing, opening, icon, settings, title visible through all 61 frames, width only, inline drawer, equal music gaps, order, play, pause, switch, close, restart, peekSet="+peekResult+" session isolation, browser excluded, compact title, badge, transport hit, marquee, preview filter, note hit, direct picker, target hit, peak tracking, device reset, silence, mute, catalog="+string.Join(",",players.Select(p=>p.id))+"; selector, focus, title fallback, 4 x 121 motion samples, equal CPU and RAM displacement, straight paths, 85 items, integer grid, resize, edge hit, island reserve, redirect, bare drag and projection, 12 icons, drag in/out, scroll, save, 3 modes, music timing, hide/reattach");
  }catch(Exception e){Log("TEST ERROR "+e+" "+issue);Environment.ExitCode=1;}
  done=true;Application.Current.Shutdown();
 }
 static void Snapshot(FrameworkElement el,string name){
  var v=new DrawingVisual();using(var dc=v.RenderOpen()){dc.DrawRectangle(B("#F6BBCA"),null,new Rect(0,0,el.ActualWidth+30,el.ActualHeight+30));dc.DrawRectangle(new VisualBrush(el){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(-10,-10,el.ActualWidth+20,el.ActualHeight+20)},null,new Rect(5,5,el.ActualWidth+20,el.ActualHeight+20));}
  var b=new RenderTargetBitmap((int)((el.ActualWidth+30)*1.5),(int)((el.ActualHeight+30)*1.5),144,144,PixelFormats.Pbgra32);b.Render(v);
  var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(b));using(var fs=File.Create(Path.Combine(Root,name+".png")))enc.Save(fs);
 }
 static void TestItems(){
  inventory.Clear();gx=76.6667;gy=82;ax=ay=0;readOK=true;
  var data=new[]{"工作","音乐","浏览器","画图","文件","学习资料","游戏","日历","设计","文档","笔记","快捷方式名称示例"};
  var pics=new[]{System.Drawing.SystemIcons.Information,System.Drawing.SystemIcons.Shield,System.Drawing.SystemIcons.Application,System.Drawing.SystemIcons.Question};
  for(int n=0;n<85;n++){
   var im=Imaging.CreateBitmapSourceFromHIcon(pics[n%4].Handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
   inventory.Add(new Entry{path="C:\\Example",native=new Point((n%9+.5)*gx,(n/9+.5)*gy),icon=im,key="sample"+n,label=data[n%data.Length]});
  }
 }
 static bool itemsPending,dataPending;
 static void Tick(int t){
  if(done)return;
  if(leave.WaitOne(0)){Exit();return;}
  if(wake.WaitOne(0))ShowSettings(0);
  if(DesktopMenu.showing||reading)return;
  if(cfg.Mode==0&&island.IsVisible&&ShowPlayhead&&!runningMotion){
   double seconds=MediaSeconds();
   timeRead.Text=smallTimer.Text=MediaClock(seconds);
   fill1.Width=until>0?214*Clamp(seconds/until,0,1):0;
  }
  SyncExclusion();FocusShell();
  if(t%2==0)EnsureIsland();
  if(t%4==0)dataPending=true;
  if(t%20==0||(retryAt!=0&&runtime.ElapsedMilliseconds>=retryAt))itemsPending=true;
  // Avoid a synchronous Explorer inventory or network query in the middle
  // of a short transition. Keep the pending work for the next idle tick.
  if(dataPending&&!runningMotion){
   dataPending=false;
   if(cfg.Mode==1)Sample();UpdateGpu();
   RefreshIsland();Live();MediaUpdate();
  }
  if(itemsPending&&!runningMotion&&cfg.Enabled&&capture==null){
   itemsPending=false;
   if(active&&!Protected()){Pause();RetryRead(true);return;}
   Reload(false);
  }
  if(t==8||t==40||t==120||t%240==0)Status();
 }
 [STAThread]static void Main(string[] args){
  if(args.Length==2&&args[0]=="--protect"){
   try{var p=Process.GetProcessById(int.Parse(args[1]));p.WaitForExit();}catch{}
   Restore();return;
  }
  bool atLogin=args.Contains(LoginArg);
  test=args.Contains("--test");motionTest=test&&args.Contains("--motion");
  try{
   if(!test){
    bool first;mutex=new Mutex(true,@"Local\QingmuDesk2.Instance",out first);
    wake=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\QingmuDesk2.Wake");
    if(!first){if(!atLogin)wake.Set();return;}
    leave=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\QingmuDesk2.Exit");
    Restore();
   }
   var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
   app.DispatcherUnhandledException+=(s,e)=>{Restore();Log("ERROR "+e.Exception);};
   app.SessionEnding+=(s,e)=>Exit();app.Exit+=(s,e)=>Restore();
   if(test&&args.Contains("--gpu")){CheckGpu();app.Shutdown();return;}
   if(test&&args.Contains("--transport")){
    app.Dispatcher.BeginInvoke(new Action(CheckTransport));app.Run();return;
   }
   ReadGrid();deskRoot=GetAncestor(IconList(),2);if(test)TestItems();if(test)Locale.Use("zh-CN");ReadSettings();Sample();
   foreach(var c in cfg.Cards)frames.Add(new FrameBox(c));
   if(test)cfg.Mode=0;
   LoadGlass();CreateBoard();BuildIsland();EnsureIsland();
   if(!test)Tray();
   SyncExclusion();Adopt();SyncAll();
   if(test&&args.Contains("--lyrics")){CheckMusicFeatures();done=true;app.Shutdown();return;}
   if(test&&args.Contains("--language")){CheckLanguages();done=true;app.Shutdown();return;}
   if(test&&args.Contains("--menu")){DesktopMenu.Check();done=true;app.Shutdown();return;}
   if(motionTest){
    ShowSettings(0);
    var testWatch=Stopwatch.StartNew();int samples=0;
    var watch=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(32)};
    watch.Tick+=(s,e)=>{
     if(opening!=null&&signature.progress>0&&signature.progress<1)samples++;
     if(opening==null||testWatch.ElapsedMilliseconds>5200){
      watch.Stop();
      bool ok=opening==null&&(HasBranding?samples>3:samples==0)&&brandBadge.Opacity==1;
      ShowSettings(1);ShowSettings(2);manager.Width=716;manager.Height=476;
      manager.UpdateLayout();Paint(manager,"narrow");
      Log((ok?"PASS":"FAIL")+" timed opening, samples="+samples+" duration="+testWatch.ElapsedMilliseconds+" ms; small screen, scrollable="+(managerScroll.ScrollableHeight>0));
      done=true;Environment.ExitCode=ok?0:1;app.Shutdown(Environment.ExitCode);
     }
    };
    watch.Start();app.Run();return;
   }
   if(test){app.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(Check));app.Run();return;}
   if(active)Save();
   LaunchPanel(atLogin);Status();app.Dispatcher.BeginInvoke(new Action(()=>{ScanPlayers();MediaUpdate();}));
   SystemEvents.DisplaySettingsChanged+=(s,e)=>app.Dispatcher.BeginInvoke(new Action(()=>{
    if(done)return;
    Release(true);ReadGrid();
    foreach(var f in frames)f.model.Bounds=Fit(f.model.Bounds);
    Reload(true);island.Left=area.Left+(area.Width-island.Width)/2;island.Top=area.Top+cfg.Top;
   }));
   int n=0;var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(250)};
   timer.Tick+=(s,e)=>Tick(++n);timer.Start();app.Run();
  }catch(Exception ex){Restore();Log("ERROR "+ex);Environment.ExitCode=1;}finally{GC.KeepAlive(mutex);}
 }
}







