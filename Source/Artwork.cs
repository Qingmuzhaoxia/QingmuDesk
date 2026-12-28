partial class Desk{
 static Border sleeve;
 static Grid record;
 static Ellipse labelArt;
 static string discKey;
 static string coverKey="";
 static ImageSource cover;
 static int coverRevision;
 static double retryCover;
 static string SongKey(){return activePlayer+"\n"+current+"\n"+artist;}
 static void CreateArt(){
  sleeve=Node(Pane(Brushes.Transparent,7),40,40);
  sleeve.BorderBrush=B("#45EAF7FF");sleeve.BorderThickness=new Thickness(.9);
  record=new Grid();sleeve.Child=record;
  record.Children.Add(new Ellipse{Fill=Blend("#FF111D33","#FF55769D",51),Stroke=B("#99BFE6FF"),StrokeThickness=1});
  record.Children.Add(new Ellipse{Margin=new Thickness(4),Stroke=B("#55D8F6FF"),StrokeThickness=1});
  labelArt=new Ellipse{Width=19,Height=19};
  discKey=null;
  record.Children.Add(labelArt);
  record.Children.Add(new Ellipse{Width=5,Height=5,Fill=B("#FF172539")});
  RenderOptions.SetBitmapScalingMode(sleeve,BitmapScalingMode.HighQuality);
 }
 static void ShowArt(){
  bool album=cover!=null&&coverKey==SongKey();
  record.Visibility=album?Visibility.Hidden:Visibility.Visible;
  if(!album&&discKey!=SongKey()){
   discKey=SongKey();int color=0;
   foreach(char ch in discKey)color=(color*31+ch)%palette.Length;
   labelArt.Fill=Blend(palette[color],palette[(color+2)%palette.Length],35);
  }
  sleeve.CornerRadius=new CornerRadius(album?8:20);
  if(!album)sleeve.Background=Brushes.Transparent;
  else if(!(sleeve.Background is ImageBrush)||((ImageBrush)sleeve.Background).ImageSource!=cover)
   sleeve.Background=new ImageBrush(cover){Stretch=Stretch.UniformToFill};
 }
 static BitmapImage DecodeCover(Stream data){
  var img=new BitmapImage();img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;
  img.DecodePixelWidth=120;img.StreamSource=data;img.EndInit();img.Freeze();return img;
 }
 static async void UpdateArt(Windows.Storage.Streams.IRandomAccessStreamReference thumbnail){
  string key=SongKey();double now=runtime.Elapsed.TotalSeconds;
  if(key!=coverKey){
   coverKey=key;cover=null;retryCover=0;coverRevision++;
  }
  if(thumbnail==null||cover!=null||now<retryCover||string.IsNullOrEmpty(current))return;
  retryCover=now+12;int rev=++coverRevision;
  try{
   var photo=await System.Threading.Tasks.Task.Run(async ()=>{
    using(var data=await thumbnail.OpenReadAsync()){
     if(data.Size==0||data.Size>8388608)return null;
     using(var stream=data.AsStreamForRead())return DecodeCover(stream);
    }
   });
   if(done||rev!=coverRevision||key!=SongKey()||photo==null)return;
   cover=photo;
   if(cfg.Mode==0){Badge();PositionIsland();Status();}
  }catch{ /* A session may close or revoke the thumbnail while it loads. */ }
 }
}
