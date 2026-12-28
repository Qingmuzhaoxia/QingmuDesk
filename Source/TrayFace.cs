partial class Desk{
 static Window trayPanel;
 sealed class TrayFace{
  readonly List<Border> buttons=new List<Border>();
  readonly List<Action> actions=new List<Action>();
  readonly StackPanel rows=new StackPanel{Margin=new Thickness(9,7,9,8)};
  public Border panel;
  int currentIndex=-1;
  void Line(){
   rows.Children.Add(new Border{Height=1,Margin=new Thickness(9,5,9,5),Background=Blend("#164FEAFF","#55D5F2FF",0)});
  }
  void Option(string glyph,string label,Action act,bool danger=false){
   int index=actions.Count;
   var item=new DockPanel{Margin=new Thickness(12,0,12,0),IsHitTestVisible=false};
   var mark=Symbol(glyph,16);mark.Width=19;mark.Margin=new Thickness(0,0,11,0);
   mark.Foreground=B(danger?"#FFB4BA":"#A5DFFF");
   item.Children.Add(mark);
   item.Children.Add(LeftText(label,13,danger?"#FFD0D2":"#EFF8FF"));
   var b=Tap(item,()=>Run(index),null);
   b.Height=36;b.CornerRadius=new CornerRadius(10);b.Focusable=true;
   System.Windows.Automation.AutomationProperties.SetName(b,label);
   b.MouseEnter+=(s,e)=>Highlight(index);
   b.MouseLeave+=(s,e)=>{if(currentIndex==index)Highlight(-1);};
   b.GotKeyboardFocus+=(s,e)=>Highlight(index);
   Press(b);buttons.Add(b);actions.Add(act);rows.Children.Add(b);
  }
  public void Highlight(int index){
   if(currentIndex>=0)buttons[currentIndex].Background=Brushes.Transparent;
   currentIndex=index;
   if(index>=0)buttons[index].Background=index==buttons.Count-1?B("#29FF91A3"):Blend("#395ACBFF","#275A94E0",0);
  }
  void Run(int index){
   if(test||index<0||trayPanel==null)return;
   trayPanel.Close();actions[index]();
  }
  public TrayFace(){
   var head=new DockPanel{Margin=new Thickness(8,4,10,2),Height=34};
   var logo=Badge(27);logo.Margin=new Thickness(0,0,9,0);head.Children.Add(logo);
   var status=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
   status.Children.Add(new Ellipse{Width=6,Height=6,Margin=new Thickness(0,0,5,0),Fill=B(active?"#80EDD1":"#FFCF9F")});
   status.Children.Add(T(active?L("运行中"):L("原桌面"),11,"#C8DFF4"));
   DockPanel.SetDock(status,Dock.Right);head.Children.Add(status);
   head.Children.Add(LeftText(Title,14,"#F6FBFF",true));rows.Children.Add(head);
   Line();
   Option("\uE80F",L("控制中心"),()=>ShowSettings(0));
   Option("\uE7F4",L("灵动岛"),()=>ShowSettings(1));
   Option("\uE790",L("外观与吸附"),()=>ShowSettings(2));
   Line();
   Option("\uE72C",L("刷新图标"),()=>Reload(true));
   Option("\uE7F8",cfg.Enabled?L("切换到原桌面"):L("开启美化桌面"),ToggleDesktop);
   Line();Option("\uE7E8",L("退出清暮桌面"),Exit,true);
   var surface=new Grid();surface.Children.Add(rows);
   surface.Children.Add(new PointerLight(surface,100,"#3467DCFF"));
   surface.SizeChanged+=(s,e)=>surface.Clip=new RectangleGeometry(new Rect(e.NewSize),17,17);
   panel=Lens(surface,18);panel.Width=Locale.EastAsian?225:248;
   panel.Background=Blend("#EF2C4A71","#F50E1930",70);
   panel.UseLayoutRounding=true;
   System.Windows.Documents.TextElement.SetFontFamily(panel,new FontFamily("Microsoft YaHei UI"));
   TextOptions.SetTextFormattingMode(panel,TextFormattingMode.Display);
   panel.BorderBrush=Rim(.52);
   panel.Effect=new DropShadowEffect{Color=Colors.Black,ShadowDepth=3,BlurRadius=16,Opacity=.42};
  }
  public void OnKey(object sender,KeyEventArgs e){
   int n=buttons.Count;
   if(e.Key==System.Windows.Input.Key.Escape)((Window)sender).Close();
   else if(e.Key==System.Windows.Input.Key.Down)buttons[(currentIndex+1)%n].Focus();
   else if(e.Key==System.Windows.Input.Key.Up)buttons[currentIndex<=0?n-1:currentIndex-1].Focus();
   else if(e.Key==System.Windows.Input.Key.Enter||e.Key==System.Windows.Input.Key.Space)Run(currentIndex);
   else return;
   e.Handled=true;
  }
  public static void Check(){
   var face=new TrayFace();var pane=face.panel;
   pane.Measure(new Size(300,480));pane.Arrange(new Rect(pane.DesiredSize));pane.UpdateLayout();
   Assert(face.buttons.Count==6&&pane.ActualHeight<360,"tray layout");
   face.Highlight(0);pane.UpdateLayout();Snapshot(pane,"tray");
  }
 }
 static void OpenTray(){
  if(done||test)return;
  if(trayPanel!=null){trayPanel.Close();return;}
  var at=Forms.Cursor.Position;var monitor=Forms.Screen.FromPoint(at).WorkingArea;
  var face=new TrayFace();var menu=face.panel;
  menu.Margin=new Thickness(10);menu.Measure(new Size(380,500));
  var w=trayPanel=new Window{Title=Title+" · "+L("快捷菜单"),WindowStyle=WindowStyle.None,
   AllowsTransparency=true,ShowInTaskbar=false,Topmost=true,ResizeMode=ResizeMode.NoResize,
   Background=Brushes.Transparent,Content=menu,Width=menu.DesiredSize.Width,Height=menu.DesiredSize.Height,
   UseLayoutRounding=true,FontFamily=new FontFamily("Microsoft YaHei UI")};
  w.Left=Clamp(at.X/dpi-w.Width+22,monitor.Left/dpi,monitor.Right/dpi-w.Width);
  double y=at.Y/dpi-w.Height;
  w.Top=Clamp(y>=monitor.Top/dpi?y:at.Y/dpi,monitor.Top/dpi,monitor.Bottom/dpi-w.Height);
  w.PreviewKeyDown+=face.OnKey;
  w.Deactivated+=(s,e)=>{if(w.IsVisible&&w==trayPanel)w.Close();};
  w.Closing+=(s,e)=>{if(trayPanel==w)trayPanel=null;};
  w.Show();SetForegroundWindow(new WindowInteropHelper(w).Handle);w.Activate();
  if(Fluid){
   var shift=new TranslateTransform(0,7);menu.RenderTransform=shift;
   menu.Opacity=0;Animate(menu,UIElement.OpacityProperty,1,112);Animate(shift,TranslateTransform.YProperty,0,167);
  }
 }
}
