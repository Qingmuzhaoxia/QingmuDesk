partial class Desk{
 static Border Button(string label,Action click,bool primary=false){
  var text=T(label,13,primary?"#FF092439":"#FFF0F6FF");text.FontWeight=FontWeights.Medium;
  var b=Tap(text,click,label);
  Brush bg=primary?Blend("#B4F6FF","#7FC7F6",55):Blend("#26DCFAFF","#126CB9F3",75);
  b.Height=36;b.Padding=new Thickness(15,0,15,0);b.Background=bg;b.VerticalAlignment=VerticalAlignment.Center;
  b.CornerRadius=new CornerRadius(12);b.BorderBrush=Rim(primary?.78:.36);b.BorderThickness=new Thickness(1);
  b.MouseLeave+=(s,e)=>b.Background=bg;b.MouseEnter+=(s,e)=>b.Background=primary?Blend("#E3FFFF","#88DCFF"):B("#465BA4DC");
  Press(b);return b;
 }
 static Border Block(params UIElement[] rows){
  var p=new StackPanel();
  foreach(var b in rows){
   if(b==null)continue;
   if(p.Children.Count>0)p.Children.Add(new Border{Height=1,Background=Blend("#14E0F4FF","#0CDEF4FF",0)});
   p.Children.Add(b);
  }
  var wrap=Lens(p,20);wrap.Padding=new Thickness(21,9,21,9);wrap.Margin=new Thickness(0,9,0,9);
  content.Children.Add(wrap);return wrap;
 }
 static Border Toggle(bool on,Action<bool> change){
  return SwitchControl(on,v=>{change(v);Save();return true;});
 }
 static Border SwitchControl(bool on,Func<bool,bool> commit){
  var shift=new TranslateTransform(on?19:0,0);var stretch=new ScaleTransform();
  var transforms=new TransformGroup();transforms.Children.Add(stretch);transforms.Children.Add(shift);
  var dot=new Border{Height=19,Width=19,HorizontalAlignment=HorizontalAlignment.Left,CornerRadius=new CornerRadius(10),
   Background=Blend("#FFFFFF","#D8EBFF"),Margin=new Thickness(3,0,0,0),RenderTransformOrigin=new Point(.5,.5),RenderTransform=transforms,
   Effect=new DropShadowEffect{ShadowDepth=1,BlurRadius=4,Opacity=.32}};
  var track=Blend("#60DCEDFF","#317093BB",75);
  var b=new Border{Width=46,Height=26,VerticalAlignment=VerticalAlignment.Center,Cursor=Cursors.Hand,CornerRadius=new CornerRadius(13),
   BorderThickness=new Thickness(1),BorderBrush=Rim(.65),Child=dot,Focusable=true,Background=track};
  Action<bool> paint=move=>{
   Color[] colors=on?new[]{Color.FromRgb(69,211,238),Color.FromRgb(43,129,234)}:new[]{Color.FromArgb(117,132,157,190),Color.FromArgb(105,82,113,150)};
   for(int j=0;j<2;j++){
    var stop=track.GradientStops[j];var orig=stop.Color;stop.Color=colors[j];
    if(move&&Fluid)stop.BeginAnimation(GradientStop.ColorProperty,new ColorAnimation(orig,colors[j],TimeSpan.FromMilliseconds(195)){FillBehavior=FillBehavior.Stop});
   }
   if(move&&Fluid){
    Animate(shift,TranslateTransform.XProperty,on?19:0,255);
    Squish(stretch,ScaleTransform.ScaleXProperty,1.33,245);Squish(stretch,ScaleTransform.ScaleYProperty,.87,230);
   }else{shift.BeginAnimation(TranslateTransform.XProperty,null);shift.X=on?19:0;}
  };
  paint(false);Action toggle=()=>{if(commit(!on)){on=!on;paint(true);}};
  b.MouseLeftButtonDown+=(s,e)=>{b.CaptureMouse();e.Handled=true;};
  b.MouseLeftButtonUp+=(s,e)=>{if(!b.IsMouseCaptured)return;b.ReleaseMouseCapture();if(b.IsMouseOver)toggle();e.Handled=true;};
  b.KeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Space&&!e.IsRepeat){toggle();e.Handled=true;}};
  return b;
 }
 static ControlTemplate sliderSkin;
 static ControlTemplate RangeSkin(){
  if(sliderSkin==null)sliderSkin=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"
  <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Slider'>
   <Grid Height='32' Background='Transparent'>
    <Border Height='5' Background='#556D89AC' CornerRadius='3' Margin='5,0'/>
    <Track Name='PART_Track'>
     <Track.DecreaseRepeatButton><RepeatButton Command='Slider.DecreaseLarge'><RepeatButton.Template><ControlTemplate TargetType='RepeatButton'>
      <Grid Background='Transparent'><Border Height='5' CornerRadius='3' Margin='5,0,-8,0'>
       <Border.Background><LinearGradientBrush StartPoint='0,0' EndPoint='1,0'><GradientStop Color='#729DFD'/><GradientStop Color='#8DF4FC' Offset='1'/></LinearGradientBrush></Border.Background>
      </Border></Grid>
     </ControlTemplate></RepeatButton.Template></RepeatButton></Track.DecreaseRepeatButton>
     <Track.Thumb><Thumb Width='20' Height='20' Cursor='Hand'><Thumb.Template><ControlTemplate TargetType='Thumb'>
      <Grid><Ellipse Fill='#738BDAFF' Stroke='#CDFDFFFF'/><Ellipse Margin='3' Fill='#EFFAFF'/></Grid>
     </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
     <Track.IncreaseRepeatButton><RepeatButton Command='Slider.IncreaseLarge'><RepeatButton.Template><ControlTemplate TargetType='RepeatButton'><Border Background='Transparent'/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.IncreaseRepeatButton>
    </Track>
   </Grid></ControlTemplate>");
  return sliderSkin;
 }
 static void RenderPage(){
  if(manager==null)return;
  languageBox=null;content.Children.Clear();nav.Children.Clear();live=null;cardStrip=null;metricValues=null;dimension=null;selectTitle=null;
  string[] titles={L("收纳卡片"),L("灵动岛"),L("外观与吸附")};
  string[] paths={"M3,4 H10 V11 H3 Z M14,4 H21 V8 H14 Z M3,15 H10 V20 H3 Z M14,12 H21 V20 H14 Z",
   "M7,6 H17 A6,6 0 0 1 17,18 H7 A6,6 0 0 1 7,6 Z M7,11 V13 M11,9 V15 M15,11 V13",
   "M3,6 H7 M11,6 H21 M3,12 H14 M18,12 H21 M3,18 H7 M11,18 H21 M11,6 A2,2 0 1 1 7,6 A2,2 0 1 1 11,6 M18,12 A2,2 0 1 1 14,12 A2,2 0 1 1 18,12 M11,18 A2,2 0 1 1 7,18 A2,2 0 1 1 11,18"};
  for(int i=0;i<3;i++){
   int j=i;var icon=LineArt(paths[i],19);icon.Margin=new Thickness(0,0,14,0);
   var navLabel=LeftText(titles[j],titles[j].Length>14?11.5:14,i==pageIndex?"#FFFFFF":"#BED3E9",i==pageIndex);
   var inner=new DockPanel{VerticalAlignment=VerticalAlignment.Center};
   navLabel.TextWrapping=TextWrapping.Wrap;
   inner.Children.Add(icon);inner.Children.Add(navLabel);
   var b=Tap(inner,()=>{if(pageIndex!=j){pageIndex=j;RenderPage();}},titles[j]);b.Height=48;
   b.CornerRadius=new CornerRadius(15);b.Margin=new Thickness(0,3,0,3);b.Padding=new Thickness(19,0,0,0);
   nav.Children.Add(b);
  }
  SelectPill(pageIndex);if(previousTab!=pageIndex)managerScroll.ScrollToTop();previousTab=pageIndex;
  var heading=LeftText(titles[pageIndex],27,"#FFF7FCFF",true);
  heading.Margin=new Thickness(0,0,0,5);content.Children.Add(heading);
  if(pageIndex==0)FramesPage();else if(pageIndex==1)IslandPage();else LayoutPage();
  SaveState();
 }
 static void SaveState(){
  if(saved==null)return;
  saved.Text=saveError?L("保存失败"):L("已自动保存");saved.Foreground=B(saveError?"#FFFFB49C":"#BBCFDF");
 }
 static Border CaptionKey(string symbol,Action action,string name){
  var b=Tap(Symbol(symbol,12),action,L(name));refreshChrome+=()=>b.ToolTip=L(name);b.Width=40;b.Height=32;
  System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(b,true);
  return b;
 }
 static void SkinScroll(ScrollViewer viewer){
  var style=new Style(typeof(ScrollBar));
  style.Setters.Add(new Setter(FrameworkElement.WidthProperty,10.0));
  style.Setters.Add(new Setter(Control.TemplateProperty,System.Windows.Markup.XamlReader.Parse(@"
  <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ScrollBar'>
   <Grid Background='Transparent' Margin='0,4,3,6'>
    <Track Name='PART_Track' Orientation='Vertical' IsDirectionReversed='True' ViewportSize='{TemplateBinding ViewportSize}'>
     <Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0'/></Track.DecreaseRepeatButton>
     <Track.Thumb><Thumb Width='4'><Thumb.Template><ControlTemplate TargetType='Thumb'>
      <Border CornerRadius='2' Background='#609ED8FF'/>
     </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
     <Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0'/></Track.IncreaseRepeatButton>
    </Track>
   </Grid></ControlTemplate>")));
  viewer.Resources.Add(typeof(ScrollBar),style);
 }
 static void BuildStudio(){
  manager=new Window{Title=StudioTitle,Icon=MarkImage(),Width=Math.Min(918,area.Width-24),Height=Math.Min(654,area.Height-20),
   MinWidth=Math.Min(716,area.Width-16),MinHeight=Math.Min(476,area.Height-16),WindowStartupLocation=WindowStartupLocation.CenterScreen,
   Background=B("#101D37"),FontFamily=new FontFamily("Microsoft YaHei UI"),UseLayoutRounding=true};
  var chrome=new System.Windows.Shell.WindowChrome{CaptionHeight=39,GlassFrameThickness=new Thickness(0),ResizeBorderThickness=new Thickness(5),
    CornerRadius=new CornerRadius(14),UseAeroCaptionButtons=false};
  System.Windows.Shell.WindowChrome.SetWindowChrome(manager,chrome);
  manager.KeyDown+=MusicKeyDown;
  manager.Closing+=(s,e)=>{EndOpening();if(!done){e.Cancel=true;manager.Hide();Save();}};
  shell=new Grid{ClipToBounds=true};manager.Content=shell;
  manager.StateChanged+=(s,e)=>{
   if(manager.WindowState==WindowState.Minimized)return;
   cfg.Maximized=manager.WindowState==WindowState.Maximized;
   shell.Margin=new Thickness(cfg.Maximized?7:0);
  };
  if(cfg.Maximized){shell.Margin=new Thickness(7);manager.WindowState=WindowState.Maximized;}
  shell.Children.Add(new Coast(false));
  var root=new DockPanel();shell.Children.Add(root);
  var left=new DockPanel{Margin=new Thickness(17,36,17,20)};
  var sidebar=new Border{Width=206,Child=left,Background=Blend("#7A10243D","#4413203B",83),BorderBrush=B("#24C3F0FF"),BorderThickness=new Thickness(0,0,1,0)};
  DockPanel.SetDock(sidebar,Dock.Left);root.Children.Add(sidebar);
  brandBadge=new Viewbox{Width=42,Height=42,Child=HasBranding?(UIElement)new Signature{progress=1}:Badge(42)};
  var brand=FixedLabel("清暮桌面",16,"#F5FAFF",true);
  var subline=LeftText("QINGMU  DESK",10,"#B6CDE3");subline.FontFamily=new FontFamily("Segoe UI Semibold");subline.Margin=new Thickness(1,2,0,0);
  Action brandText=()=>{brand.FontSize=Locale.EastAsian?18:15;subline.Text=Locale.EastAsian?"QINGMU  DESK":L("控制中心");};
  brandText();refreshChrome+=brandText;
  var words=new StackPanel();words.Children.Add(brand);words.Children.Add(subline);
  var logo=Inline(brandBadge,words);logo.Margin=new Thickness(7,0,0,43);DockPanel.SetDock(logo,Dock.Top);left.Children.Add(logo);
  var footer=new StackPanel();footer.Children.Add(LoginRow());
  var exit=Tap(Inline(Symbol("\uE7E8",15),FixedLabel("退出清暮桌面",13)),Exit,L("保存布局并恢复 Windows 图标"));
  refreshChrome+=()=>exit.ToolTip=L("保存布局并恢复 Windows 图标");
  exit.Padding=new Thickness(10,0,0,0);exit.Height=41;footer.Children.Add(exit);
  var credit=FixedLabel(HasBranding?"清暮工作室制作":"社区版 · 非官方",11,"#CBEAFF");credit.Margin=new Thickness(19,7,0,0);footer.Children.Add(credit);
  var version=LeftText("VERSION    5.4.3",10,"#B8D0EB");version.Margin=new Thickness(19,4,0,0);version.FontFamily=new FontFamily("Segoe UI Semibold");
  footer.Children.Add(version);DockPanel.SetDock(footer,Dock.Bottom);left.Children.Add(footer);
  var stack=new Grid{VerticalAlignment=VerticalAlignment.Top};
  tidePill=Lens(null,15,true);tidePill.Height=48;tidePill.VerticalAlignment=VerticalAlignment.Top;tidePill.IsHitTestVisible=false;
  tidePill.RenderTransformOrigin=new Point(.5,.5);tideScale=new ScaleTransform();tideOffset=new TranslateTransform();
  var tr=new TransformGroup();tr.Children.Add(tideScale);tr.Children.Add(tideOffset);tidePill.RenderTransform=tr;
  stack.Children.Add(tidePill);nav=new StackPanel();stack.Children.Add(nav);left.Children.Add(stack);
  var main=new DockPanel();root.Children.Add(main);
  var caption=new DockPanel{Height=40,Margin=new Thickness(0,1,8,0),LastChildFill=false};
  var controls=Inline(CaptionKey("\uE921",()=>manager.WindowState=WindowState.Minimized,"最小化"),
    CaptionKey("\uE922",()=>manager.WindowState=manager.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized,"最大化或还原"),
    CaptionKey("\uE8BB",()=>manager.Close(),"收起到托盘"));
  DockPanel.SetDock(controls,Dock.Right);caption.Children.Add(controls);
  saved=LeftText("",12);var state=Inline(new Ellipse{Width=6,Height=6,Fill=B("#7FEADB")},saved);
  state.Margin=new Thickness(0,0,18,0);DockPanel.SetDock(state,Dock.Right);caption.Children.Add(state);
  DockPanel.SetDock(caption,Dock.Top);main.Children.Add(caption);
  content=new StackPanel{Margin=new Thickness(34,6,34,24),MaxWidth=890};
  managerScroll=new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
  SkinScroll(managerScroll);main.Children.Add(managerScroll);InstallLight();
 }
 static void ShowSettings(int tab){
  if(done)return;
  pageIndex=tab;
  if(manager==null)BuildStudio();
  else EndOpening();
  RenderPage();if(test&&!manager.IsLoaded){manager.WindowStartupLocation=WindowStartupLocation.Manual;manager.Left=-6000;manager.ShowActivated=!cfg.Maximized;}
  bool openingNow=HasBranding&&(!test||motionTest)&&!launched&&Fluid&&cfg.Intro;launched=true;
  if(manager.WindowState==WindowState.Minimized)manager.WindowState=cfg.Maximized?WindowState.Maximized:WindowState.Normal;
  if(!manager.IsVisible)manager.Show();
  if(openingNow)PlayOpening();
  if(!test)manager.Activate();
 }
}
