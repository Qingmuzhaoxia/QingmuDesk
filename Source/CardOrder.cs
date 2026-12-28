partial class Desk {
 // Only the control-centre list is rearranged. The desktop keeps the original
 // Card and FrameBox instances, including empty positions and scroll offsets.
 static void ReorderCard(int from,int to){
  if(from!=to){
   var frame=frames[from];frames.RemoveAt(from);frames.Insert(to,frame);
   cfg.Cards.RemoveAt(from);cfg.Cards.Insert(to,frame.model);
  }
  selected=to;Save();
 }
 sealed class CardStrip:WrapPanel {
  Border dragged;
  int source,slot;
  Point origin;Vector offset;
  List<int> preview;
  bool moving;
  Rect[] initial;
  public CardStrip(){
   Margin=new Thickness(0,5,0,6);Focusable=true;FocusVisualStyle=null;
   PreviewMouseMove+=(s,e)=>{
    if(dragged==null)return;
    if(e.LeftButton==MouseButtonState.Released){Finish(true);return;}
    MoveToPoint(e.GetPosition(this));e.Handled=true;
   };
   PreviewMouseLeftButtonUp+=(s,e)=>{
    if(dragged==null)return;
    var point=e.GetPosition(this);MoveToPoint(point);
    Finish(!Inside(point));e.Handled=true;
   };
   PreviewKeyDown+=(s,e)=>{if(dragged!=null&&e.Key==System.Windows.Input.Key.Escape){Finish(true);e.Handled=true;}};
   LostMouseCapture+=(s,e)=>{if(dragged!=null&&!IsMouseCaptured)Finish(true);};
  }
  public void AddChoice(Border chip){
   chip.RenderTransform=new TranslateTransform();Children.Add(chip);
   chip.PreviewMouseLeftButtonDown+=(s,e)=>{
    if(dragged!=null)return;
    Focus();
    if(CaptureMouse()){BeginChip(chip,e.GetPosition(this));e.Handled=true;}
   };
  }
  bool Inside(Point point){
   return point.X>=-6&&point.X<=ActualWidth+6&&point.Y>=-8&&point.Y<=ActualHeight+8;
  }
  Rect BoundsOf(UIElement el){
   return new Rect(el.TranslatePoint(new Point(),this),el.RenderSize);
  }
  static Rect LayoutBounds(UIElement el){
   // Offsets exclude both the previous pointer displacement and any glide.
   var v=VisualTreeHelper.GetOffset(el);
   return new Rect(new Point(v.X,v.Y),el.RenderSize);
  }
  static TranslateTransform Shift(UIElement el){return (TranslateTransform)el.RenderTransform;}
  void BeginChip(Border chip,Point at){
   dragged=chip;origin=at;source=slot=Children.IndexOf(chip);
   initial=Children.Cast<UIElement>().Select(LayoutBounds).ToArray();
   offset=at-BoundsOf(chip).TopLeft;
   preview=Enumerable.Range(0,Children.Count).ToList();
  }
  static void Slide(TranslateTransform tr,double x,double y){
   if(!Fluid){tr.X=x;tr.Y=y;return;}
   if((double)tr.GetAnimationBaseValue(TranslateTransform.XProperty)!=x)Animate(tr,TranslateTransform.XProperty,x,145);
   if((double)tr.GetAnimationBaseValue(TranslateTransform.YProperty)!=y)Animate(tr,TranslateTransform.YProperty,y,145);
  }
  void PlaceAt(int index){
   if(index==slot)return;
   preview.RemoveAt(slot);preview.Insert(index,source);slot=index;
   // Predict the WrapPanel slots from the measured widths, including margins.
   // Keep the captured strip and its children in place until mouse-up.
   double x=0,y=0,rowHeight=0;
   foreach(int i in preview){
    var el=Children[i];var size=el.DesiredSize;
    if(x>0&&x+size.Width>ActualWidth+.001){x=0;y+=rowHeight;rowHeight=0;}
    if(el!=dragged){
     var home=LayoutInformation.GetLayoutSlot((FrameworkElement)el);
     Slide(Shift(el),x-home.Left,y-home.Top);
    }
    x+=size.Width;rowHeight=Math.Max(rowHeight,size.Height);
   }
  }
  static double DistanceTo(double p,double a,double b){return Math.Max(0,Math.Max(a-p,p-b));}
  int Target(Point point){
   // Keep the existing row and index around a boundary, even on a noisy mouse.
   int nearest=slot;double bestX=double.MaxValue,bestY=double.MaxValue;
   for(int i=0;i<initial.Length;i++){
    var r=initial[i];double dx=DistanceTo(point.X,r.Left,r.Right),dy=DistanceTo(point.Y,r.Top,r.Bottom);
    if(dy<bestY||(dy==bestY&&dx<bestX)){bestX=dx;bestY=dy;nearest=i;}
   }
   if(nearest==slot)return slot;
   var current=initial[slot];
   bool sameRow=Math.Abs(current.Top-initial[nearest].Top)<1;
   if(sameRow)return DistanceTo(point.X,current.Left,current.Right)>bestX+7?nearest:slot;
   return DistanceTo(point.Y,current.Top,current.Bottom)>bestY+6?nearest:slot;
  }
  void MoveToPoint(Point point){
   if(!moving&&(point-origin).Length<5)return;
   if(!moving){
    moving=true;Panel.SetZIndex(dragged,10);Cursor=Cursors.SizeAll;
    dragged.Background=Blend("#FF347794","#FA324968",45);dragged.BorderBrush=Rim(.94);
    var tr=Shift(dragged);
    tr.BeginAnimation(TranslateTransform.XProperty,null);tr.BeginAnimation(TranslateTransform.YProperty,null);
   }
   if(Inside(point))PlaceAt(Target(point));
   var home=initial[source];var shift=Shift(dragged);
   shift.X=Clamp(point.X-offset.X,0,ActualWidth-home.Width)-home.Left;
   shift.Y=Clamp(point.Y-offset.Y,0,ActualHeight-home.Height)-home.Top;
  }
  void Finish(bool cancel){
   if(dragged==null)return;
   int to=slot;
   Point[] visible=null;
   if(moving&&Fluid){
    if(cancel)preview=Enumerable.Range(0,Children.Count).ToList();
    visible=preview.Select(i=>initial[i].TopLeft+new Vector(Shift(Children[i]).X,Shift(Children[i]).Y)).ToArray();
   }
   dragged=null;moving=false;Cursor=null;
   if(IsMouseCaptured)ReleaseMouseCapture();
   if(!ReferenceEquals(this,cardStrip)||pageIndex!=0)return;
   if(!cancel)ReorderCard(source,to);
   RenderPage();
   if(visible==null||cardStrip==null||cardStrip.Children.Count!=visible.Length)return;
   // Let any unfinished preview motion settle from its current visible position.
   cardStrip.UpdateLayout();
   for(int i=0;i<visible.Length;i++){
    var el=cardStrip.Children[i];var d=visible[i]-LayoutBounds(el).TopLeft;
    if(d.LengthSquared<.01)continue;
    var tr=Shift(el);tr.X=d.X;tr.Y=d.Y;Slide(tr,0,0);
   }
  }
  public void TestTracking(){
   manager.UpdateLayout();
   var chip=(Border)Children[0];var transform=chip.RenderTransform;
   var grab=new Vector(17,14);
   Point start=BoundsOf(chip).TopLeft+grab;
   BeginChip(chip,start);
   double edge=(initial[0].Right+initial[1].Left)*.5;
   var fixedPoint=new Point(edge+19,start.Y+2);
   for(int i=0;i<12;i++){
    MoveToPoint(fixedPoint);UpdateLayout();
    var actual=BoundsOf(chip).TopLeft+grab;
    Assert((actual-fixedPoint).Length<.1,"stationary drag jumped on frame "+i+" expected "+fixedPoint+" got "+actual);
   }
   for(int i=0;i<20;i++){
    var p=new Point(edge+(i%2==0?-1:1),start.Y);
    MoveToPoint(p);UpdateLayout();
    Assert(slot==1,"slot chatter at a one-pixel boundary");
   }
   for(int i=0;i<100;i++){
    var p=new Point(start.X+i*1.3,start.Y+Math.Sin(i*.12)*2);
    MoveToPoint(p);UpdateLayout();
    Assert(chip.RenderTransform==transform&&(BoundsOf(chip).TopLeft+grab-p).Length<.1,"pointer drift at "+i);
   }
   Finish(true);
  }
  public void TestMove(int from,int to,bool cancel){
   foreach(UIElement el in Children)el.RenderTransform=new TranslateTransform();
   UpdateLayout();var chip=(Border)Children[from];
   BeginChip(chip,BoundsOf(chip).TopLeft+new Vector(17,14));
   MoveToPoint(initial[to].TopLeft+new Vector(17,14));
   Assert(Children[from]==chip&&slot==to&&preview[to]==from,"card order preview without reparenting");
   var predicted=preview.Select(i=>{
    var tr=Shift(Children[i]);
    return initial[i].TopLeft+new Vector((double)tr.GetAnimationBaseValue(TranslateTransform.XProperty),
                                        (double)tr.GetAnimationBaseValue(TranslateTransform.YProperty));
   }).ToArray();
   Finish(cancel);manager.UpdateLayout();
   if(!cancel)for(int i=0;i<predicted.Length;i++)if(i!=to){
    var actual=LayoutBounds(cardStrip.Children[i]).TopLeft;
    Assert((actual-predicted[i]).Length<1,"preview landing "+i+" expected "+predicted[i]+" got "+actual);
   }
  }
 }
 static CardStrip cardStrip;
 static void CheckCardOrder(){
  var original=Encode().ToString();var main=frames[0];int prior=selected;
  bool smooth=cfg.Smooth;cfg.Smooth=true;cardStrip.TestTracking();
  manager.UpdateLayout();cardStrip.TestMove(0,1,true);
  Assert(original==Encode().ToString()&&frames[0]==main,"cancel card order");
  manager.UpdateLayout();cardStrip.TestMove(0,1,false);
  var restored=Decode(Encode());
  Assert(selected==1&&frames[1]==main&&cfg.Cards[1]==main.model&&restored.Cards[1].Id==main.model.Id,"saved card order");
  manager.UpdateLayout();cardStrip.TestMove(1,0,false);selected=prior;RenderPage();
  Assert(original==Encode().ToString(),"card positions and members stable");
  for(int n=2;n<8;n++){
   var extra=new Card{Name=n==2?"清暮项目":n==3?"AI":n==7?"较宽的测试分组名称":"模拟分组 "+n,Enabled=false,Bounds=Cells(0,0,2,2)};
   cfg.Cards.Add(extra);frames.Add(new FrameBox(extra));
  }
  RenderPage();manager.UpdateLayout();
  Assert(cardStrip.ActualHeight>60,"multiple rows");
  cardStrip.TestMove(0,7,false);manager.UpdateLayout();
  Assert(frames[7]==main&&cfg.Cards[7]==main.model,"move to next row");
  cardStrip.TestMove(7,0,false);
  cfg.Smooth=false;
  cardStrip.TestMove(2,0,false);cardStrip.TestMove(0,2,false);
  cardStrip.TestMove(3,7,false);cardStrip.TestMove(7,3,false);
  cfg.Smooth=smooth;
  cfg.Cards.RemoveRange(2,6);frames.RemoveRange(2,6);
  selected=prior;RenderPage();
  Assert(original==Encode().ToString(),"multirow drag restored");
 }
}
