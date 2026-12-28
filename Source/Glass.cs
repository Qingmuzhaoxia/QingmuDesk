partial class Desk{
 static BitmapSource backdrop;
 static Brush Rim(double opacity){
  var b=new LinearGradientBrush{StartPoint=new Point(.18,0),EndPoint=new Point(.73,1),Opacity=opacity};
  b.GradientStops.Add(new GradientStop(Colors.White,0));
  b.GradientStops.Add(new GradientStop(Color.FromArgb(25,235,245,255),.27));
  b.GradientStops.Add(new GradientStop(Color.FromArgb(15,235,245,255),.62));
  b.GradientStops.Add(new GradientStop(Color.FromArgb(196,231,232,250),1));
  return b;
 }
 static Brush Smoke(double opacity){
  var b=new LinearGradientBrush{StartPoint=new Point(.1,0),EndPoint=new Point(.45,1),Opacity=opacity};
  b.GradientStops.Add(new GradientStop(Color.FromRgb(57,84,113),0));
  b.GradientStops.Add(new GradientStop(Color.FromRgb(25,46,78),.18));
  b.GradientStops.Add(new GradientStop(Color.FromRgb(14,24,51),1));
  return b;
 }
 static void LoadGlass(){
  try{
   var path=Path.Combine(Root,"Frost.png");
   if(!File.Exists(path)&&test&&File.Exists(Path.Combine(Root,"wallpaper.jpg"))){
    var src=new BitmapImage();src.BeginInit();src.UriSource=new Uri(Path.Combine(Root,"wallpaper.jpg"));src.DecodePixelWidth=480;src.CacheOption=BitmapCacheOption.OnLoad;src.EndInit();
    var v=new DrawingVisual();using(var d=v.RenderOpen()){d.DrawImage(src,new Rect(-3,-2,486,274));}
    v.Effect=new BlurEffect{Radius=9,KernelType=KernelType.Gaussian};
    var render=new RenderTargetBitmap(480,270,96,96,PixelFormats.Pbgra32);render.Render(v);
    var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(render));using(var file=File.Create(path))enc.Save(file);
   }
   if(File.Exists(path)){var img=new BitmapImage();img.BeginInit();img.UriSource=new Uri(path);img.CacheOption=BitmapCacheOption.OnLoad;img.EndInit();img.Freeze();backdrop=img;}
  }catch{}
 }
 static ImageBrush FrostLens(){
  return new ImageBrush{ImageSource=backdrop,ViewboxUnits=BrushMappingMode.RelativeToBoundingBox,Stretch=Stretch.Fill};
 }
 static void FrostAt(ImageBrush brush,Rect rect,double inset=0){
  rect.Inflate(-inset,-inset);
  double sw=SystemParameters.PrimaryScreenWidth,sh=SystemParameters.PrimaryScreenHeight;
  double ratio=Math.Max(sw/480,sh/270),w=ratio*480,h=ratio*270;
  brush.Viewbox=new Rect((rect.X+(w-sw)*.73)/w,(rect.Y+(h-sh)*.24)/h,rect.Width/w,rect.Height/h);
 }
 // The centre follows the wallpaper. Concentric, slightly magnified samples
 // at the bevel bend the background without distorting text or input bounds.
 class Bevel:FrameworkElement{
  Rect source;double curve,light;
  static readonly Brush shine=Rim(1);
  public Bevel(){IsHitTestVisible=false;}
  public void Set(Rect bounds,double corner,double amount){
   if(source==bounds&&curve==corner&&light==amount)return;
   source=bounds;curve=corner;light=amount;
   Width=bounds.Width;Height=bounds.Height;InvalidateVisual();
  }
  protected override void OnRender(DrawingContext d){
   if(Width<12||Height<12)return;
   for(int i=0;i<3;i++){
    double pad=.8+1.45*i;
    var box=new Rect(pad,pad,Width-2*pad,Height-2*pad);
    double r=Math.Max(0,curve-pad);
    if(backdrop!=null){
     var lens=FrostLens();FrostAt(lens,source,pad+(3-i)*(3-i)*(.45+light));
     lens.Opacity=(3-i)*.065*light;
     d.DrawRoundedRectangle(null,new Pen(lens,1.55),box,r,r);
    }
    d.PushOpacity(light*(i==0?.36:i==1?.095:.04));
    d.DrawRoundedRectangle(null,new Pen(shine,i==0?.9:1.55),box,r,r);
    d.Pop();
   }
  }
 }
 // Fixed-size visual. Keep the same drawing instructions through the entire
 // transition, changing geometry and brush properties without relayout.
 sealed class IslandGlass:FrameworkElement{
  public readonly RectangleGeometry outline=new RectangleGeometry();
  readonly RectangleGeometry inner=new RectangleGeometry();
  readonly RectangleGeometry[] edges=new RectangleGeometry[3],shadows=new RectangleGeometry[4];
  // A real translucent surface over the current window. No wallpaper texture here.
  readonly Brush tint=Smoke(1),rim=Rim(1);
  readonly RadialGradientBrush caustic=(RadialGradientBrush)Pool("#568AEFFF",.1,0,.73,.9);
  readonly Pen rimPen;
  readonly Pen[] edgeLight=new Pen[3];
  readonly Brush[] shadowFill=new Brush[4];
  public IslandGlass(){
   Width=Mid*2;Height=306;IsHitTestVisible=false;
   RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.Linear);
   rimPen=new Pen(rim,.7);
   for(int i=0;i<4;i++){
    shadows[i]=new RectangleGeometry();
    shadowFill[i]=new SolidColorBrush(Color.FromArgb((byte)(3+i*3),0,0,0));
    shadowFill[i].Freeze();
   }
   for(int i=0;i<3;i++){
    edges[i]=new RectangleGeometry();
    edgeLight[i]=new Pen(Rim(1),i==0?.9:1.55);
   }
  }
  static void Shape(RectangleGeometry g,Rect bounds,double radius,double inset){
   bounds.Inflate(-inset,-inset);
   g.Rect=bounds;g.RadiusX=g.RadiusY=radius-inset;
  }
  public void Update(Rect bounds,double radius,double t){
   double stretch=t*(1-t),light=.52+.32*t+1.24*stretch;
   caustic.Center=caustic.GradientOrigin=new Point(.1+.82*t,0);
   caustic.Opacity=.42+1.92*stretch;
   Shape(outline,bounds,radius,0);Shape(inner,bounds,radius,1);
   tint.Opacity=.90-.035*t-.06*stretch;rim.Opacity=.32+.14*t;
   var shadow=bounds;shadow.Offset(0,3);
   for(int i=0;i<4;i++)Shape(shadows[i],shadow,radius,-7+i*2.25);
   for(int i=0;i<3;i++){
    double pad=.8+1.45*i;
    Shape(edges[i],bounds,radius,pad);
    edgeLight[i].Brush.Opacity=light*(i==0?.36:i==1?.095:.04);
   }
  }
  protected override void OnRender(DrawingContext d){
   for(int i=0;i<4;i++)d.DrawGeometry(shadowFill[i],null,shadows[i]);
   d.DrawGeometry(tint,rimPen,outline);d.DrawGeometry(caustic,null,inner);
   for(int i=0;i<3;i++){
    d.DrawGeometry(null,edgeLight[i],edges[i]);
   }
  }
 }
 static TextBlock Digits(string s,double size){
  var t=T(s,size);t.FontFamily=new FontFamily("Cascadia Mono, Consolas, Microsoft YaHei UI");t.FontWeight=FontWeights.Medium;return t;
 }
}
