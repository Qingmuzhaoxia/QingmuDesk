partial class Desk{
 class Gesture{
  public FrameBox frame;
  public Entry entry;
  public Point start;
  public Rect before;
  public int side;
  public bool ready,moved;
  public Image ghost;
  public Border preview;
  public Rect target=Rect.Empty;
  public double frameTime;
  public int slot;public Point drop;
  public bool resize,band,add,toggle,computed,invalid;
  public HashSet<string> previous;
  public List<Entry> moving=new List<Entry>();
  public List<Border> markers=new List<Border>();
  public FrameBox destination;
  public Rect requested=Rect.Empty,visual;
  public Dictionary<FrameBox,Rect> boxes;
  public Dictionary<Entry,int> desktop,inside;
 }
 static Gesture capture;
 static FrameBox over;
 static DispatcherTimer hold;
 static Point Local(Point p){return new Point(p.X+area.Left,p.Y+area.Top);}
 static void Begin(FrameBox f,Entry t,int edge,MouseButtonEventArgs ev,bool band=false){
  if(capture!=null||!active)return;
  var g=new Gesture{frame=f,entry=t,side=edge,start=ev.GetPosition(scene),ready=t!=null||band,band=band};
  if(f!=null)g.before=f.model.Bounds;
  g.resize=t==null&&edge!=0;
  board.Focus();
  if(!board.CaptureMouse())return;capture=g;g.visual=g.before;
  BeginSelection(g,Keyboard.Modifiers);
  if(band)return;
  if(t==null){
   hold=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(235)};
   hold.Tick+=(s,e)=>{
    ((DispatcherTimer)s).Stop();
    if(capture!=g||Mouse.LeftButton!=MouseButtonState.Pressed)return;
    g.ready=true;
    Mouse.OverrideCursor=g.side==0?Cursors.SizeAll:FrameBox.CursorFor(g.side);
    Panel.SetZIndex(f.root,8);f.near=true;f.Look();

    Drag(g,Mouse.GetPosition(scene));
   };hold.Start();
  }
 }
 static void Motion(object sender,MouseEventArgs e){
  if(capture==null)return;
  if(e.LeftButton!=MouseButtonState.Pressed){Release(true);return;}
  if(capture.ready)Drag(capture,e.GetPosition(scene));
 }
 static void Hover(FrameBox f){
  if(f==over)return;var old=over;over=f;
  if(old!=null)old.Look();if(f!=null)f.Look();
 }
 static FrameBox Target(Point pt){return frames.LastOrDefault(f=>f.model.Enabled&&f.model.Bounds.Contains(pt));}
 static Point Landing(Entry item,Point pt){
  var best=PointAt(item);double d=double.MaxValue;
  bool canSwap=Loose(item);
  var taken=new HashSet<int>(items.Where(t=>t!=item&&Loose(t)).Select(t=>Index(t.position)));
  for(int i=0;i<nx*ny;i++){
   var p=Cell(i);double distance=(pt-p).LengthSquared;
   if(distance>=d||(!canSwap&&taken.Contains(i)))continue;
   var cell=Foot(p);if(!Clear(cell)||Active().Any(c=>c.Bounds.IntersectsWith(cell)))continue;
   d=distance;best=p;
  }
  return best;
 }
 static Point PointAt(Entry e){return Loose(e)?e.position:e.home;}
 static void StretchPreview(ScaleTransform scale,DependencyProperty axis,double distance,double span){
  double current=(double)scale.GetValue(axis);
  var spring=new DoubleAnimationUsingKeyFrames{FillBehavior=FillBehavior.Stop};
  double peak=1+Math.Min(.16,Math.Abs(distance)*.098/Math.Max(40,span));
  spring.KeyFrames.Add(new LinearDoubleKeyFrame(current,TimeSpan.Zero));
  spring.KeyFrames.Add(new EasingDoubleKeyFrame(peak,TimeSpan.FromMilliseconds(50),new CubicEase{EasingMode=EasingMode.EaseOut}));
  spring.KeyFrames.Add(new EasingDoubleKeyFrame(1,TimeSpan.FromMilliseconds(195),new SineEase{EasingMode=EasingMode.EaseInOut}));
  scale.BeginAnimation(axis,spring);
 }
 static Border LandingMark(bool item){
  var b=Pane(B(item?"#2371CCFF":"#07DBF4FF"),item?IconCorner:cfg.Round);
  b.BorderBrush=B(item?"#BBAFEAFF":"#92B2EDFF");b.BorderThickness=new Thickness(item?1:1.25);
  b.IsHitTestVisible=false;return b;
 }
 static void Preview(Gesture g,Rect r){
  if(g.target==r)return;
  bool first=g.preview==null;g.target=r;
  if(first){
   bool item=g.entry!=null;
   var b=g.preview=LandingMark(item);
   if(!item){b.RenderTransform=new ScaleTransform();b.RenderTransformOrigin=new Point(.5,.5);}
   var start=item?r:g.before;
   Mount(scene,b,start.Left-area.Left,start.Top-area.Top,start.Width,start.Height);
   Panel.SetZIndex(b,item?10:6);
   b.Opacity=0;Animate(b,UIElement.OpacityProperty,1,110);
  }
  var v=g.preview;
  if(g.entry==null&&!first&&Fluid&&!g.resize){
   var stretch=(ScaleTransform)v.RenderTransform;
   StretchPreview(stretch,ScaleTransform.ScaleXProperty,r.X-area.Left-Canvas.GetLeft(v),r.Width);
   StretchPreview(stretch,ScaleTransform.ScaleYProperty,r.Y-area.Top-Canvas.GetTop(v),r.Height);
  }
  Animate(v,Canvas.LeftProperty,r.X-area.Left,162);Animate(v,Canvas.TopProperty,r.Y-area.Top,162);
  if(g.entry==null){Animate(v,FrameworkElement.WidthProperty,r.Width,162);Animate(v,FrameworkElement.HeightProperty,r.Height,162);}
 }
 static void ResizeStep(object sender,EventArgs e){
  var g=capture;
  if(g==null||!g.resize||g.target.IsEmpty){CompositionTarget.Rendering-=ResizeStep;return;}
  double now=runtime.Elapsed.TotalSeconds;double k=Fluid?1-Math.Exp(-Clamp(now-g.frameTime,.004,.05)*25):1;
  g.frameTime=now;
  var r=g.visual;var t=g.target;
  double err=Math.Max((r.TopLeft-t.TopLeft).Length,(r.BottomRight-t.BottomRight).Length);
  if(err<.4||k>=1){g.visual=t;CompositionTarget.Rendering-=ResizeStep;}
  else g.visual=new Rect(r.X+(t.X-r.X)*k,r.Y+(t.Y-r.Y)*k,r.Width+(t.Width-r.Width)*k,r.Height+(t.Height-r.Height)*k);
  g.frame.Layout(true,g.visual);
 }
 static void Drag(Gesture g,Point p){
  var delta=p-g.start;if(!g.moved&&delta.Length<4)return;g.moved=true;
  if(g.band){Band(g,p);return;}
  Point pt=Local(p);
  if(g.entry!=null){
   if(g.ghost==null){
    g.moving.Add(g.entry);
    if(selection.Contains(g.entry.key))g.moving.AddRange(VisibleGroup(g.frame).Where(t=>t!=g.entry&&selection.Contains(t.key)));
    foreach(var t in g.moving)t.tile.Opacity=0;
    g.ghost=new Image{Source=g.entry.icon,Stretch=Stretch.Uniform,IsHitTestVisible=false};
    Mount(scene,g.ghost,0,0,cfg.Size,cfg.Size);Panel.SetZIndex(g.ghost,20);
   }
   At(g.ghost,p.X-cfg.Size*.5,p.Y-cfg.Size*.5);
   var dest=Target(pt);Hover(dest);
   PreviewPlan(g,dest,pt,Rect.Empty);
   return;
  }
  var r=g.before;
  if(g.resize)r=ResizeGrid(g.before,g.side,delta,g.frame.model);
  else{r.Offset(delta);r=BoxGrid(Fit(r));}
  if(!g.invalid&&g.computed&&r==g.requested)return;
  if(!g.computed)g.visual=g.before;
  PreviewPlan(g,null,pt,r);
  if(!g.computed||g.invalid)return;
  if(g.resize){
   CompositionTarget.Rendering-=ResizeStep;g.frameTime=runtime.Elapsed.TotalSeconds;
   CompositionTarget.Rendering+=ResizeStep;
  }else g.frame.root.Opacity=.94;
 }
 static void Release(bool cancel,Point? pointer=null){
  if(capture==null)return;
  var g=capture;var last=pointer??Mouse.GetPosition(scene);
  if(!cancel&&g.ready&&g.moved)Drag(g,last);
  capture=null;
  if(hold!=null)hold.Stop();CompositionTarget.Rendering-=ResizeStep;
  board.ReleaseMouseCapture();Mouse.OverrideCursor=null;
  Hover(null);
  if(g.preview!=null)scene.Children.Remove(g.preview);
  if(g.ghost!=null)scene.Children.Remove(g.ghost);
  foreach(var mark in g.markers)scene.Children.Remove(mark);
  if(!g.band&&g.entry==null){
   var f=g.frame;Panel.SetZIndex(f.root,0);f.near=false;f.root.Opacity=1;f.Look();
  }
  cancel=cancel||(!g.band&&g.moved&&(!area.Contains(Local(last))||g.invalid||!g.computed));
  EndSelection(g,cancel);
  if(g.band||!g.moved)return;
  if(!cancel)CommitPlan(g);
  SyncAll();if(!cancel)Save();
 }
}
