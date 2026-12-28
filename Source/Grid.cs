partial class Desk {
 [StructLayout(LayoutKind.Sequential)] struct Pt{public int X,Y;}
 [ComImport,Guid("6d5140c1-7436-11ce-8034-00aa006009fa"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IService{[PreserveSig]int QueryService(ref Guid s,ref Guid id,[MarshalAs(UnmanagedType.Interface)]out IBrowser b);}
 [ComImport,Guid("000214E2-0000-0000-C000-000000000046"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IBrowser{
  void GetWindow();void Help();void InsertMenus();void SetMenu();void RemoveMenus();void SetStatus();void Enable();void Translate();void BrowseObject();void GetViewStream();void GetControl();void SendControl();
  [PreserveSig]int QueryActiveShellView([MarshalAs(UnmanagedType.IUnknown)]out object v);
 }
 [ComImport,Guid("cde725b0-ccc9-4519-917e-325d72fab4ce"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IView{
  void GetCurrent();void SetCurrent();void GetFolder();
  [PreserveSig]int Item(int i,out IntPtr p);
  [PreserveSig]int ItemCount(uint f,out int n);
  void Items();void GetMark();void GetFocus();
  [PreserveSig]int GetItemPosition(IntPtr p,out Pt xy);
  [PreserveSig]int GetSpacing(out Pt step);
  void GetDefaultSpacing();
  [PreserveSig]int GetAutoArrange();
 }
 [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h,ref Pt p);
 [DllImport("user32.dll")] static extern bool GetCursorPos(out Pt p);
 [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr w,uint flag);
 [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr w,uint cmd);
 [DllImport("user32.dll")] static extern bool IsIconic(IntPtr w);
 [DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int Style(IntPtr w,int idx);
 [DllImport("user32.dll",EntryPoint="SetWindowLongW")]static extern int Style(IntPtr w,int idx,int val);
 [DllImport("user32.dll")]static extern IntPtr SendMessageTimeout(IntPtr w,uint msg,IntPtr wp,IntPtr lp,int flags,int ms,out UIntPtr result);
 static IView view;
 static double dpi=1,gx=76,gy=95,ax,ay;
 static bool autoArrange,readOK;
 static double iconSize=32;
 static Rect area;
 static List<Point> spots=new List<Point>();
 static string gridInfo="";
 static void ReadGrid(){
  readOK=false;
  area=SystemParameters.WorkArea;
  dpi=Forms.Screen.PrimaryScreen.Bounds.Width/SystemParameters.PrimaryScreenWidth;
  iconSize=SystemParameters.IconWidth;
  var h=IconList();Pt org=new Pt();ClientToScreen(h,ref org);
  gx=SystemParameters.IconHorizontalSpacing;gy=SystemParameters.IconVerticalSpacing;
  UIntPtr packed;
  if(h!=IntPtr.Zero && SendMessageTimeout(h,0x1033,IntPtr.Zero,IntPtr.Zero,2,150,out packed)!=IntPtr.Zero){
   var n=packed.ToUInt64();if((n&65535)>32&&(n>>16)>32){gx=(n&65535)/dpi;gy=((n>>16)&65535)/dpi;}
  }
  autoArrange=(Style(h,-16)&256)!=0;
  try{
   dynamic windows=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39")));
   object loc=0,root=null;int hwnd;
   object obj=windows.FindWindowSW(ref loc,ref root,8,out hwnd,1);
   var serv=(IService)obj; Guid sid=new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837"),id=typeof(IBrowser).GUID;
   IBrowser browser;Marshal.ThrowExceptionForHR(serv.QueryService(ref sid,ref id,out browser));
   object v;Marshal.ThrowExceptionForHR(browser.QueryActiveShellView(out v));view=(IView)v;
   Pt step;if(view.GetSpacing(out step)==0&&step.X>=32&&step.Y>=32){gx=step.X/dpi;gy=step.Y/dpi;}
   autoArrange=view.GetAutoArrange()==0;
   gridInfo="shell";Positions();
  }catch(Exception e){view=null;gridInfo="metrics "+e.GetType().Name+" "+e.HResult;}
  ax=area.X;ay=area.Y;
  if(spots.Count>2){
   double rx=Phase(spots.Select(p=>p.X-area.X-gx*.5),gx),ry=Phase(spots.Select(p=>p.Y-area.Y-gy*.5),gy);
   if(Math.Abs(rx)<gx*.28)ax+=rx;if(Math.Abs(ry)<gy*.28)ay+=ry;
  }
 }
 static double Phase(IEnumerable<double> v,double unit){
  double k=2*Math.PI/unit;return Math.Atan2(v.Sum(x=>Math.Sin(x*k)),v.Sum(x=>Math.Cos(x*k)))/k;
 }
 static void Positions(){
  readOK=false;
  if(view==null)return;
  try{
   int n;Marshal.ThrowExceptionForHR(view.ItemCount(2,out n));
   var fresh=new List<Point>();var batch=new List<Entry>();var org=new Pt();ClientToScreen(IconList(),ref org);
   for(int i=0;i<Math.Min(1500,n);i++){
    IntPtr id;if(view.Item(i,out id)!=0||id==IntPtr.Zero)continue;
    try{Pt xy;if(view.GetItemPosition(id,out xy)==0){
      var center=new Point((org.X+xy.X)/dpi+iconSize*.5,(org.Y+xy.Y)/dpi+gy*.5);
      fresh.Add(center);if(!test)ReadEntry(id,center,batch);
     }}
    finally{Marshal.FreeCoTaskMem(id);}
   }
   int end;
   readOK=n>0&&fresh.Count==n&&batch.Count==n&&batch.Select(i=>i.key).Distinct().Count()==n
    &&view.ItemCount(2,out end)==0&&end==n;
   if(readOK){inventory=batch;spots=fresh;}
  }catch{view=null;}
 }
 static string Report(){return gridInfo+" step="+gx+","+gy+" anchor="+ax+","+ay+" count="+spots.Count+" auto="+autoArrange;}
}
