partial class Desk {
 static bool Fluid {get{return cfg.Smooth && (test || SystemParameters.ClientAreaAnimation);}}
 static LinearGradientBrush Blend(string first,string last,double angle=90){
  return new LinearGradientBrush((Color)ColorConverter.ConvertFromString(first),(Color)ColorConverter.ConvertFromString(last),angle);
 }
 static Brush Pool(string hue,double x,double y,double rx,double ry){
  var color=(Color)ColorConverter.ConvertFromString(hue);var b=new RadialGradientBrush(color,Color.FromArgb(0,color.R,color.G,color.B));
  b.Center=b.GradientOrigin=new Point(x,y);b.RadiusX=rx;b.RadiusY=ry;return b;
 }
 // A folded sheet of glass. The reflection is drawn separately from the tint.
 sealed class Coast:FrameworkElement{
  readonly bool splash;
  public Coast(bool full){splash=full;IsHitTestVisible=false;ClipToBounds=true;}
  static void Fold(DrawingContext d,string curve,string color,string edge,double width){
   var path=Geometry.Parse(curve+" L 1000,750 L -30,750 Z");
   d.DrawGeometry(Blend(color,"#001A355F",86),null,path);
   var line=Geometry.Parse(curve);
   var brush=Blend(edge,"#0DA3DDFF",15);
   d.PushOpacity(.08);d.DrawGeometry(null,new Pen(brush,8),line);d.Pop();
   d.DrawGeometry(null,new Pen(brush,width),line);
  }
  protected override void OnRender(DrawingContext d){
   d.PushTransform(new ScaleTransform(ActualWidth/960,ActualHeight/680));
   var r=new Rect(0,0,960,680);
   d.DrawRectangle(Blend("#101D37","#091426",56),null,r);
   d.DrawRectangle(Pool("#DE494B97",.97,.05,.52,.69),null,r);
   d.DrawRectangle(Pool("#CB147D9F",.02,.79,.52,.61),null,r);
   d.DrawRectangle(Pool("#AC225883",.3,-.1,.48,.55),null,r);
   if(!splash){
    d.PushTransform(new RotateTransform(180,480,340));
    Fold(d,"M -30,525 C 139,509 103,637 337,687 S 793,715 1000,701","#3273BFFF","#6EF2FFFF",1.1);
    Fold(d,"M -30,545 C 161,471 140,698 523,709 S 871,711 1000,710","#366A67CE","#9882D3FF",1.2);
    d.Pop();
   }else d.DrawRectangle(Pool("#604B9FD1",.5,.44,.42,.55),null,r);
   if(!splash)d.PushTransform(new TranslateTransform(0,36));
   Fold(d,"M -30,502 C 122,428 166,618 371,600 S 717,385 1000,511","#488584EF","#A4BCE1FF",1);
   Fold(d,"M -30,452 C 133,528 147,622 356,619 S 688,430 1000,567","#91446BB5","#C5B5DFFF",1.25);
   Fold(d,"M -30,581 C 113,552 134,490 258,528 C 477,598 588,738 1000,468","#7149C6DA","#D0BAFFFF",1.2);
   Fold(d,"M -30,537 C 116,448 247,593 382,633 S 741,656 1000,520","#95152C52","#CB8FF1FF",1.45);
   Fold(d,"M -30,590 C 143,435 286,627 461,663 S 793,601 1000,588","#8B123758","#86A4C9F4",.85);
   if(!splash)d.Pop();
   if(!splash){
    d.DrawRectangle(Pool("#9211223C",.61,.8,.53,.17),null,r);
   }
   d.Pop();
  }
 }
 static Border Lens(UIElement child,double radius,bool lit=false){
  var b=new Border{Child=child,CornerRadius=new CornerRadius(radius),BorderThickness=new Thickness(1),
   BorderBrush=Rim(lit?.66:.35),Background=lit?Blend("#753FA1C4","#573973BC",35):Blend("#9D334969","#B3172942",72)};
  return b;
 }
 // One independent, non-interactive light per window surface. It never
 // participates in layout or moves when a child control loses hover.
 sealed class PointerLight:Canvas {
  readonly TranslateTransform offset=new TranslateTransform();
  readonly FrameworkElement owner;
  readonly double radius;
  bool lit;
  public PointerLight(FrameworkElement surface,double size,string color){
   owner=surface;radius=size;IsHitTestVisible=false;Opacity=0;
   var brush=(RadialGradientBrush)Pool(color,.5,.5,.5,.5);
   var mid=brush.GradientStops[0].Color;mid.A=(byte)(mid.A*.44);
   brush.GradientStops.Add(new GradientStop(mid,.46));brush.Freeze();
   var glow=new Ellipse{Width=2*size,Height=2*size,Fill=brush,RenderTransform=offset};
   Children.Add(glow);
   surface.AddHandler(Mouse.PreviewMouseMoveEvent,new MouseEventHandler(Follow),true);
   surface.MouseEnter+=Follow;
   surface.MouseLeave+=(s,e)=>FadeOut();
   surface.IsVisibleChanged+=(s,e)=>{if(!surface.IsVisible)Reset();};
  }
  void Follow(object sender,MouseEventArgs e){MoveTo(e.GetPosition(owner));}
  public Point Center{get{return new Point(offset.X+radius,offset.Y+radius);}}
  public bool Lit{get{return lit;}}
  public void MoveTo(Point p){
   if(!Fluid){if(lit||Opacity>0)Reset();return;}
   if(!(p.X>=0&&p.Y>=0&&p.X<=owner.ActualWidth&&p.Y<=owner.ActualHeight)){
    FadeOut();return;
   }
   offset.X=p.X-radius;offset.Y=p.Y-radius;
   if(!lit){lit=true;Animate(this,OpacityProperty,1,105);}
  }
  public void FadeOut(){
   if(!lit)return;
   lit=false;Animate(this,OpacityProperty,0,220);
  }
  public void Reset(){lit=false;BeginAnimation(OpacityProperty,null);Opacity=0;}
 }
 static PointerLight windowLight,islandLight;
 static void UpdateLightSetting(bool value){
  cfg.Smooth=value;
  if(!Fluid){
   windowLight.Reset();islandLight.Reset();
   foreach(var f in frames)if(f.light!=null)f.light.Reset();
  }else if(shell.IsMouseOver)windowLight.MoveTo(Mouse.GetPosition(shell));
 }
 // WindowChrome sends non-client movement over draggable caption areas.
 // Observe only this window's messages; no desktop polling or mouse hook.
 [StructLayout(LayoutKind.Sequential)]
 struct LeaveRequest {public int size,flags;public IntPtr hwnd;public int hover;}
 [DllImport("user32.dll")] static extern bool TrackMouseEvent(ref LeaveRequest info);
 static IntPtr CaptionLight(IntPtr hwnd,int message,IntPtr w,IntPtr l,ref bool handled){
  if(message==0xA0 && manager.IsVisible && Fluid){
   var data=l.ToInt64();
   windowLight.MoveTo(shell.PointFromScreen(new Point((short)data,(short)(data>>16))));
   var req=new LeaveRequest{size=Marshal.SizeOf(typeof(LeaveRequest)),hwnd=hwnd,flags=0x12};
   TrackMouseEvent(ref req);
  }else if(message==0x2A2 && !shell.IsMouseOver)windowLight.FadeOut();
  return IntPtr.Zero;
 }
 static void InstallLight(){
  shell.Background=Brushes.Transparent;
  windowLight=new PointerLight(shell,295,"#3185E3FF");
  shell.Children.Add(windowLight);
  manager.SourceInitialized+=(s,e)=>HwndSource.FromHwnd(new WindowInteropHelper(manager).Handle).AddHook(CaptionLight);
  manager.StateChanged+=(s,e)=>{if(manager.WindowState==WindowState.Minimized)windowLight.Reset();};
 }
 static void CheckLight(){
  var spot=new Point(445,307);
  var before=shell.InputHitTest(spot);
  windowLight.MoveTo(spot);
  Assert(windowLight.Lit&&windowLight.Center==spot&&!windowLight.IsHitTestVisible&&shell.InputHitTest(spot)==before,"light input");
  windowLight.BeginAnimation(UIElement.OpacityProperty,null);
  Paint(manager,"light-card");
  var gap=new Point(222,307);
  windowLight.MoveTo(gap);Paint(manager,"light-gap");
  Assert(windowLight.Center==gap&&windowLight.Opacity==1,"light across card boundary");
  var side=new Point(98,305);windowLight.MoveTo(side);Paint(manager,"light-side");
  Assert(windowLight.Center==side&&windowLight.Opacity==1,"light over navigation");
  RenderPage();Assert(windowLight.Center==side&&windowLight.Lit,"light survives refresh");
  windowLight.MoveTo(new Point(-1,305));
  Assert(!windowLight.Lit&&windowLight.Center==side,"fade at last valid position");
  windowLight.MoveTo(spot);
  Assert(windowLight.Lit&&windowLight.Center==spot,"reverse fade");
  UpdateLightSetting(false);
  Assert(!windowLight.Lit&&windowLight.Opacity==0,"light disabled");
  cfg.Smooth=true;
  Assert(!islandLight.IsHitTestVisible&&frames[0].light.Clip!=null,"other glass surfaces");
 }
 static void Press(FrameworkElement b){
  var tr=new ScaleTransform();b.RenderTransformOrigin=new Point(.5,.5);b.RenderTransform=tr;
  Action<bool> pulse=down=>{
   if(!Fluid){tr.ScaleX=tr.ScaleY=1;return;}
   Animate(tr,ScaleTransform.ScaleXProperty,down?.957:1,down?90:245);
   Animate(tr,ScaleTransform.ScaleYProperty,down?.902:1,down?90:295);
  };
  b.PreviewMouseLeftButtonDown+=(s,e)=>pulse(true);
  b.LostMouseCapture+=(s,e)=>pulse(false);
  b.MouseLeave+=(s,e)=>pulse(false);
 }
 static Border tidePill;
 static TranslateTransform tideOffset;
 static ScaleTransform tideScale;
 static ScrollViewer managerScroll;
 static int previousTab=-1;
 static void SelectPill(int tab){
  double y=tab*54+3;
  if(test||!Fluid||previousTab<0||!manager.IsVisible){
   tideOffset.BeginAnimation(TranslateTransform.YProperty,null);tideOffset.Y=y;return;
  }
  if(previousTab==tab)return;
  double gap=Math.Abs(tideOffset.Y-y);
  Animate(tideOffset,TranslateTransform.YProperty,y,330);
  Squish(tideScale,ScaleTransform.ScaleYProperty,1+Math.Min(.61,gap*.006),340);
  Squish(tideScale,ScaleTransform.ScaleXProperty,.94,310);
  var shift=new TranslateTransform(0,tab>previousTab?11:-11);
  content.RenderTransform=shift;Animate(shift,TranslateTransform.YProperty,0,265);
  content.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.48,1,TimeSpan.FromMilliseconds(230)));
 }
 static void Squish(ScaleTransform tr,DependencyProperty dp,double peak,int ms){
  var a=new DoubleAnimationUsingKeyFrames{FillBehavior=FillBehavior.Stop};
  a.KeyFrames.Add(new LinearDoubleKeyFrame((double)tr.GetValue(dp),KeyTime.FromPercent(0)));
  a.KeyFrames.Add(new EasingDoubleKeyFrame(peak,KeyTime.FromPercent(.33),new SineEase{EasingMode=EasingMode.EaseInOut}));
  a.KeyFrames.Add(new EasingDoubleKeyFrame(1,KeyTime.FromPercent(1),new CubicEase{EasingMode=EasingMode.EaseOut}));
  a.Duration=TimeSpan.FromMilliseconds(ms);tr.BeginAnimation(dp,a);
 }
 // See BRANDING.md for the optional studio artwork.
 static readonly bool HasBranding=typeof(Desk).Assembly.GetManifestResourceInfo("Signature.txt")!=null;
 static BitmapSource appMark;
 static BitmapSource MarkImage(){
  if(appMark==null){
   if(!HasBranding){
    var image=new DrawingVisual();
    using(var d=image.RenderOpen()){
     d.DrawRoundedRectangle(B("#24558A"),null,new Rect(8,8,240,240),36,36);
     d.DrawRoundedRectangle(B("#CBFAFF"),null,new Rect(46,54,164,24),8,8);
     d.DrawRoundedRectangle(B("#83DBFB"),null,new Rect(46,96,68,106),8,8);
     d.DrawRoundedRectangle(B("#CBFAFF"),null,new Rect(130,96,80,106),8,8);
    }
    var neutral=new RenderTargetBitmap(256,256,96,96,PixelFormats.Pbgra32);
    neutral.Render(image);neutral.Freeze();return appMark=neutral;
   }
   using(var data=typeof(Desk).Assembly.GetManifestResourceStream("QingmuDesk.ico")){
    var dec=new IconBitmapDecoder(data,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
    appMark=dec.Frames.OrderByDescending(f=>f.PixelWidth).First();appMark.Freeze();
   }
  }
  return appMark;
 }
 static Image Badge(double size){
  var im=new Image{Width=size,Height=size,Source=MarkImage()};
  RenderOptions.SetBitmapScalingMode(im,BitmapScalingMode.HighQuality);return im;
 }
 // Travel at uniform arc length along the supplied path.
 sealed class Signature:FrameworkElement{
  static Point[] ReadRoute(){
   using(var reader=new StreamReader(typeof(Desk).Assembly.GetManifestResourceStream("Signature.txt"))){
    var points=PointCollection.Parse(reader.ReadToEnd()).ToArray();
    if(points.Length<2)throw new InvalidDataException("Invalid signature");
    return points;
   }
  }
  static readonly Point[] route=ReadRoute();
  static readonly double distance=Enumerable.Range(1,route.Length-1).Sum(i=>(route[i]-route[i-1]).Length);
  public double progress;
  public Signature(){Width=208;Height=208;IsHitTestVisible=false;}
  protected override void OnRender(DrawingContext d){
   if(progress<=0)return;
   d.PushTransform(new TranslateTransform(104,104));
   var geo=new StreamGeometry();Point tip=route[0];
   using(var pen=geo.Open()){
    pen.BeginFigure(tip,false,false);double rest=distance*progress;
    for(int i=1;i<route.Length&&rest>0;i++){
     Vector v=route[i]-route[i-1];
     tip=route[i-1]+v*Math.Min(1,rest/v.Length);
     pen.LineTo(tip,true,false);rest-=v.Length;
    }
   }
   for(int n=0;n<5;n++)d.DrawGeometry(null,new Pen(B("#0A41AFFF"),10+3.8*n){LineJoin=PenLineJoin.Round},geo);
   d.DrawGeometry(null,new Pen(Blend("#90E7FF","#409AFF",68),9.6){LineJoin=PenLineJoin.Miter},geo);
   if(progress<1){
    d.DrawEllipse(Pool("#EA98F5FF",.5,.5,.5,.5),null,tip,19,19);
    d.DrawEllipse(Brushes.White,null,tip,4.5,4.5);
   }
   d.Pop();
  }
 }
 static Grid shell,opening;
 static Signature signature;
 static Viewbox brandBadge;
 static Stopwatch introWatch;
 static bool launched,motionTest;
 static Grid splashArt;
 static void IntroFrame(double sec){
  double t=Ease((sec-1.37)/.64);
  var end=brandBadge.TranslatePoint(new Point(brandBadge.ActualWidth/2,brandBadge.ActualHeight/2),shell);
  var v=new Vector(end.X-shell.ActualWidth/2,end.Y-shell.ActualHeight/2);
  signature.progress=Clamp((sec-.055)/1.215,0,1);signature.InvalidateVisual();
  double scale=Lerp(1,brandBadge.ActualWidth/signature.Width,t);
  splashArt.RenderTransform=new MatrixTransform(scale,0,0,scale,v.X*t,v.Y*t);
  opening.Children[0].Opacity=1-Ease((sec-1.48)/.48);
 }
 static void PlayOpening(){
  if(!HasBranding)return;
  if(opening!=null)EndOpening();
  opening=new Grid{ClipToBounds=true,Background=Brushes.Transparent};
  opening.Children.Add(new Coast(true));
  signature=new Signature();
  splashArt=new Grid{RenderTransformOrigin=new Point(.5,.5)};
  splashArt.Children.Add(signature);
  opening.Children.Add(splashArt);shell.Children.Add(opening);
  brandBadge.Opacity=0;
  opening.MouseDown+=(s,e)=>{e.Handled=true;EndOpening();};
  manager.PreviewKeyDown+=SkipKey;manager.UpdateLayout();
  IntroFrame(0);
  if(!test||motionTest){introWatch=new Stopwatch();CompositionTarget.Rendering+=PlayTick;}
 }
 static void SkipKey(object sender,KeyEventArgs e){
  if(e.Key==System.Windows.Input.Key.Enter||e.Key==System.Windows.Input.Key.Escape||e.Key==System.Windows.Input.Key.Space){e.Handled=true;EndOpening();}
 }
 static void PlayTick(object sender,EventArgs args){
  if(!introWatch.IsRunning)introWatch.Start();double sec=introWatch.Elapsed.TotalSeconds;
  if(sec>=2.02||!manager.IsVisible||!Fluid)EndOpening();else IntroFrame(sec);
 }
 static void EndOpening(){
  if(opening==null)return;
  CompositionTarget.Rendering-=PlayTick;manager.PreviewKeyDown-=SkipKey;
  shell.Children.Remove(opening);brandBadge.Opacity=1;
  opening=null;signature=null;splashArt=null;introWatch=null;
 }
}
