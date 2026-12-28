partial class Desk {
 // Only read a narrow band of the NetEase client, never the desktop DC.
 // The buffer is transient and is not passed to the network or written to disk.
 static class SeekBar {
  [DllImport("user32.dll")]static extern uint GetDpiForWindow(IntPtr w);
  [DllImport("user32.dll")]static extern IntPtr GetDC(IntPtr w);
  [DllImport("user32.dll")]static extern int ReleaseDC(IntPtr w,IntPtr dc);
  [DllImport("user32.dll")]static extern bool PrintWindow(IntPtr w,IntPtr dc,uint flags);
  [DllImport("gdi32.dll")]static extern bool SetViewportOrgEx(IntPtr dc,int x,int y,IntPtr previous);
  [DllImport("gdi32.dll")]static extern bool BitBlt(IntPtr target,int x,int y,int width,int height,IntPtr source,int sx,int sy,int operation);
  static readonly object gate=new object();
  public static string reason="idle";
  static int Contrast(int a,int b){
   int r=Math.Abs((a&255)-(b&255)),g=Math.Abs(((a>>8)&255)-((b>>8)&255)),v=Math.Abs(((a>>16)&255)-((b>>16)&255));
   return Math.Max(r,Math.Max(g,v));
  }
  // Detect the transition between the filled and unfilled portions. Use
  // adjacent rows for verification, including gradients and a visible thumb.
  public static double Locate(int[] pixels,int w,int h,double scale){
   int gap=Math.Max(3,(int)Math.Round(3*scale)),edge=(int)Math.Round(8*scale);
   int step=Math.Max(1,(int)Math.Round(2*scale)),best=0;
   double fraction=double.NaN;
   int[] ends=new int[h],scores=new int[h];
   for(int y=1;y<h-1;y++){
    int offset=y*w;
    int right=pixels[offset+w-edge-1],stop=0;
    int steady=0,miss=0;
    for(int x=w-edge-1;x>=edge;x--){
     if(Contrast(pixels[offset+x],right)<13){steady++;miss=0;}
     else if(++miss>=gap){stop=x+miss;break;}
    }
    if(steady<gap||stop<edge+gap||stop>w-edge-gap)continue;
    int left=stop-1;
    // A white thumb or a thin divider can straddle the current end.
    int limit=Math.Max(edge,stop-(int)(25*scale));
    while(left>limit&&Contrast(pixels[offset+left],pixels[offset+stop-1])<16)left--;
    int probe=Math.Max(edge,stop-(int)(22*scale));
    int fill=pixels[offset+probe];
    int delta=Contrast(fill,right);
    if(delta<19)continue;
    if(left>limit&&stop-left>gap&&Contrast(fill,pixels[offset+stop-1])>42)stop=(stop+left+1)/2;
    int discontinuities=0,hits=0,total=0;
    for(int x=edge+step;x<stop-gap;x+=step){
     int a=pixels[offset+x];
     if(Contrast(a,pixels[offset+x-step])>19)discontinuities++;
     if(Contrast(a,right)>12)hits++;
     total++;
    }
    if(total<3||discontinuities>4||hits<total*.34)continue;
    ends[y]=stop;scores[y]=delta;
   }
   for(int y=1;y<h-2;y++){
    int end=ends[y];if(end==0||Math.Abs(end-ends[y+1])>gap*2)continue;
    int count=1;
    for(int j=y+1;j<h&&Math.Abs(ends[j]-end)<=gap*2;j++)count++;
    if(count>Math.Ceiling(12*scale))continue;
    int rank=scores[y]+scores[y+1]+Math.Min(count,5)*12;
    if(rank<=best)continue;
    best=rank;fraction=(end+ends[y+1])/(2.0*w);
   }
   return fraction;
  }
  static bool VisibleStrip(IntPtr window,int width,int top,int height){
   if(window!=Native.GetForegroundWindow())return false;
   var origin=new Pt();if(!ClientToScreen(window,ref origin))return false;
   for(int x=16;x<width;x+=80){
    var p=new Pt{X=origin.X+x,Y=origin.Y+top+height/2};
    if(GetAncestor(WindowFromPoint(p),2)!=window)return false;
   }
   return true;
  }
  static bool CopyStrip(IntPtr w,System.Drawing.Bitmap image,int top,bool visible){
   using(var graphics=System.Drawing.Graphics.FromImage(image)){
    var dst=graphics.GetHdc();
    try{
     if(visible){
      var src=GetDC(w);if(src==IntPtr.Zero)return false;
      try{return BitBlt(dst,0,0,image.Width,image.Height,src,0,top,0x00CC0020);}
      finally{ReleaseDC(w,src);}
     }
     if(!SetViewportOrgEx(dst,0,-top,IntPtr.Zero))return false;
     try{return PrintWindow(w,dst,3);}
     finally{SetViewportOrgEx(dst,0,0,IntPtr.Zero);}
    }finally{graphics.ReleaseHdc(dst);}
   }
  }
  public static double Read(Running run,string title,string who){
   if(test||run==null||run.app.id!="cloudmusic"||!run.Valid()||!Monitor.TryEnter(gate))return double.NaN;
   try{
    IntPtr w=run.handle;
    reason="hidden";
    if(!Native.IsWindowVisible(w)||IsIconic(w)||Cloaked(w))return double.NaN;
    var buf=new StringBuilder(512);GetWindowText(w,buf,buf.Capacity);
    string song,singer;
    if(!ParseTitle(run.app,buf.ToString(),out song,out singer)||MatchName(song)!=MatchName(title)||!MatchArtist(who,singer)){reason="mismatch";return double.NaN;}
    Native.Box b;if(!GetClientRect(w,out b)||b.right<600||b.bottom<300||b.right>10000)return double.NaN;
    double scale=Clamp(GetDpiForWindow(w)/96.0,1,4);
    int width=b.right,top=b.bottom-(int)Math.Round(103*scale),height=(int)Math.Ceiling(38*scale);
    bool visible=VisibleStrip(w,width,top,height);
    reason=visible?"visible":"background";
    using(var strip=new System.Drawing.Bitmap(width,height,System.Drawing.Imaging.PixelFormat.Format32bppRgb)){
     if(!CopyStrip(w,strip,top,visible)||!run.Valid()||IsIconic(w))return double.NaN;
     var rect=new System.Drawing.Rectangle(0,0,width,height);
     var data=strip.LockBits(rect,System.Drawing.Imaging.ImageLockMode.ReadOnly,strip.PixelFormat);
     int[] pixels=new int[width*height];
     try{
      if(data.Stride!=width*4)return double.NaN;
      Marshal.Copy(data.Scan0,pixels,0,pixels.Length);
      double f=Locate(pixels,width,height,scale);
      if(double.IsNaN(f))reason+="-unknown";
      return f;
     }finally{strip.UnlockBits(data);Array.Clear(pixels,0,pixels.Length);}
    }
   }catch{reason="unavailable";return double.NaN;}
   finally{Monitor.Exit(gate);}
  }
 }
}
