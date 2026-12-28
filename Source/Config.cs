partial class Desk {
 class Card{ public string Id=Guid.NewGuid().ToString("N"); public string Name;public int Color;public Rect Bounds;public bool Enabled=true,Locked; }
 class Settings{
  public string Language="auto";
  public bool Lyrics=true,LyricRow=true,OnlineLyrics=false,SpaceMusic=true;
  public int PerfMask=3;
  public bool MusicArt=true,MusicScroll=true,MusicTime=true,Clock24=true,ClockSeconds=true;
  public List<Card> Cards=new List<Card>();public bool Maximized=false,Intro=true,Enabled=true,Island=true,Snap=true,Hover=false,Full=true,Smooth=true,Count=true,Label=true;
  public int Mode=1,Top=6,Radius=12,Round=18,Shade=66,Size=28,Pitch=73;public double Stroke=1.2;
 }
 static Settings cfg=new Settings();
 static string SettingsFile=Path.Combine(Root,"layout.xml");
 static bool saveError,firstLayout=true;
 static XDocument Encode(){
  XElement root=new XElement("Qingmu",new XAttribute("version",3));
  foreach(var f in typeof(Settings).GetFields())if(f.Name!="Cards")root.SetAttributeValue(f.Name,f.GetValue(cfg));
  foreach(var c in cfg.Cards)root.Add(new XElement("Frame",new XAttribute("id",c.Id),new XAttribute("name",c.Name),new XAttribute("color",c.Color),new XAttribute("visible",c.Enabled),new XAttribute("locked",c.Locked),new XAttribute("bounds",c.Bounds.ToString(CultureInfo.InvariantCulture))));
  if(items.Count>0){
   foreach(var t in items)root.Add(new XElement("Item",new XAttribute("key",t.key),new XAttribute("card",t.group),new XAttribute("n",t.rank),new XAttribute("cols",t.lane),new XAttribute("x",t.home.X),new XAttribute("y",t.home.Y)));
  }else foreach(var node in positions.Values)root.Add(new XElement(node));
  return new XDocument(root);
 }
 static Settings Decode(XDocument file){
  var s=new Settings();var root=file.Root;if(root.Name!="Qingmu")throw new InvalidDataException();
  foreach(var f in typeof(Settings).GetFields())if(f.Name!="Cards"&&root.Attribute(f.Name)!=null)f.SetValue(s,Convert.ChangeType((string)root.Attribute(f.Name),f.FieldType,CultureInfo.InvariantCulture));
  foreach(var e in root.Elements("Frame")){
   var box=Rect.Parse((string)e.Attribute("bounds"));
   if(box.IsEmpty||double.IsNaN(box.X+box.Y+box.Width+box.Height)||double.IsInfinity(box.X+box.Y+box.Width+box.Height))throw new InvalidDataException();
   s.Cards.Add(new Card{Id=(string)e.Attribute("id")??Guid.NewGuid().ToString("N"),Name=(string)e.Attribute("name")??L("收纳框"),Color=(int)Clamp((int)e.Attribute("color"),0,5),Enabled=(bool)e.Attribute("visible"),Locked=(bool)e.Attribute("locked"),Bounds=Fit(box)});
  }
  if((int?)root.Attribute("version")!=3){s.Shade=66;s.Stroke=1.2;s.Round=18;s.Label=true;}
  if(s.Language!="auto")s.Language=Locale.Codes[Locale.Resolve(s.Language)];
  if(s.PerfMask<1||s.PerfMask>15)s.PerfMask=3;
  s.Size=(int)Clamp(s.Size,22,36);s.Pitch=(int)Clamp(s.Pitch,68,86);s.Shade=(int)Clamp(s.Shade,35,92);
  s.Mode=(int)Clamp(s.Mode,0,2);s.Top=(int)Clamp(s.Top,0,60);s.Round=(int)Clamp(s.Round,0,36);s.Stroke=Clamp(s.Stroke,1,5);return s;
 }
 static void Save(){
  if(test)return;
  try{
   var temp=SettingsFile+".new";Encode().Save(temp);
   if(File.Exists(SettingsFile))File.Replace(temp,SettingsFile,SettingsFile+".bak");else File.Move(temp,SettingsFile);
   saveError=false;SaveState();
  }catch{saveError=true;SaveState();if(tray!=null)tray.ShowBalloonTip(2500,Title,L("布局尚未保存，请检查程序文件夹是否可写。"),Forms.ToolTipIcon.Warning);}
 }
 static void ReadSettings(){
  foreach(var file in new[]{SettingsFile,SettingsFile+".bak"})try{if(!test&&File.Exists(file)){var doc=XDocument.Load(file);var decoded=Decode(doc);positions=doc.Root.Elements("Item").ToDictionary(x=>(string)x.Attribute("key"));cfg=decoded;Locale.Use(cfg.Language);firstLayout=positions.Count==0;return;}}catch{}
  cfg.Cards.Add(new Card{Name=L("常用"),Bounds=Cells(0,0,3,4),Color=0});
  cfg.Cards.Add(new Card{Name=L("工具"),Bounds=Cells(0,4,3,4),Color=1});
  Save();
 }
 static Window manager;static StackPanel nav,content;static int pageIndex,selected;
 static TextBlock dimension,live,saved;static Action selectTitle;
 static TextBlock LeftText(string a,double n,string color="#FFF3F1FA",bool bold=false){
  var l=T(a,n,color);l.HorizontalAlignment=HorizontalAlignment.Left;l.TextAlignment=TextAlignment.Left;if(bold)l.FontWeight=FontWeights.SemiBold;return l;
 }
 static DockPanel Row(UIElement left,UIElement right=null,double h=48){
  var label=left as TextBlock;if(label!=null){label.TextWrapping=TextWrapping.Wrap;label.Margin=new Thickness(0,2,6,2);}
  var r=new DockPanel{MinHeight=h};if(right!=null){DockPanel.SetDock(right,Dock.Right);r.Children.Add(right);}r.Children.Add(left);return r;
 }
 static StackPanel Inline(params FrameworkElement[] children){var s=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};foreach(var v in children){v.Margin=new Thickness(4,0,4,0);s.Children.Add(v);}return s;}
 static void Note(string s){
  var x=LeftText(s,13,"#FFD2E6FF");x.TextWrapping=TextWrapping.Wrap;x.Margin=new Thickness(1,3,0,13);x.LineHeight=20;content.Children.Add(x);
 }
 static UIElement Setting(string label,bool value,Action<bool> change){return Row(LeftText(label,14),Toggle(value,change),44);}
 static UIElement Range(string label,double val,double low,double high,Action<double> change,double step=1){
  var t=Digits(val.ToString("0.#"),13);t.Width=41;
  var slider=new Slider{Minimum=low,Maximum=high,Value=val,TickFrequency=step,IsSnapToTickEnabled=true,Width=190,Template=RangeSkin(),VerticalAlignment=VerticalAlignment.Center,IsMoveToPointEnabled=true};
  slider.ValueChanged+=(s,e)=>{change(slider.Value);t.Text=slider.Value.ToString("0.#");DeferredSave();};
  return Row(LeftText(label,14),Inline(slider,t),42);
 }
 static DispatcherTimer delayed;
 static void DeferredSave(){if(delayed==null){delayed=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(400)};delayed.Tick+=(s,e)=>{delayed.Stop();Save();};}delayed.Stop();delayed.Start();}
 static void SelectFrame(Card card){selected=cfg.Cards.IndexOf(card);ShowSettings(0);}
 static void NewFrame(){
  if(!active)Reload(false);
  var n=frames.Count;
  var c=new Card{Name=cfg.Cards.Any(z=>z.Name==L("待整理"))?L("收纳框")+" "+(n+1):L("待整理"),Color=n%6,Bounds=Cells(3,0,3,3)};
  int lastX=Math.Max(0,nx-3);
  int lastY=Math.Max(0,ny-3);
  double best=double.PositiveInfinity;
  for(int y=0;y<=lastY;y++)for(int x=lastX;x>=0;x--){
   var r=Cells(x,y,3,3);if(!Clear(r))continue;
   int overlap=frames.Count(a=>a.model.Enabled&&a.model.Bounds.IntersectsWith(r));
   int filled=items.Count(t=>Loose(t)&&Foot(t.position).IntersectsWith(r));
   double score=100000*overlap+1000*filled+Math.Min(x,lastX-x)*8+y;
   if(score<best){c.Bounds=r;best=score;}
  }
  if(best>=100000){Notice(L("没有足够空位，请先缩小其他卡片。"));return;}cfg.Enabled=true;cfg.Cards.Add(c);selected=n;frames.Add(new FrameBox(c));SyncAll();Save();RenderPage();if(selectTitle!=null)selectTitle();
 }
 static void DeleteFrame(Card c){
  int index=cfg.Cards.IndexOf(c);if(index<0)return;
  foreach(var t in Members(c))t.group="";frames.RemoveAt(index);cfg.Cards.RemoveAt(index);selected=0;SyncAll();Save();RenderPage();
 }
 static void RefreshSize(){
  if(dimension==null||selected<0||selected>=frames.Count)return;
  var b=frames[selected].model.Bounds;
  dimension.Text=LF("{0:0} 列   ×   {1:0} 行",(b.Width+8)/cfg.Pitch,(b.Height+8)/(cfg.Pitch+3))+((readOK||active)&&cfg.Count?"     ·     "+LF("{0} 个图标",Members(frames[selected].model).Count):"");
 }

 static void FramesPage(){
  Note(L("拖动下方名称调整顺序。长按桌面卡片标题可移动，拖动边缘可调整大小。"));
  content.Children.Add(Row(LeftText(L("我的卡片")+"    "+frames.Count,15,"#FFF3FAFF",true),Inline(Button(cfg.Enabled?L("查看原桌面"):L("开启美化"),ToggleDesktop),Button(L("＋  添加卡片"),NewFrame,true)),47));
  if(frames.Count==0){Note(L("添加第一个卡片后即可调整它的位置和大小。"));return;}
  selected=Math.Max(0,Math.Min(selected,frames.Count-1));
  var listView=cardStrip=new CardStrip();
  var chips=new List<TextBlock>();
  for(int i=0;i<frames.Count;i++){
   var m=frames[i].model;
   var label=T(m.Name,13);label.MaxWidth=123;chips.Add(label);
   var dot=new Border{Width=9,Height=9,CornerRadius=new CornerRadius(5),Background=B(palette[m.Color])};
   var chip=Pane(Brushes.Transparent,12);chip.Child=Inline(dot,label);chip.Cursor=Cursors.Hand;
   chip.Height=36;chip.Padding=new Thickness(7,0,9,0);
   if(!m.Enabled)label.Opacity=.6;
   var choice=Lens(chip,13,i==selected);choice.Margin=new Thickness(0,4,9,3);
   choice.MouseEnter+=(s,e)=>chip.Background=B("#21FFFFFF");choice.MouseLeave+=(s,e)=>chip.Background=Brushes.Transparent;
   listView.AddChoice(choice);
  }
  content.Children.Add(listView);
  var frame=frames[selected];var c=frame.model;int index=selected;
  var editor=new TextBox{Text=c.Name,MaxLength=18,FontSize=14,Margin=new Thickness(0,1,0,1),Width=195,VerticalContentAlignment=VerticalAlignment.Center,Foreground=Brushes.White,CaretBrush=Brushes.White,Background=Brushes.Transparent,BorderThickness=new Thickness(0)};
  editor.TextChanged+=(s,e)=>{c.Name=string.IsNullOrWhiteSpace(editor.Text)?L("未命名"):editor.Text.Trim();chips[index].Text=c.Name;frame.UpdateTitle();DeferredSave();};
  selectTitle=()=>{editor.Focus();editor.SelectAll();};
  var field=new Border{Padding=new Thickness(11,1,11,1),Background=B("#55102336"),BorderThickness=new Thickness(1),BorderBrush=B("#3AB5E8FF"),CornerRadius=new CornerRadius(10),Child=editor,Height=34,VerticalAlignment=VerticalAlignment.Center};
  var colors=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
  for(int i=0;i<palette.Length;i++){
   int j=i;var sw=new Border{Width=24,Height=24,Background=B(palette[j]),CornerRadius=new CornerRadius(13),Margin=new Thickness(7,0,3,0),Cursor=Cursors.Hand};
   if(c.Color==j)sw.Child=Symbol("\uE73E",13);if(sw.Child!=null)((TextBlock)sw.Child).Foreground=B("#FF29243A");
   sw.MouseLeftButtonUp+=(s,e)=>{c.Color=j;SyncAll();Save();RenderPage();};colors.Children.Add(sw);
  }
  dimension=LeftText("",13,"#FFCBDFF3");RefreshSize();
  var remove=Button(L("移除卡片"),()=>DeleteFrame(c));remove.ToolTip=L("移除后，图标会回到美化桌面的空位。");
  Block(Row(LeftText(L("名称"),14),field),Row(LeftText(L("强调色"),14),colors),
   Setting(L("显示这张卡片"),c.Enabled,v=>{c.Enabled=v;SyncAll();chips[index].Opacity=v?1:.6;}),
   Setting(L("锁定位置和大小"),c.Locked,v=>{c.Locked=v;SyncAll();}),
   Row(dimension,remove,51));
  Note(L("在空白处拖动可框选图标，按住 Ctrl 可增减选择。卡片内可自由留空。"));
 }
 static void IslandPage(){
  Note(L("在灵动岛上滚动鼠标切换视图，右键打开设置。"));
  var options=new UniformGrid{Columns=3,Rows=1,Margin=new Thickness(0,8,0,9)};
  string[] glyphs={"\uE8D6","\uE950","\uE917"};string[] desc={L("曲目与播放控制"),L("CPU · 内存 · GPU · 下载"),L("本地日期与时间")};
  for(int i=0;i<3;i++){
   int j=i;var p=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
   var mark=Symbol(glyphs[i],22);mark.Foreground=B("#FFA5EEFF");p.Children.Add(mark);
   var t=T(modes[j],15);t.Margin=new Thickness(0,9,0,4);p.Children.Add(t);p.Children.Add(new Viewbox{StretchDirection=StretchDirection.DownOnly,Height=17,Margin=new Thickness(4,0,4,0),Child=T(desc[i],11,"#FFCBDCEE")});
   var pick=Tap(p,()=>Switch(j),modes[i]);Press(pick);pick.CornerRadius=new CornerRadius(17);
   var option=Lens(pick,17,cfg.Mode==i);option.Height=93;option.Margin=new Thickness(3,0,3,0);
   options.Children.Add(option);
  }
  content.Children.Add(options);
  ModuleOptions();
  Block(Setting(L("显示灵动岛"),cfg.Island,v=>{cfg.Island=v;EnsureIsland();UpdateLyrics();PaintHearts();SyncAll();}),
    Setting(L("鼠标悬停时展开"),cfg.Hover,v=>{cfg.Hover=v;openDelay.Stop();shutDelay.Stop();WatchOutside();}),
    
    Setting(L("全屏应用时隐藏"),cfg.Full,v=>cfg.Full=v),
    Range(L("距屏幕顶部"),cfg.Top,0,54,v=>{cfg.Top=(int)v;island.Top=area.Top+cfg.Top;SyncAll();PositionIsland();}));
  Note(L("点击灵动岛展开，再点顶部收起。关闭悬停展开后，点击岛外也能收起。"));
 }
 static void LayoutPage(){
  Note(L("图标与卡片共用网格。关闭美化即可恢复 Windows 布局。"));
  Block(Setting(L("美化模式"),cfg.Enabled,v=>{cfg.Enabled=v;Reload(false);}),
   LanguageRow(),
   Range(L("图标大小"),cfg.Size,22,36,v=>{cfg.Size=(int)v;SyncAll();}),
   Range(L("网格间距"),cfg.Pitch,68,86,v=>{cfg.Pitch=(int)v;SyncAll();}),
   Range(L("玻璃底色浓度  %"),cfg.Shade,35,92,v=>{cfg.Shade=(int)v;foreach(var f in frames)f.Look();}),
   Setting(L("液态动效"),cfg.Smooth,UpdateLightSetting),
   !HasBranding?null:Row(LeftText(L("播放清暮工作室开头动画"),14),Inline(Button(L("预览片头"),()=>{if(Fluid)PlayOpening();else if(!test)Notice(L("请先开启系统动画和液态动效。"));}),Toggle(cfg.Intro,v=>cfg.Intro=v)),48),
   Setting(L("在控制中心显示图标数量"),cfg.Count,v=>{cfg.Count=v;SyncAll();}),
   Range(L("边线粗细"),cfg.Stroke,1,4,v=>{cfg.Stroke=v;foreach(var f in frames)f.Look();},.2),
   Range(L("卡片圆角"),cfg.Round,4,28,v=>{cfg.Round=(int)v;SyncAll();}));
  Block(Row(LeftText(LF("图标网格    {0} × {1}     ·     {2} 个图标",cfg.Pitch,cfg.Pitch+3,items.Count),13,"#FFD9EDFF"),Button(L("刷新图标"),()=>{Reload(true);RenderPage();})));
  Note(L(HasBranding?"卡片按整格移动和缩放。顶部为灵动岛预留空间。关闭液态动效也会跳过片头。":"卡片按整格移动和缩放。顶部为灵动岛预留空间。"));
 }
}
