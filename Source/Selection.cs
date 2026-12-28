partial class Desk{
 static HashSet<string> selection=new HashSet<string>();
 static void PaintSelection(Entry t){
  var b=t.tile;if(b==null)return;
  bool chosen=selection.Contains(t.key);
  b.Background=chosen?B("#627FCDFF"):b.IsMouseOver&&capture==null?B("#35FFFFFF"):Brushes.Transparent;
  b.BorderBrush=chosen?B("#B9CBF0FF"):Brushes.Transparent;
  b.BorderThickness=new Thickness(1);
 }
 static void SelectKeys(HashSet<string> next){
  var old=selection;selection=next;
  foreach(var t in items)if(old.Contains(t.key)!=next.Contains(t.key))PaintSelection(t);
 }
 static void SelectionKey(object sender,KeyEventArgs e){
  if(e.Key==System.Windows.Input.Key.F5&&capture==null){Reload(true);e.Handled=true;return;}
  if(e.Key==System.Windows.Input.Key.Escape){
   if(capture!=null)Release(true);else SelectKeys(new HashSet<string>());
  }else if(capture==null&&e.Key==System.Windows.Input.Key.A&&(Keyboard.Modifiers&ModifierKeys.Control)!=0)
   SelectKeys(new HashSet<string>(items.Where(Loose).Select(t=>t.key)));
  else return;
  e.Handled=true;
 }
 static void BlankMenu(object sender,MouseButtonEventArgs e){
  if(test||capture!=null||Target(Local(e.GetPosition(scene)))!=null)return;
  for(DependencyObject obj=e.OriginalSource as DependencyObject;obj!=null&&obj!=scene;obj=VisualTreeHelper.GetParent(obj))
   if(ContextMenuService.GetContextMenu(obj)!=null)return;
  Pt at;if(!GetCursorPos(out at))return;
  SelectKeys(new HashSet<string>());
  e.Handled=true;DesktopMenu.Show(at);
 }
 static void BlankDown(object sender,MouseButtonEventArgs e){
  var p=Local(e.GetPosition(scene));var f=Target(p);
  if(f!=null&&p.Y<f.model.Bounds.Top+FrameBox.top)return;
  Begin(f,null,0,e,true);e.Handled=true;
 }
 static IEnumerable<Entry> VisibleGroup(FrameBox f){
  if(f==null)return items.Where(Loose);
  return f.members.Where(t=>f.slots[t]/f.cols>=f.offset&&f.slots[t]/f.cols<f.offset+f.rows);
 }
 static Point LocationOf(FrameBox f,Entry t){return f==null?t.position:f.Center(f.slots[t]);}
 static void BeginSelection(Gesture g,ModifierKeys mods){
  g.previous=new HashSet<string>(selection);
  g.toggle=(mods&ModifierKeys.Control)!=0;
  g.add=g.toggle||(mods&ModifierKeys.Shift)!=0;
  var next=new HashSet<string>(g.previous);
  if(g.band){if(!g.add)next.Clear();}
  else if(g.entry!=null){
   if(!g.add&&!next.Contains(g.entry.key))next.Clear();
   next.Add(g.entry.key);
  }
  SelectKeys(next);
 }
 static void Band(Gesture g,Point p){
  Rect r=new Rect(g.start,p);
  var clip=g.frame==null?area:g.frame.model.Bounds;
  clip.Offset(-area.X,-area.Y);r.Intersect(clip);
  if(r.IsEmpty)return;
  if(g.preview==null){
   var box=g.preview=Pane(B("#367CC9FF"),5);
   box.BorderBrush=B("#DCB2E6FF");box.BorderThickness=new Thickness(1);
   box.IsHitTestVisible=false;Panel.SetZIndex(box,30);Mount(scene,box,0,0,0,0);
  }
  At(g.preview,r.X,r.Y);g.preview.Width=r.Width;g.preview.Height=r.Height;
  r.Offset(area.X,area.Y);
  var next=g.add?new HashSet<string>(g.previous):new HashSet<string>();
  foreach(var t in VisibleGroup(g.frame)){
   var center=LocationOf(g.frame,t);
   var hit=IconBox(center);hit.Inflate(-2,-2);
   if(r.IntersectsWith(hit)){
    if(!g.toggle||!next.Remove(t.key))next.Add(t.key);
   }
  }
  SelectKeys(next);
 }
 static void EndSelection(Gesture g,bool cancel){
  if(cancel&&g.previous!=null){SelectKeys(g.previous);return;}
  if(g.moved||g.entry==null||g.previous==null)return;
  if(!g.add)SelectKeys(new HashSet<string>{g.entry.key});
  else if(g.toggle&&g.previous.Contains(g.entry.key)){
   g.previous.Remove(g.entry.key);SelectKeys(g.previous);
  }
 }
}
