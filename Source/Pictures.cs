partial class Desk{
 static class Pictures{
  [ComImport,Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IImageFactory{
   [PreserveSig]int GetImage(Pt size,uint flags,out IntPtr bitmap);
  }
  [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern int SHCreateItemFromParsingName(string name,IntPtr context,ref Guid id,out IImageFactory factory);
  [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr handle);
  static HashSet<string> extensions=new HashSet<string>(StringComparer.OrdinalIgnoreCase){
   ".jpg",".jpeg",".jfif",".png",".gif",".webp",".avif",".bmp",".heif",".heic",".tif",".tiff",".ico",".jpe",".jxr"
  };
  sealed class Thumb{
   public long stamp;public BitmapSource image;
  }
  static Dictionary<string,Thumb> cache=new Dictionary<string,Thumb>();
  static bool busy;
  public static int Count{get{return cache.Values.Count(t=>t.image!=null);}}
  static bool Picture(Entry t){
   return t.path!=null&&t.path.Length>3&&char.IsLetter(t.path[0])&&t.path[1]==':'&&extensions.Contains(Path.GetExtension(t.path));
  }
  static BitmapSource Load(string path){
   IImageFactory factory=null;IntPtr handle=IntPtr.Zero;
   try{
    Guid id=typeof(IImageFactory).GUID;
    if(SHCreateItemFromParsingName(path,IntPtr.Zero,ref id,out factory)>=0&&
     factory.GetImage(new Pt{X=384,Y=384},8,out handle)>=0&&handle!=IntPtr.Zero){
     var result=Imaging.CreateBitmapSourceFromHBitmap(handle,IntPtr.Zero,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
     result.Freeze();return result;
    }
   }catch{}finally{
    if(handle!=IntPtr.Zero)DeleteObject(handle);
    if(factory!=null)Marshal.ReleaseComObject(factory);
   }
   // Some installations disable Shell thumbnails. Decode the first frame at preview size.
   try{
    using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
     if(stream.Length>67108864)return null;
     BitmapFrame frame=BitmapFrame.Create(stream,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None);
     int w=frame.PixelWidth,h=frame.PixelHeight;
     if(w<1||h<1||(long)w*h>90000000)return null;
     stream.Position=0;
     var b=new BitmapImage();b.BeginInit();b.StreamSource=stream;b.CacheOption=BitmapCacheOption.OnLoad;
     if(w>=h)b.DecodePixelWidth=Math.Min(w,384);else b.DecodePixelHeight=Math.Min(h,384);
     b.EndInit();b.Freeze();return b;
    }
   }catch{return null;}
  }
  static void Apply(Entry t,Thumb thumb){
   ImageSource source=thumb.image;
   if(source==null&&!images.TryGetValue(t.key,out source))return;
   if(t.icon==source)return;
   t.icon=source;t.photo=thumb.image;
   if(t.tile!=null){
    ((Image)((StackPanel)t.tile.Child).Children[0]).Source=source;
    t.tile.ToolTip=Preview(t);
   }
  }
  public static object Preview(Entry t){
   if(t.photo==null)return t.label;
   var view=new StackPanel();
   var photo=new Image{Source=t.photo,MaxWidth=288,MaxHeight=208,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly};
   RenderOptions.SetBitmapScalingMode(photo,BitmapScalingMode.HighQuality);
   view.Children.Add(photo);
   var name=T(t.label,12);name.MaxWidth=288;name.Margin=new Thickness(0,8,0,0);view.Children.Add(name);
   var card=Lens(view,13);card.Background=Blend("#F6284262","#F6111F38",56);card.Padding=new Thickness(10);
   var template=new ControlTemplate(typeof(ToolTip));
   var child=new FrameworkElementFactory(typeof(ContentPresenter));child.SetValue(ContentPresenter.ContentSourceProperty,"Content");
   template.VisualTree=child;
   return new ToolTip{Content=card,Template=template,HasDropShadow=true,IsHitTestVisible=false};
  }
  public static void Update(bool force){
   if(test||done||!cfg.Enabled)return;
   var request=items.Where(Picture).ToDictionary(t=>t.key,t=>t.path);
   foreach(var key in cache.Keys.Where(k=>!request.ContainsKey(k)).ToArray())cache.Remove(key);
   foreach(var t in items){Thumb hit;if(cache.TryGetValue(t.key,out hit))Apply(t,hit);}
   if(busy||request.Count==0)return;
   var known=new Dictionary<string,Thumb>(cache);
   var dispatch=Application.Current.Dispatcher;
   busy=true;
   var thread=new Thread(()=>{
    var changed=new Dictionary<string,Thumb>();
    foreach(var pair in request){
     if(done)return;
     try{
      var file=new FileInfo(pair.Value);
      if(!file.Exists||((int)file.Attributes&0x444000)!=0)continue;
      long stamp=file.LastWriteTimeUtc.Ticks^file.Length;
      Thumb previous;
      if(known.TryGetValue(pair.Key,out previous)&&previous.stamp==stamp&&(!force||previous.image!=null))continue;
      changed[pair.Key]=new Thumb{image=Load(pair.Value),stamp=stamp};
     }catch{}
    }
    if(!dispatch.HasShutdownStarted)dispatch.BeginInvoke(new Action(()=>{
     busy=false;
     if(done)return;
     foreach(var t in items){
      Thumb match;
      if(changed.TryGetValue(t.key,out match)){cache[t.key]=match;Apply(t,match);}
     }
     if(changed.Count>0)Status();
    }));
   });
   thread.IsBackground=true;thread.SetApartmentState(ApartmentState.STA);thread.Start();
  }
  public static void Check(){
   var item=new Entry{label="Frost.png",path=Path.Combine(Root,"Frost.png"),key="preview-test"};
   var tile=Tile(item,null,64,68);
   Assert(Picture(item)&&!Picture(new Entry{path=Path.Combine(Root,"QingmuDesk.exe")}),"image type filter");
   var image=Load(item.path);
   Assert(image!=null&&image.IsFrozen&&image.PixelWidth>10,"local thumbnail");
   Apply(item,new Thumb{image=image});
   var tooltip=tile.ToolTip as ToolTip;
   Assert(tooltip!=null&&((Image)((StackPanel)tile.Child).Children[0]).Source==image,"image tooltip");
   var preview=(Border)tooltip.Content;
   preview.Measure(new Size(320,260));preview.Arrange(new Rect(preview.DesiredSize));preview.UpdateLayout();
   Snapshot(preview,"image-preview");
  }
 }
}
