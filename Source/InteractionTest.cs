partial class Desk{
 static Point InScene(Point p){return new Point(p.X-area.X,p.Y-area.Y);}
 static Gesture StartTestDrag(FrameBox f,Entry t){
  var g=capture=new Gesture{frame=f,entry=t,start=InScene(LocationOf(f,t)),ready=true};
  BeginSelection(g,ModifierKeys.None);return g;
 }
 static void CheckRefresh(){
  var saved=inventory;var first=scene.Children[0];var layout=Encode().ToString();
  readOK=false;
  Assert(!ReadyForUpdate(true,0)&&active&&retryAt>0&&retryGrid,"retain on failed read");
  inventory=saved.Skip(1).ToList();readOK=true;
  Assert(!ReadyForUpdate(false,200)&&!ReadyForUpdate(false,480),"reject transient removals");
  inventory=saved;
  Assert(ReadyForUpdate(true,700)&&retryAt==0&&pendingKeys==null,"stable snapshot recovers");
  Assert(active&&scene.Children[0]==first&&Encode().ToString()==layout,"no flicker or layout write");
  inventory=saved.Skip(1).ToList();
  Assert(!ReadyForUpdate(false,1200)&&ReadyForUpdate(false,1720),"confirm actual deletion");
  inventory=saved;ResetRetry();
 }
 static void CheckIconSize(Border tile,string where){
  Assert(tile!=null&&tile.Width==cfg.Pitch-14&&tile.Height==cfg.Size+22&&tile.CornerRadius==new CornerRadius(IconCorner)
   &&tile.BorderThickness==new Thickness(1)&&tile.RenderTransform.Value.M11==1&&tile.RenderTransform.Value.M22==1,where);
 }
 static void CheckIconPreview(Gesture g){
  CheckIconSize(g.entry.tile,"selected footprint");
  CheckIconSize(g.preview,"preview footprint");
  Assert(g.target==IconBox(g.drop)&&!(g.preview.RenderTransform is ScaleTransform),"no icon stretching or label offset");
  foreach(var marker in g.markers)CheckIconSize(marker,"multiselect footprint");
 }
 static void CheckIconLanding(Entry item,Rect target){
  board.UpdateLayout();CheckIconSize(item.tile,"released footprint");
  var p=Local(item.tile.TranslatePoint(new Point(),scene));
  Assert((p-target.TopLeft).Length<=1.5&&Math.Abs(item.tile.ActualWidth-target.Width)<1
   &&Math.Abs(item.tile.ActualHeight-target.Height)<1,"preview matches rendered tile");
 }
 static void CheckArrange(){
  CheckRefresh();
  var f=frames[0];var neighbor=frames[1];
  var original=items.ToDictionary(t=>t,t=>t.home);
  var snapshot=Encode();var oldInventory=inventory;
  Assert(IslandKeepClear().Height==40&&IslandKeepClear().Width==goalWidth&&
    Clear(Foot(Cell(nx/2*ny+1)))&&!Clear(Foot(Cell(nx/2*ny))),"only folded island reserved");
  var left=items.First(t=>Loose(t)&&items.Any(o=>Loose(o)&&o.position==t.position+new Vector(pitchX,0)));
  var right=items.First(t=>Loose(t)&&t.position==left.position+new Vector(pitchX,0));
  var g=capture=new Gesture{band=true,ready=true,start=InScene(right.position)+new Vector(6,6)};
  BeginSelection(g,ModifierKeys.None);var end=InScene(left.position)-new Vector(6,6);
  Drag(g,end);Assert(g.preview!=null&&selection.SetEquals(new[]{left.key,right.key}),"reverse marquee");
  Release(false,end);
  g=StartTestDrag(null,left);
  var spot=InScene(Cell((nx-4)*ny+ny-2));Drag(g,spot);
  Assert(g.moving.Count==2&&g.preview.Child==null&&g.markers.Count==1&&g.desktop[right]==g.desktop[left]+ny,"group preview");
  CheckIconPreview(g);Release(false,spot);CheckIconLanding(left,g.target);
  Assert(g.desktop.All(kv=>kv.Key.position==Cell(kv.Value)),"group result");
  g=capture=new Gesture{entry=left,ready=true};
  BeginSelection(g,ModifierKeys.Control);Release(false,spot);
  Assert(selection.SetEquals(new[]{right.key}),"ctrl toggle");
  SelectKeys(new HashSet<string>());
  g=StartTestDrag(null,right);var point=InScene(left.position);Drag(g,point);
  Assert(g.desktop[left]!=Index(left.position)&&left.tile.RenderTransform is TranslateTransform,"resident moves before drop");
  Release(true);
  Assert(left.position==Local(point)&&right.position==Local(spot)+new Vector(pitchX,0),"cancel rollback");
  var cardBefore=f.model.Bounds;var neighborBefore=neighbor.model.Bounds;
  g=capture=new Gesture{frame=f,before=cardBefore,ready=true};
  var delta=neighborBefore.TopLeft-cardBefore.TopLeft;
  var dest=new Point(delta.X,delta.Y);
  Drag(g,dest);
  Assert(g.boxes[f]==neighborBefore&&g.boxes[neighbor]!=neighborBefore&&neighbor.model.Bounds==neighborBefore,"card avoids before commit");
  Release(false,dest);
  Assert(g.boxes.All(kv=>kv.Key.model.Bounds==kv.Value)&&g.desktop.All(kv=>kv.Key.position==Cell(kv.Value)),"card plan committed");
  f.model.Bounds=cardBefore;neighbor.model.Bounds=neighborBefore;neighbor.model.Locked=true;SyncAll();
  g=capture=new Gesture{frame=f,before=cardBefore,ready=true};
  Drag(g,dest);Assert(g.boxes[neighbor]==neighborBefore&&!g.target.IntersectsWith(neighborBefore),"locked card stays put");
  Release(true);neighbor.model.Locked=false;
  var first=f.members[0];var last=f.members[11];
  g=StartTestDrag(f,first);point=InScene(f.Center(11));Drag(g,point);
  CheckIconPreview(g);
  Drag(g,InScene(f.Center(3)));CheckIconPreview(g);Drag(g,point);CheckIconPreview(g);
  Assert(g.inside[first]==11&&g.inside[last]==0&&f.slots[first]==0,"full card swap preview");Release(true);
  g=StartTestDrag(f,last);Drag(g,InScene(f.Center(0)));CheckIconPreview(g);
  Drag(g,spot);CheckIconPreview(g);Release(false,spot);CheckIconLanding(last,g.target);
  g=StartTestDrag(f,first);Drag(g,point);CheckIconPreview(g);Release(false,point);CheckIconLanding(first,g.target);
  board.UpdateLayout();Snapshot(f.root,"selected-icon");
  Assert(f.slots[first]==11&&!f.slots.ContainsValue(0)&&f.slots.Count==11,"free slot with gap");
  var encoded=Encode();positions=encoded.Root.Elements("Item").ToDictionary(x=>(string)x.Attribute("key"));
  inventory=items.Select(t=>new Entry{key=t.key,native=t.native,icon=t.icon,path=t.path,label=t.label}).ToList();
  items=new List<Entry>();Adopt();SyncAll();
  Assert(f.slots[items.First(t=>t.key==first.key)]==11&&!f.slots.ContainsValue(0),"gap survives reload");
  g=StartTestDrag(null,items.First(t=>t.key==last.key));point=InScene(f.Center(0));Drag(g,point);CheckIconPreview(g);Release(false,point);CheckIconLanding(g.entry,g.target);
  Assert(f.slots.Count==12&&f.slots[items.First(t=>t.key==last.key)]==0,"back into gap");
  foreach(var el in snapshot.Root.Elements("Item")){
   el.SetAttributeValue("cols",null);
   if((string)el.Attribute("card")==f.model.Id)el.SetAttributeValue("n",5*(int)el.Attribute("n")+7);
  }
  positions=snapshot.Root.Elements("Item").ToDictionary(x=>(string)x.Attribute("key"));
  inventory=oldInventory;items=new List<Entry>();Adopt();SelectKeys(new HashSet<string>());SyncAll();
  Assert(f.members[0]==first&&f.members[11]==last&&f.slots[first]==0&&f.slots[last]==11&&
   items.All(t=>original[t]==t.home),"legacy rank migration");
  positions.Clear();
 }
 static void CheckTray(){
  manager.Opacity=0;manager.ShowInTaskbar=false;manager.ShowActivated=true;
  manager.WindowState=WindowState.Maximized;manager.UpdateLayout();
  Assert(cfg.Maximized&&Decode(Encode()).Maximized,"persist maximized state");
  manager.Close();TrayClick(Forms.MouseButtons.Right);
  Assert(!manager.IsVisible,"right click stays hidden");
  TrayClick(Forms.MouseButtons.Left);
  Assert(manager.IsVisible&&manager.WindowState==WindowState.Maximized,"single click restores maximized");
  manager.WindowState=WindowState.Minimized;TrayClick(Forms.MouseButtons.Left);
  Assert(manager.WindowState==WindowState.Maximized,"restore after minimize");
  manager.WindowState=WindowState.Normal;manager.Close();TrayClick(Forms.MouseButtons.Left);
  Assert(manager.IsVisible&&manager.WindowState==WindowState.Normal&&!cfg.Maximized,"restore normal");
 }
 static void CheckInteraction(){
  var top=new Point(Mid,26);
  cfg.Hover=false;Expand(false);shutDelay.Stop();
  ClickIsland(top);LeaveIsland();ClickIsland(new Point(Mid,47));OutsideClick(true);
  ClickIsland(new Point(Mid+goalWidth*.5+2,26));
  Assert(expanded&&!shutDelay.IsEnabled,"outside header remains open");
  ClickIsland(new Point(Mid-goalWidth*.5+2,26));
  Assert(!expanded,"second click within compact width folds");
  ClickIsland(top);SetPicker(true);ClickIsland(top);
  Assert(!expanded&&!pickerOpen,"header folds panel and picker");
  ClickIsland(top);OutsideClick(false);Assert(!expanded,"outside click collapses");
  cfg.Hover=true;ClickIsland(top);ClickIsland(top);ArmOpen();
  Assert(!expanded&&foldedByClick&&!openDelay.IsEnabled,"no hover rebound");
  ClickIsland(top);LeaveIsland();Assert(shutDelay.IsEnabled,"hover still auto closes");
  shutDelay.Stop();Expand(false);cfg.Hover=false;
  var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(MarkImage()));
  using(var ms=new MemoryStream()){
   png.Save(ms);ms.Position=0;cover=DecodeCover(ms);
  }
  coverKey=SongKey();Badge();PositionIsland();
  Assert(sleeve.Background is ImageBrush&&record.Visibility==Visibility.Hidden&&Centre(sleeve).X<Centre(truncated).X,"album on left");
  coverKey="old";Badge();Assert(record.Visibility==Visibility.Visible,"no stale cover");
  cover=null;coverKey="";
 }
}
