partial class Desk{
 class Entry{
  public string key,label,path,group="";
  public int rank,lane;
  public Point native,home,position;
  public ImageSource icon;public BitmapSource photo;
  public Border tile;
 }
 static List<Entry> inventory=new List<Entry>(),items=new List<Entry>();
 static Dictionary<string,ImageSource> images=new Dictionary<string,ImageSource>();
 static Dictionary<string,XElement> positions=new Dictionary<string,XElement>();
 [DllImport("shell32.dll")]static extern int SHGetNameFromIDList(IntPtr pidl,uint kind,out IntPtr value);
 [DllImport("shell32.dll",EntryPoint="SHGetFileInfoW")]static extern IntPtr PidlInfo(IntPtr id,uint a,ref Native.Info info,uint size,uint flags);
 static string NameOf(IntPtr id,uint mode){
  IntPtr p;if(SHGetNameFromIDList(id,mode,out p)!=0||p==IntPtr.Zero)return null;
  try{return Marshal.PtrToStringUni(p);}finally{Marshal.FreeCoTaskMem(p);}
 }
 static string Key(string path){
  using(var s=System.Security.Cryptography.SHA256.Create())return Convert.ToBase64String(s.ComputeHash(Encoding.UTF8.GetBytes(path.ToUpperInvariant())));
 }
 static void ReadEntry(IntPtr id,Point at,List<Entry> batch){
  string path=NameOf(id,0x80028000);if(string.IsNullOrEmpty(path))return;
  string key=Key(path);ImageSource icon;
  var title=NameOf(id,0);
  if(!images.TryGetValue(key,out icon)){
   Native.Info inf=new Native.Info();
   try{
    if(PidlInfo(id,0,ref inf,(uint)Marshal.SizeOf(inf),0x108)!=IntPtr.Zero&&inf.icon!=IntPtr.Zero){
     icon=Imaging.CreateBitmapSourceFromHIcon(inf.icon,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());icon.Freeze();
    }
   }catch{}finally{if(inf.icon!=IntPtr.Zero)Native.DestroyIcon(inf.icon);}
   if(icon==null)icon=Imaging.CreateBitmapSourceFromHIcon(System.Drawing.SystemIcons.Application.Handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
   images[key]=icon;
  }
  batch.Add(new Entry{path=path,key=key,native=at,label=string.IsNullOrEmpty(title)?Path.GetFileName(path):title,icon=icon});
 }
 static void OpenItem(Entry t,bool reveal){
  if(test)return;
  try{
   if(t.path.StartsWith("::"))Process.Start("explorer.exe","shell:"+t.path);
   else if(Path.IsPathRooted(t.path)){
    if(reveal)Process.Start("explorer.exe","/select,\""+t.path+"\"");
    else Process.Start(new ProcessStartInfo(t.path){UseShellExecute=true});
   }else if(t.path.StartsWith("shell:",StringComparison.OrdinalIgnoreCase))Process.Start("explorer.exe",t.path);
  }catch{Notice(L("未能打开这个项目，请检查原快捷方式。"));}
 }
 static void Notice(string text){if(tray!=null)tray.ShowBalloonTip(2600,Title,text,Forms.ToolTipIcon.Info);}
 static int nx,ny;
 static double pitchX,pitchY;
 static void GridSize(){
  if(pitchX>0&&pitchX!=cfg.Pitch&&!firstLayout){
   double sx=cfg.Pitch/pitchX,sy=(cfg.Pitch+3)/pitchY;
   var scaled=cfg.Cards.Select(c=>ScaleBox(c.Bounds,sx,sy)).ToArray();
   if(!scaled.Where((b,i)=>scaled.Skip(i+1).Any(o=>o.IntersectsWith(b))).Any()){
    for(int n=0;n<scaled.Length;n++)cfg.Cards[n].Bounds=scaled[n];
   }
   foreach(var t in items)t.home=new Point(area.Left+(t.home.X-area.Left)*sx,area.Top+(t.home.Y-area.Top)*sy);
  }
  pitchX=cfg.Pitch;pitchY=cfg.Pitch+3;
  nx=Math.Max(1,(int)(area.Width/pitchX));ny=Math.Max(1,(int)(area.Height/pitchY));
 }
 static Rect ScaleBox(Rect b,double sx,double sy){
  return Fit(new Rect(area.Left+4+(b.Left-area.Left-4)*sx,area.Top+4+(b.Top-area.Top-4)*sy,(b.Width+8)*sx-8,(b.Height+8)*sy-8));
 }
 static Point Cell(int i){return new Point(area.Left+(i/ny+.5)*pitchX,area.Top+(i%ny+.5)*pitchY);}
 static int Index(Point p){
  return (int)Clamp(Math.Floor((p.X-area.Left)/pitchX),0,nx-1)*ny+(int)Clamp(Math.Floor((p.Y-area.Top)/pitchY),0,ny-1);
 }
 static Rect Foot(Point p){return new Rect(p.X-pitchX*.5+4,p.Y-pitchY*.5+5,pitchX-8,pitchY-10);}
 static List<Entry> Members(Card c){return items.Where(i=>i.group==c.Id).OrderBy(i=>i.rank).ToList();}
 static IEnumerable<Card> Active(){return cfg.Cards.Where(z=>z.Enabled);}
 static bool Loose(Entry t){return !cfg.Cards.Any(c=>c.Enabled&&c.Id==t.group);}
 static bool Fits(){
  var slots=Enumerable.Range(0,nx*ny).Where(k=>Clear(Foot(Cell(k)))&&!Active().Any(c=>c.Bounds.IntersectsWith(Foot(Cell(k))))).ToArray();
  var free=new HashSet<int>(slots);
  var pile=items.Where(Loose).ToList();
  if(free.Count<pile.Count)return false;
  var overflow=new List<Entry>();
  foreach(var v in pile){
   int i=Index(v.home);if(free.Remove(i))v.position=Cell(i);else overflow.Add(v);
  }
  foreach(var v in overflow){
   int k=free.OrderBy(j=>(Cell(j)-v.home).LengthSquared).ThenBy(j=>j).First();free.Remove(k);v.position=Cell(k);
  }
  return true;
 }
 static void Adopt(){
  GridSize();var old=items.ToDictionary(t=>t.key);
  items=inventory.OrderBy(t=>Math.Round(t.native.Y/gy)).ThenBy(t=>t.native.X).ToList();
  int order=0;
  foreach(var item in items){
   Entry last;XElement x;
   if(old.TryGetValue(item.key,out last)){item.group=last.group;item.home=last.home;item.rank=last.rank;item.lane=last.lane;}
   else if(positions.TryGetValue(item.key,out x)){
    item.group=(string)x.Attribute("card")??"";item.rank=(int?)x.Attribute("n")??0;item.lane=(int?)x.Attribute("cols")??0;
    item.home=new Point((double?)x.Attribute("x")??item.native.X,(double?)x.Attribute("y")??item.native.Y);
   }else{
    var match=cfg.Cards.FirstOrDefault(c=>c.Bounds.Contains(new Point(area.Left+(Math.Floor((item.native.X-ax)/gx)+.5)*pitchX,area.Top+(Math.Floor((item.native.Y-ay)/gy)+.5)*pitchY)));
    item.group=firstLayout&&match!=null?match.Id:"";item.rank=order;
    int ix=(int)Math.Round((item.native.X-ax)/gx-.5),iy=(int)Math.Round((item.native.Y-ay)/gy-.5);
    item.home=new Point(area.Left+(ix+.5)*pitchX,area.Top+(iy+.5)*pitchY);
   }
   order++;
  }
  Pictures.Update(true);
  // Legacy ranks were sorting keys, not cell addresses.
  foreach(var c in cfg.Cards){
   var members=Members(c);
   if(members.Any(t=>t.lane<=0))StoreSlots(c,Columns(c),ResolveSlots(members,Columns(c)));
  }
  if(firstLayout&&items.Count>0){
   firstLayout=false;
  }
 }
 static void Assign(Entry item,Card card,Point pt,int insertion){
  if(card!=null){
   int width=Columns(card);
   var list=Members(card);list.Remove(item);
   var slots=ResolveSlots(list,width);
   int free=FirstOpen(slots.Values);
   int at=insertion==int.MaxValue?free:Math.Max(0,insertion);
   var other=list.FirstOrDefault(t=>slots[t]==at);
   if(other!=null)slots[other]=free;
   slots[item]=at;StoreSlots(card,width,slots);
  }else{
   foreach(var v in items.Where(Loose))v.home=v.position;
   var dest=Cell(Index(pt));var other=items.FirstOrDefault(t=>t!=item&&Loose(t)&&t.position==dest);
   if(other!=null&&Loose(item))other.home=item.position;
   item.home=dest;item.group="";
  }
 }
 static string marker=Path.Combine(Root,"v3-icons.tmp");
 static IntPtr owned;
 static Process guard;
 static bool Protected(){
  if(test)return true;
  try{
   if(guard==null||guard.HasExited){
    guard=Process.Start(new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName,"--protect "+Process.GetCurrentProcess().Id){UseShellExecute=false,CreateNoWindow=true});
   }
   return guard!=null&&!guard.HasExited;
  }catch{return false;}
 }
 static void Restore(){
  if(test)return;
  try{
   var h=IconList();
   if(h!=IntPtr.Zero&&File.Exists(marker)&&File.ReadAllText(marker)==h.ToInt64().ToString()){
    Native.ShowWindowAsync(h,8);
    for(int n=0;n<30&&!Native.IsWindowVisible(h);n++)Thread.Sleep(20);
    if(Native.IsWindowVisible(h))File.Delete(marker);
   }
  }catch{}owned=IntPtr.Zero;
 }
 static bool Cover(){
  if(test)return true;
  var h=IconList();if(h==IntPtr.Zero||items.Count==0||!Protected())return false;
  // Explorer may briefly show the very same list while rebuilding it.
  // Re-hide it asynchronously and keep the existing replacement attached.
  if(h==owned){
   if(Native.IsWindowVisible(h))Native.ShowWindowAsync(h,0);
   return true;
  }
  if(!Native.IsWindowVisible(h))return false;
  try{
   File.WriteAllText(marker,h.ToInt64().ToString());owned=h;Native.ShowWindowAsync(h,0);
   for(int i=0;i<30&&Native.IsWindowVisible(h);i++)Thread.Sleep(15);
   return !Native.IsWindowVisible(h);
  }catch{return false;}
 }
}
