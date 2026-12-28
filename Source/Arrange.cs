partial class Desk{
 static int Columns(Card c){return Math.Max(1,RoundCell((c.Bounds.Width+8)/pitchX));}
 static int FirstOpen(IEnumerable<int> slots){
  var busy=new HashSet<int>(slots);int i=0;while(busy.Contains(i))i++;return i;
 }
 static Dictionary<Entry,int> ResolveSlots(List<Entry> members,int width){
  var result=new Dictionary<Entry,int>();var busy=new HashSet<int>();
  // Keep valid coordinates first. Narrowing a card only moves overflow.
  foreach(var t in members){
   if(t.lane<1||t.rank<0||t.rank>100000||t.rank%t.lane>=width)continue;
   int k=t.rank/t.lane*width+t.rank%t.lane;
   if(busy.Add(k))result[t]=k;
  }
  int free=0;
  foreach(var t in members)if(!result.ContainsKey(t)){
   while(busy.Contains(free))free++;
   result[t]=free++;
  }
  return result;
 }
 static void StoreSlots(Card c,int width,Dictionary<Entry,int> slots){
  foreach(var pair in slots){
   pair.Key.group=c.Id;pair.Key.rank=pair.Value;pair.Key.lane=width;
  }
 }
 static Dictionary<FrameBox,Rect> PlanBoxes(Gesture g,Rect requested){
  var boxes=frames.Where(f=>f.model.Enabled).ToDictionary(f=>f,f=>f.model.Bounds);
  if(g.entry!=null)return boxes;
  var self=g.frame;
  var blocked=boxes.Keys.Where(f=>f!=self&&requested.IntersectsWith(boxes[f])).ToList();
  if(!Clear(requested)||blocked.Any(f=>f.model.Locked)){
   var safe=NearestBox(requested,self.model);
   boxes[self]=safe.IsEmpty?g.before:safe;return boxes;
  }
  boxes[self]=requested;
  foreach(var f in blocked)boxes.Remove(f);
  foreach(var f in blocked.OrderByDescending(b=>b.model.Bounds.Width*b.model.Bounds.Height)){
   var original=f.model.Bounds;
   int w=Columns(f.model),h=RoundCell((original.Height+8)/pitchY);
   double best=double.MaxValue;Rect target=Rect.Empty;
   for(int x=0;x<=nx-w;x++)for(int y=0;y<=ny-h;y++){
    var candidate=Cells(x,y,w,h);
    double distance=(candidate.TopLeft-original.TopLeft).LengthSquared;
    if(distance<best&&Clear(candidate)&&!boxes.Values.Any(b=>b.IntersectsWith(candidate))){
     best=distance;target=candidate;
    }
   }
   if(target.IsEmpty){
    var safe=NearestBox(requested,self.model);
    return frames.Where(b=>b.model.Enabled).ToDictionary(b=>b,b=>b==self&&!safe.IsEmpty?safe:b.model.Bounds);
   }
   boxes[f]=target;
  }
  return boxes;
 }
 static int NearestSlot(HashSet<int> free,Func<int,Point> center,Point pt){
  int at=-1;double best=double.MaxValue;
  foreach(int k in free){
   double score=(center(k)-pt).LengthSquared;
   if(score<best||(score==best&&k<at)){best=score;at=k;}
  }
  return at;
 }
 static Dictionary<Entry,int> Arrange(IEnumerable<Entry> residents,List<Entry> carried,
       HashSet<int> free,Func<Entry,int> oldSlot,Func<int,Point> center,Point pointer,FrameBox from,FrameBox to){
  var result=new Dictionary<Entry,int>();
  var fixedItems=residents.Where(t=>!carried.Contains(t)).ToList();
  if(free.Count<fixedItems.Count+carried.Count)return null;
  if(carried.Count!=0){
   var lead=carried[0];
   int anchor=NearestSlot(free,center,pointer);var start=LocationOf(from,lead);
   double sx=from==null?pitchX:from.cw,sy=from==null?pitchY:from.ch;
   double dx=to==null?pitchX:to.cw,dy=to==null?pitchY:to.ch;
   // Preserve relative distances in grid units, even across grids.
   var wanted=new Dictionary<Entry,Point>();
   foreach(var t in carried){
    var v=LocationOf(from,t)-start;
    wanted[t]=center(anchor)+new Vector(Math.Round(v.X/sx)*dx,Math.Round(v.Y/sy)*dy);
   }
   foreach(var t in carried){
    int at=NearestSlot(free,center,wanted[t]);
    if((center(at)-wanted[t]).LengthSquared<.01){free.Remove(at);result[t]=at;}
   }
   foreach(var t in carried)if(!result.ContainsKey(t)){
    int at=NearestSlot(free,center,wanted[t]);free.Remove(at);result[t]=at;
   }
  }
  // Anchor unaffected neighbors before looking for vacancies for displaced ones.
  foreach(var t in fixedItems)if(free.Remove(oldSlot(t)))result[t]=oldSlot(t);
  foreach(var t in fixedItems)if(!result.ContainsKey(t)){
   int at=NearestSlot(free,center,center(oldSlot(t)));free.Remove(at);result[t]=at;
  }
  return result;
 }
 static void Shift(FrameworkElement el,Vector distance){
  var tr=el.RenderTransform as TranslateTransform;
  if(tr==null){
   if(distance.LengthSquared<.01)return;
   el.RenderTransform=tr=new TranslateTransform();
  }
  if((double)tr.GetAnimationBaseValue(TranslateTransform.XProperty)!=distance.X)Animate(tr,TranslateTransform.XProperty,distance.X,155);
  if((double)tr.GetAnimationBaseValue(TranslateTransform.YProperty)!=distance.Y)Animate(tr,TranslateTransform.YProperty,distance.Y,155);
 }
 static void PreviewPlan(Gesture g,FrameBox dest,Point pt,Rect requested){
  int slot=dest==null?-1:dest.Slot(pt);
  if(!g.invalid&&g.computed&&g.destination==dest&&g.slot==slot&&g.requested==requested&&(g.entry==null||dest!=null))return;
  var boxes=PlanBoxes(g,requested);
  var free=new HashSet<int>(Enumerable.Range(0,nx*ny).Where(k=>Clear(Foot(Cell(k)))&&!boxes.Values.Any(b=>b.IntersectsWith(Foot(Cell(k))))));
  if(g.entry!=null&&dest==null&&free.Count>0){
   slot=NearestSlot(free,Cell,pt);
   if(!g.invalid&&g.computed&&g.destination==null&&g.slot==slot)return;
  }
  var onDesk=items.Where(t=>Loose(t)&&!g.moving.Contains(t));
  var desk=Arrange(onDesk,dest==null?g.moving:new List<Entry>(),free,t=>Index(t.position),Cell,pt,g.frame,null);
  if(desk==null){
   g.invalid=true;Mouse.OverrideCursor=Cursors.No;
   if(g.preview!=null)g.preview.Visibility=Visibility.Hidden;
   foreach(var mark in g.markers)mark.Visibility=Visibility.Hidden;
   return;
  }
  if(g.preview!=null)g.preview.Visibility=Visibility.Visible;
  g.invalid=false;Mouse.OverrideCursor=g.entry!=null?Cursors.Arrow:g.resize?FrameBox.CursorFor(g.side):Cursors.SizeAll;
  g.computed=true;g.boxes=boxes;g.desktop=desk;g.slot=slot;g.requested=requested;
  g.destination=dest;g.inside=null;
  if(dest!=null){
   int count=Math.Max((dest.rows+dest.offset)*dest.cols,dest.slots.Values.DefaultIfEmpty(-1).Max()+1);
   int need=dest.members.Except(g.moving).Count()+g.moving.Count;
   count=Math.Max(count,need);
   g.inside=Arrange(dest.members,g.moving,new HashSet<int>(Enumerable.Range(0,count)),
    t=>dest.slots[t],dest.Center,dest.Center(slot),g.frame,dest);
  }
  foreach(var pair in desk)if(!g.moving.Contains(pair.Key))Shift(pair.Key.tile,Cell(pair.Value)-pair.Key.position);
  foreach(var pair in boxes){
   var f=pair.Key;
   if(g.resize&&f==g.frame)continue;
   var delta=pair.Value.TopLeft-f.model.Bounds.TopLeft;
   Shift(f.root,delta);FrostAt(f.lens,pair.Value,1);
   if(g.entry==null)continue;
   foreach(var t in VisibleGroup(f))if(!g.moving.Contains(t)){
    int next=f==dest?g.inside[t]:f.slots[t];
    Shift(t.tile,f.Center(next)-f.Center(f.slots[t]));
   }
  }
  foreach(var old in g.markers)scene.Children.Remove(old);g.markers.Clear();
  if(g.entry==null){Preview(g,boxes[g.frame]);return;}
  foreach(var t in g.moving){
   var center=dest==null?Cell(desk[t]):dest.Center(g.inside[t]);
   var r=IconBox(center);
   if(t==g.entry){g.drop=center;Preview(g,r);}
   else if(dest==null||dest.model.Bounds.Contains(center)){
    var mark=LandingMark(true);Mount(scene,mark,r.X-area.X,r.Y-area.Y,r.Width,r.Height);
    Panel.SetZIndex(mark,10);g.markers.Add(mark);
   }
  }
 }
 static void CommitPlan(Gesture g){
  foreach(var pair in g.boxes)pair.Key.model.Bounds=pair.Value;
  foreach(var pair in g.desktop){
   pair.Key.home=Cell(pair.Value);
   if(g.moving.Contains(pair.Key)){pair.Key.group="";pair.Key.lane=0;}
  }
  if(g.destination!=null)StoreSlots(g.destination.model,g.destination.cols,g.inside);
  if(g.entry!=null)SelectKeys(new HashSet<string>(g.moving.Select(t=>t.key)));
 }
}
