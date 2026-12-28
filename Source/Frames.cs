partial class Desk {
 static string[] palette={"#E7DAFF","#AEDFFF","#FFCEAE","#ACF1D8","#FFBACE","#F6F4FF"};
 static List<FrameBox> frames=new List<FrameBox>();

 static int repairs;
 static IntPtr deskRoot;

 static double Clamp(double x,double a,double b){return Math.Max(a,Math.Min(b,x));}
 static double keepWidth,keepHeight=40;
 static void SyncExclusion(){
  if(capture!=null||goalWidth<=0||(goalWidth==keepWidth&&keepHeight==CompactHeight))return;
  Rect old=IslandKeepClear();keepWidth=goalWidth;keepHeight=CompactHeight;Rect now=IslandKeepClear();
  if(!active||!cfg.Island||test)return;
  bool changed=Active().Any(c=>now.IntersectsWith(c.Bounds))||
   items.Where(Loose).Any(t=>now.IntersectsWith(Foot(t.position))||
    (t.position!=t.home&&old.IntersectsWith(Foot(t.home))&&!now.IntersectsWith(Foot(t.home))));
  if(changed)SyncAll();
 }
 static Rect IslandKeepClear(){
  if(!cfg.Island)return Rect.Empty;
  double w=keepWidth>0?keepWidth:Math.Max(1,goalWidth);
  return new Rect(area.Left+(area.Width-w)*.5,area.Top+cfg.Top+6,w,keepHeight);
 }
 static bool Clear(Rect r){return !r.IntersectsWith(IslandKeepClear());}
 static Rect Fit(Rect b){
  double w=Clamp(b.Width,128,area.Width),h=Clamp(b.Height,134,area.Height);
  return new Rect(Clamp(b.X,area.Left,area.Right-w),Clamp(b.Y,area.Top,area.Bottom-h),w,h);
 }
 static int RoundCell(double a){return (int)Math.Floor(a+.5);}
 static Rect Cells(int x,int y,int cols,int rows){
  double dx=cfg.Pitch,dy=dx+3;
  return new Rect(area.Left+x*dx+4,area.Top+y*dy+4,cols*dx-8,rows*dy-8);
 }
 static Rect BoxGrid(Rect r){
  int cols=(int)Clamp(RoundCell((r.Width+8)/pitchX),2,nx),rows=(int)Clamp(RoundCell((r.Height+8)/pitchY),2,ny);
  return Cells((int)Clamp(RoundCell((r.Left-area.Left-4)/pitchX),0,nx-cols),(int)Clamp(RoundCell((r.Top-area.Top-4)/pitchY),0,ny-rows),cols,rows);
 }
 static bool Available(Rect r,Card skip){return Clear(r)&&!cfg.Cards.Any(c=>c!=skip&&c.Enabled&&c.Bounds.IntersectsWith(r));}
 static Rect NearestBox(Rect desired,Card self){
  var at=BoxGrid(desired);if(Available(at,self))return at;
  var best=Rect.Empty;double dist=double.MaxValue;
  int cw=RoundCell((at.Width+8)/pitchX),ch=RoundCell((at.Height+8)/pitchY);
  for(int x=0;x<=nx-cw;x++)for(int y=0;y<=ny-ch;y++){
   var v=Cells(x,y,cw,ch);var d=(v.TopLeft-desired.TopLeft).LengthSquared;
   if(d<dist&&Available(v,self)){best=v;dist=d;}
  }
  return best;
 }
 static void AlignFrames(){
  foreach(var c in cfg.Cards)c.Bounds=BoxGrid(c.Bounds);
  foreach(var c in Active()){
   if(Available(c.Bounds,c))continue;
   var r=NearestBox(c.Bounds,c);
   if(r.IsEmpty){
    for(int h=ny;h>=2&&r.IsEmpty;h--)r=NearestBox(Cells(0,0,Math.Max(2,RoundCell((c.Bounds.Width+8)/pitchX)),h),c);
   }
   if(!r.IsEmpty)c.Bounds=r;
  }
 }
 static Rect ResizeGrid(Rect initial,int edge,Vector delta,Card self){
  int x=RoundCell((initial.Left-area.Left-4)/pitchX),y=RoundCell((initial.Top-area.Top-4)/pitchY);
  int r=x+RoundCell((initial.Width+8)/pitchX),b=y+RoundCell((initial.Height+8)/pitchY);
  int a=(edge&1)!=0?(int)Clamp(x+RoundCell(delta.X/pitchX),0,r-2):x;
  int z=(edge&2)!=0?(int)Clamp(r+RoundCell(delta.X/pitchX),x+2,nx):r;
  int c=(edge&4)!=0?(int)Clamp(y+RoundCell(delta.Y/pitchY),0,b-2):y;
  int d=(edge&8)!=0?(int)Clamp(b+RoundCell(delta.Y/pitchY),y+2,ny):b;
  Rect best=Cells(a,c,z-a,d-c);
  if(Available(best,self))return best;
  double score=double.MaxValue;best=initial;
  for(int i=0;i<=Math.Abs(a-x)+Math.Abs(z-r);i++)for(int j=0;j<=Math.Abs(c-y)+Math.Abs(d-b);j++){
   int l=a+Math.Sign(x-a)*i,top=c+Math.Sign(y-c)*j;
   var opt=Cells(l,top,z+Math.Sign(r-z)*i-l,d+Math.Sign(b-d)*j-top);
   if(i*i+j*j<score&&Available(opt,self)){best=opt;score=i*i+j*j;}
  }
  return best;
 }
 static Brush Tint(string color,double opacity){var b=B(color);b.Opacity=Clamp(opacity,0,1);return b;}
 static void Animate(DependencyObject elem,DependencyProperty prop,double end,int ms){
  var a=new DoubleAnimation(end,TimeSpan.FromMilliseconds(Fluid?ms:0)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop};
  var u=elem as UIElement;
  if(u!=null){a.From=(double)u.GetValue(prop);u.SetValue(prop,end);u.BeginAnimation(prop,a);}
  else{var v=(Animatable)elem;a.From=(double)v.GetValue(prop);v.SetValue(prop,end);v.BeginAnimation(prop,a);}
 }

 static Canvas board;
 static HwndSource layer;
 static Window fakeHost;
 [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(Pt point);
 [DllImport("user32.dll")]static extern bool ShowWindow(IntPtr hwnd,int cmd);
 [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr hwnd,uint attr,out int v,int size);
 static bool isDesktop;
 static int returns,verified;
 static string issue="";
 static IntPtr Parent(){
  if(test)return new WindowInteropHelper(fakeHost).Handle;
  var h=IconList();return h==IntPtr.Zero?IntPtr.Zero:GetAncestor(h,1);
 }
 static bool Attached(){
  var id=Handle();return id!=IntPtr.Zero&&Native.IsWindow(id)&&GetAncestor(id,1)==Parent()&&(Style(id,-16)&0x40000000)!=0;
 }
 static bool Cloaked(IntPtr id){
  if(id==IntPtr.Zero)return false;
  int v;return DwmGetWindowAttribute(id,14,out v,4)==0&&v!=0;
 }
 static bool AtSurface(){
  if(!active||!Attached()||!Native.IsWindowVisible(Handle())||Cloaked(Handle()))return false;
  foreach(var c in Active()){
   var q=new Pt{X=(int)((c.Bounds.Left+32)*dpi),Y=(int)((c.Bounds.Top+25)*dpi)};
   if(WindowFromPoint(q)==Handle())return true;
  }
  return false;
 }
 static void Unmount(){
  var old=layer;layer=null;
  if(old!=null&&!old.IsDisposed){old.RootVisual=null;old.Dispose();}
 }
 static bool MountLayer(){
  try{
   var host=Parent();if(host==IntPtr.Zero)return false;
   var pt=new Pt();ClientToScreen(host,ref pt);
   int x=test?0:(int)Math.Round(area.Left*dpi)-pt.X,y=test?0:(int)Math.Round(area.Top*dpi)-pt.Y;
   int w=(int)Math.Round(area.Width*dpi),h=(int)Math.Round(area.Height*dpi);
   if(!Attached()){
    Unmount();
    var param=new HwndSourceParameters("清暮桌面 · 图标层",w,h){
     ParentWindow=host,WindowStyle=0x46000000,ExtendedWindowStyle=0x00000004,
     UsesPerPixelTransparency=true,PositionX=x,PositionY=y
    };
    layer=new HwndSource(param);layer.SizeToContent=SizeToContent.Manual;
    layer.CompositionTarget.BackgroundColor=Colors.Transparent;
    layer.RootVisual=board;
   }
   board.Width=scene.Width=area.Width;board.Height=scene.Height=area.Height;
   board.UpdateLayout();
   Native.SetWindowPos(Handle(),IntPtr.Zero,x,y,w,h,0x50);
   board.InvalidateVisual();scene.InvalidateVisual();
   bool ok=Attached()&&Native.IsWindowVisible(Handle())&&(Style(Handle(),-20)&0x80000)!=0;
   issue=ok?"":"not-visible-"+Style(Handle(),-20);
   return ok;
  }catch(Exception e){issue=e.GetType().Name+" "+e.HResult+" "+e.Message;return false;}
 }
 static Canvas scene;
 static bool active;
 static Border Pane(Brush fill,double rad){return new Border{Background=fill,CornerRadius=new CornerRadius(rad)};}
 static void At(UIElement el,double x,double y){Canvas.SetLeft(el,x);Canvas.SetTop(el,y);}
 static void Mount(Canvas c,FrameworkElement el,double x,double y,double w,double h){
  el.Width=w;el.Height=h;At(el,x,y);c.Children.Add(el);
 }
 static void CreateBoard(){
  if(test){
   fakeHost=new Window{Title="Qingmu test desktop",ShowActivated=false,ShowInTaskbar=false,WindowStyle=WindowStyle.None,Left=-6200,Top=-4200,Width=area.Width,Height=area.Height};fakeHost.Show();
  }
  board=new Canvas{ClipToBounds=true,Focusable=true};scene=new Canvas{ClipToBounds=true,Background=B("#01000000")};board.Children.Add(scene);
  System.Windows.Documents.TextElement.SetFontFamily(board,new FontFamily("Segoe UI, Microsoft YaHei UI"));
  RenderOptions.SetBitmapScalingMode(board,BitmapScalingMode.HighQuality);
  TextOptions.SetTextFormattingMode(board,TextFormattingMode.Display);
  board.UseLayoutRounding=true;
   board.PreviewMouseMove+=Motion;board.PreviewMouseLeftButtonUp+=(s,e)=>Release(false,e.GetPosition(scene));
  board.LostMouseCapture+=(s,e)=>{if(capture!=null&&!board.IsMouseCaptured)Release(true);};
  board.PreviewMouseDown+=(s,e)=>OutsideClick(false);
  scene.MouseLeftButtonDown+=BlankDown;
  scene.MouseRightButtonUp+=BlankMenu;
  board.KeyDown+=SelectionKey;board.KeyDown+=MusicKeyDown;
 }
 static IntPtr Handle(){return layer==null||layer.IsDisposed?IntPtr.Zero:layer.Handle;}
 static void FocusShell(){
  if(!active||capture!=null)return;
  var h=IconList();
  if(!test&&(h==IntPtr.Zero||h!=owned)){RetryRead(true);return;}
  if(!test&&Native.IsWindowVisible(h)&&h==owned){
   if(!Protected()){Pause();RetryRead(true);return;}
   Native.ShowWindowAsync(h,0);
   if(Attached())Native.SetWindowPos(Handle(),IntPtr.Zero,0,0,0,0,0x53);
  }
  var id=Handle();
  string cls=Class(Native.GetForegroundWindow());
  bool desktop=cls=="WorkerW"||cls=="Progman"||cls=="SHELLDLL_DefView";
  bool entered=desktop&&!isDesktop;isDesktop=desktop;
  if(entered)returns++;
  if(entered||!Attached()||!Native.IsWindowVisible(id)||IsIconic(id)||Cloaked(id)){
   if(IsIconic(id))ShowWindow(id,4);
   if(!MountLayer()){RetryRead(true);return;}
   repairs++;
   if(!test&&entered&&cfg.Island){
    EnsureIsland();var bar=new WindowInteropHelper(island).Handle;
    if(bar!=IntPtr.Zero)Native.SetWindowPos(bar,new IntPtr(-1),0,0,0,0,0x53);
   }
   if(!test)Status();
  }
  if(desktop&&verified<returns&&AtSurface()){verified=returns;Status();}
 }
  static void Pause(){
  active=false;Restore();if(Handle()!=IntPtr.Zero)ShowWindow(Handle(),0);
 }
 static void SyncAll(){
  GridSize();AlignFrames();
  if(!cfg.Enabled){Pause();return;}
  if(!test&&!readOK&&!active){RetryRead(true);return;}
  if(!Fits()||items.Count==0){
   Pause();Notice(L("桌面视图未就绪或空位不足，已保留原桌面。请缩小卡片或减小网格间距。"));return;
  }
  scene.Children.Clear();
  foreach(var f in frames)if(f.model.Enabled)f.Draw();
  foreach(var v in items.Where(Loose)){
   var r=IconBox(v.position);
   Mount(scene,Tile(v,null,r.Width,r.Height),r.Left-area.Left,r.Top-area.Top,r.Width,r.Height);
  }
  if(!MountLayer()){
   if(!active||!Attached()||!Native.IsWindowVisible(Handle()))Pause();
   RetryRead(true);return;
  }
  if(!Cover()){Pause();RetryRead(true);return;}
  active=true;RefreshSize();
 }
 // Grid spacing affects cell centres, never the size of a highlighted or moving icon.
 // With two columns the card loses 13 DIP per cell to outer and inner margins.
 // Height includes the 4 DIP gap, 16 DIP label and the two selection edges.
 const double IconCorner=9;
 static double IconWidth{get{return cfg.Pitch-14;}}
 static double IconHeight{get{return cfg.Size+22;}}
 static Rect IconBox(Point centre){
  return new Rect(centre.X-IconWidth*.5,centre.Y-IconHeight*.5,IconWidth,IconHeight);
 }
 static Border Tile(Entry t,FrameBox f,double w,double h){
  var hit=f==null?B("#01000000"):Brushes.Transparent;
  var b=Pane(hit,IconCorner);t.tile=b;b.ToolTip=Pictures.Preview(t);ToolTipService.SetInitialShowDelay(b,420);
  b.ToolTipOpening+=(s,e)=>{if(capture!=null||DesktopMenu.showing)e.Handled=true;};
  var content=new StackPanel{VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center,IsHitTestVisible=false};
  var img=new Image{Source=t.icon,Width=cfg.Size,Height=cfg.Size,Stretch=Stretch.Uniform};
  content.Children.Add(img);
  var name=T(t.label,11.5);name.FontFamily=new FontFamily("Microsoft YaHei UI");name.Margin=new Thickness(0,4,0,0);name.Height=16;name.Width=Math.Max(25,w-4);
  name.Effect=new DropShadowEffect{Color=Colors.Black,Opacity=.98,ShadowDepth=.9,BlurRadius=f==null?4:2};
  content.Children.Add(name);b.Child=content;
  PaintSelection(t);
  b.MouseEnter+=(s,e)=>PaintSelection(t);
  b.MouseLeave+=(s,e)=>PaintSelection(t);
  b.MouseLeftButtonDown+=(s,e)=>{
   if(e.ClickCount==2&&Keyboard.Modifiers==ModifierKeys.None){OpenItem(t,false);e.Handled=true;return;}
   Begin(f,t,-1,e);e.Handled=true;
  };
  b.MouseRightButtonUp+=(s,e)=>{
   e.Handled=true;
   Pt pt;if(!test&&capture==null&&GetCursorPos(out pt))DesktopMenu.Show(pt,t);
  };
  b.ContextMenuOpening+=(s,e)=>e.Handled=true;
  return b;
 }
 class FrameBox{
  public Card model;
  public Canvas root,inner;public PointerLight light;
  public Border line,title,band,scrollMark,edgeZone,separator;
  Dictionary<Entry,Border> tiles=new Dictionary<Entry,Border>();
  public TextBlock caption;
  public List<Entry> members;
  public Border frost;public ImageBrush lens;public Bevel glint;
  public int cols,rows,offset;
  public Dictionary<Entry,int> slots;
  public Point Center(int slot){
   return new Point(model.Bounds.X+9+(slot%cols+.5)*cw,model.Bounds.Y+top+(slot/cols-offset+.5)*ch);
  }
  public double cw,ch;
  public bool hover,near;
  public const double top=53;
  public FrameBox(Card c){model=c;}
  public void UpdateTitle(){
   if(caption==null)return;
   caption.Text=cfg.Label?model.Name:"";
   if(title!=null)title.ToolTip=model.Locked?L("已锁定 · 右键管理"):model.Name+"  ·  "+L("长按拖动整张卡片");
  }
  public void Look(){
   if(line==null)return;
   var col=palette[model.Color];bool target=over==this;
   line.CornerRadius=new CornerRadius(cfg.Round);
   frost.CornerRadius=line.CornerRadius;
   frost.Opacity=.72;
   line.Background=Smoke(cfg.Shade*.0087);
   line.BorderBrush=Rim(target?.52:near?.39:hover?.32:.21);
   line.BorderThickness=new Thickness(Math.Min(1.4,cfg.Stroke*.57));
   glint.Set(model.Bounds,cfg.Round,target?.96:near?.82:hover?.76:.61);
   band.Background=Tint(col,.74);


  }
  public void Draw(){
   root=new Canvas{Background=Brushes.Transparent};scene.Children.Add(root);tiles.Clear();
   edgeZone=Pane(B("#01000000"),0);root.Children.Add(edgeZone);At(edgeZone,-4,-4);
   lens=FrostLens();frost=Pane(lens,15);frost.IsHitTestVisible=false;
   frost.Effect=new DropShadowEffect{BlurRadius=17,ShadowDepth=4,Opacity=.27,Color=Colors.Black};
   root.Children.Add(frost);
   line=Pane(null,15);line.IsHitTestVisible=false;root.Children.Add(line);
   light=new PointerLight(root,188,"#2E85E3FF");root.Children.Add(light);
   glint=new Bevel();root.Children.Add(glint);
   title=Pane(Brushes.Transparent,10);root.Children.Add(title);
   var row=new DockPanel{Margin=new Thickness(14,0,13,0),IsHitTestVisible=false};title.Child=row;
   band=Pane(null,2);band.Width=4;band.Height=15;band.Margin=new Thickness(0,0,9,0);DockPanel.SetDock(band,Dock.Left);row.Children.Add(band);
   caption=LeftText("",14,"#FFF9F7FF",true);caption.Margin=new Thickness(0,0,6,0);caption.FontFamily=new FontFamily("Microsoft YaHei UI");row.Children.Add(caption);
   separator=new Border{Height=1,Background=Blend("#40D3EDFF","#0ACFEBFF",0),IsHitTestVisible=false};root.Children.Add(separator);At(separator,13,46);
   inner=new Canvas{ClipToBounds=true,Background=Brushes.Transparent};root.Children.Add(inner);At(inner,9,top);
   scrollMark=Pane(B("#82FFFFFF"),2);scrollMark.Width=3;scrollMark.IsHitTestVisible=false;root.Children.Add(scrollMark);
   members=Members(model);UpdateTitle();
   root.MouseEnter+=(s,e)=>{hover=true;Look();};
   root.MouseMove+=(s,e)=>{
    if(capture!=null||model.Locked)return;
    var p=e.GetPosition(root);int m=Hit(p);
    if(near!=(m>0)){near=m>0;Look();}
    root.Cursor=m==0?(p.Y<47?Cursors.Hand:Cursors.Arrow):CursorFor(m);
   };
   root.MouseLeave+=(s,e)=>{near=hover=false;Look();};
   root.PreviewMouseLeftButtonDown+=(s,e)=>{
    if(model.Locked)return;
    var p=e.GetPosition(root);int side=Hit(p);
    if(side==0&&p.Y>=47)return;
    Begin(this,null,side,e);e.Handled=true;
   };
   root.MouseWheel+=(s,e)=>{if(capture!=null)return;offset+=(e.Delta>0?-1:1);Layout(true);e.Handled=true;};
   RefreshCommands();Layout(true);Look();
  }
  public void RefreshCommands(){
   if(title==null)return;
   UpdateTitle();var menu=new ContextMenu();AddMenu(menu,L("管理这张卡片"),()=>SelectFrame(model));
   AddMenu(menu,model.Locked?L("解锁布局"):L("锁定布局"),()=>{model.Locked=!model.Locked;SyncAll();Save();});
   AddMenu(menu,L("切换到原桌面"),ToggleDesktop);title.ContextMenu=menu;
  }
  public static Cursor CursorFor(int m){return m<=2?Cursors.SizeWE:(m==4||m==8)?Cursors.SizeNS:(m==5||m==10)?Cursors.SizeNWSE:Cursors.SizeNESW;}
  public int Hit(Point p){
   double w=root.Width,h=root.Height;
   double a=p.Y<13||p.Y>h-13?13:8,b=p.X<13||p.X>w-13?13:8;
   return (p.X<a?1:p.X>w-a?2:0)|(p.Y<b?4:p.Y>h-b?8:0);
  }
  public int Slot(Point p){
   int x=(int)Clamp(Math.Floor((p.X-model.Bounds.Left-9)/cw),0,cols-1);
   int y=(int)Clamp(Math.Floor((p.Y-model.Bounds.Top-top)/ch),0,rows-1);
   return (offset+y)*cols+x;
  }
  public void Layout(bool render,Rect? visual=null){
   Rect r=visual??model.Bounds;At(root,r.X-area.Left,r.Y-area.Top);
   root.Width=line.Width=r.Width;root.Height=line.Height=r.Height;
   light.Width=r.Width;light.Height=r.Height;light.Clip=new RectangleGeometry(new Rect(0,0,r.Width,r.Height),cfg.Round,cfg.Round);
   title.Width=Math.Min(302,r.Width);title.Height=46;
   separator.Width=r.Width-26;edgeZone.Width=r.Width+8;edgeZone.Height=r.Height+8;
   inner.Width=r.Width-18;inner.Height=r.Height-top-9;
   frost.Width=r.Width-2;frost.Height=r.Height-2;At(frost,1,1);FrostAt(lens,r,1);
   glint.Set(r,cfg.Round,capture!=null?.72:hover?.53:.38);
   if(!render)return;
   cols=Math.Max(1,Math.Min(RoundCell((r.Width+8)/pitchX),(int)(inner.Width/IconWidth)));
   rows=Math.Max(1,Math.Min(RoundCell((r.Height+8)/pitchY),(int)(inner.Height/IconHeight)));
   cw=inner.Width/cols;ch=inner.Height/rows;
   slots=ResolveSlots(members,cols);
   int more=Math.Max(0,slots.Values.DefaultIfEmpty(-1).Max()/cols+1-rows);
   offset=(int)Clamp(offset,0,more);scrollMark.Visibility=more>0?Visibility.Visible:Visibility.Hidden;
   scrollMark.Height=inner.Height*rows/(rows+more);
   At(scrollMark,r.Width-6,top+(inner.Height-scrollMark.Height)*offset/Math.Max(1,more));
   inner.Children.Clear();
   foreach(var t in members){
    int n=slots[t]-offset*cols;
    if(n<0||n>=rows*cols)continue;
    Border b;
    var box=IconBox(new Point((n%cols+.5)*cw,(n/cols+.5)*ch));
    if(!tiles.TryGetValue(t,out b))tiles[t]=b=Tile(t,this,box.Width,box.Height);
    Mount(inner,b,box.X,box.Y,box.Width,box.Height);
   }
  }
 }
}
