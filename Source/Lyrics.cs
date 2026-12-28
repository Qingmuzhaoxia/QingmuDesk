partial class Desk {
 sealed class Cue {
  public double start;
  public string text;
 }
 static readonly Regex stampPattern=new Regex(@"\[(\d{1,3}):([0-5]\d)(?:[.:](\d{1,3}))?\]");
 static Cue[] ParseLyrics(string source){
  if(string.IsNullOrWhiteSpace(source)||source.Length>524288)return null;
  var lines=new SortedDictionary<double,string>();
  var shift=Regex.Match(source,@"(?i)\[offset:\s*([+-]?\d{1,6})\]");
  double offset=shift.Success?int.Parse(shift.Groups[1].Value,CultureInfo.InvariantCulture)*.001:0;
  foreach(var raw in source.Split('\n')){
   if(raw.Length>2048)continue;
   var tags=stampPattern.Matches(raw);
   if(tags.Count==0||tags.Count>32)continue;
   string body=Regex.Replace(stampPattern.Replace(raw,""),@"<\d{1,3}:\d\d(?:[.:]\d+)?>","").Trim();
   if(body.Length>512)continue;
   foreach(Match tag in tags){
    double t=int.Parse(tag.Groups[1].Value)*60+int.Parse(tag.Groups[2].Value)
     +double.Parse("0."+tag.Groups[3].Value,CultureInfo.InvariantCulture)-offset;
    if(!lines.ContainsKey(t)||lines[t].Length==0)lines[t]=body;
    if(lines.Count>6000)return null;
   }
  }
  return lines.Values.Any(x=>x.Length>0)?lines.Select(pair=>new Cue{start=pair.Key,text=pair.Value}).ToArray():null;
 }
 static string LyricsFolder{get{return Path.Combine(Root,"Lyrics");}}
 static string SafeSongName(string title){
  return string.Concat(title.Split(Path.GetInvalidFileNameChars())).Trim().TrimEnd('.');
 }
 static Cue[] LocalLyrics(string title,string singer){
  var music=Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
  string song=SafeSongName(title),who=SafeSongName(singer);
  if(song.Length==0)return null;
  var stems=new[]{who+" - "+song,song+" - "+who,song};
  foreach(string dir in new[]{LyricsFolder,music,Path.Combine(music,"Lyrics"),Path.Combine(music,"CloudMusic")}){
   if(string.IsNullOrEmpty(dir))continue;
   foreach(var stem in stems){
    try{
     string file=Path.Combine(dir,stem+".lrc");
     var info=new FileInfo(file);
     if(!info.Exists||info.Length>524288||info.Length==0||(info.Attributes&FileAttributes.ReparsePoint)!=0)continue;
     string data;
     try{data=File.ReadAllText(file,new UTF8Encoding(false,true));}catch(DecoderFallbackException){data=File.ReadAllText(file,Encoding.GetEncoding(936));}
     var parsed=ParseLyrics(data);if(parsed!=null)return parsed;
    }catch{}
   }
  }
  return null;
 }
 public sealed class LibraryText {
  public string trackName{get;set;}public string artistName{get;set;}public double duration{get;set;}
  public string syncedLyrics{get;set;}
 }
 static string LyricTitle(string title){
  return Regex.Replace(title??"", @"(?i)\s*[\(（\[]\s*(?:feat\.?|ft\.?|featuring)\s+[^\)）\]]+[\)）\]]\s*$","").Trim();
 }
 static Cue[] MatchLyrics(LibraryText[] results,string song,string who,double length){
  if(results==null)return null;
  string key=MatchName(LyricTitle(song));
  foreach(var row in results.Where(x=>x!=null&&x.syncedLyrics!=null&&MatchName(LyricTitle(x.trackName))==key&&MatchArtist(who,x.artistName)
      &&(length<=0||Math.Abs(x.duration-length)<=4)).OrderBy(x=>length<=0?0:Math.Abs(x.duration-length))){
   var parsed=ParseLyrics(row.syncedLyrics);if(parsed!=null)return parsed;
  }
  return null;
 }
 static Cue[] FetchLyrics(string song,string who,double length,CancellationToken token){
  if(string.IsNullOrWhiteSpace(who)||song.Length>180||who.Length>180||token.IsCancellationRequested)return null;
  string first=Regex.Split(who,@"\s*[,;/、，]\s*")[0];
  string url="https://lrclib.net/api/search?track_name="+Uri.EscapeDataString(LyricTitle(song))+"&artist_name="+Uri.EscapeDataString(first);
  var request=(System.Net.HttpWebRequest)System.Net.WebRequest.Create(url);
  request.AllowAutoRedirect=false;request.Timeout=7300;request.ReadWriteTimeout=7300;request.UserAgent="QingmuDesk/5.4.3 (Windows desktop)";
  request.AutomaticDecompression=System.Net.DecompressionMethods.GZip|System.Net.DecompressionMethods.Deflate;
  using(token.Register(request.Abort))
  using(var response=request.GetResponse())
  using(var reader=new StreamReader(response.GetResponseStream(),Encoding.UTF8)){
   char[] chunk=new char[8192];int n;var json=new StringBuilder();
   while((n=reader.Read(chunk,0,chunk.Length))>0){
    if(json.Length+n>2097152||token.IsCancellationRequested)return null;
    json.Append(chunk,0,n);
   }
   return MatchLyrics(JsonReader().Deserialize<LibraryText[]>(json.ToString()),song,who,length);
  }
 }
 static CancellationTokenSource lyricRequest;
 static string lyricKey="",lyricSource="idle";
 static double lyricRetry;
 static Cue[] lyrics;
 static int lineIndex=-2;
 static DispatcherTimer lyricBeat;
 static bool HasLyrics{get{return cfg.Mode==0&&(cfg.Lyrics||cfg.LyricRow)&&lyrics!=null&&lyricKey==PlaybackKey&&timelineValid;}}
 static double CompactHeight{get{return HasLyrics&&cfg.LyricRow?63:40;}}
 static double VerseOffset{get{return HasLyrics&&cfg.Lyrics?70:0;}}
 static void CancelLyrics(){
  if(lyricRequest!=null){lyricRequest.Cancel();lyricRequest=null;}
  lyricKey="";lyrics=null;lyricSource="idle";lyricRetry=0;lineIndex=-2;
  if(lyricBeat!=null)lyricBeat.Stop();
 }
 static async void LoadLyrics(bool reset=false){
  if(reset)CancelLyrics();
  if(done||test||!(cfg.Lyrics||cfg.LyricRow)||!cfg.Island||cfg.Mode!=0||current.Length==0){
   if(!test)CancelLyrics();return;
  }
  string key=PlaybackKey;
  if(lyricKey==key&&(lyricRequest!=null||lyrics!=null||runtime.Elapsed.TotalSeconds<lyricRetry))return;
  CancelLyrics();lyricKey=key;lyricSource="loading";
  string title=current,singer=artist;double duration=until;
  var request=lyricRequest=new CancellationTokenSource();var token=request.Token;
  bool online=cfg.OnlineLyrics;
  try{
   var data=await System.Threading.Tasks.Task.Run(()=>LocalLyrics(title,singer));
   bool local=data!=null;
   if(!local&&online&&!token.IsCancellationRequested){
    await System.Threading.Tasks.Task.Delay(450,token);
    data=await System.Threading.Tasks.Task.Run(()=>FetchLyrics(title,singer,duration,token),token);
   }
   if(token.IsCancellationRequested||done||key!=PlaybackKey||cfg.Mode!=0)return;
   lyrics=data;lineIndex=-2;lyricSource=data==null?"missing":local?"lrc":"lrclib";
   lyricRetry=runtime.Elapsed.TotalSeconds+(online?300:30);
  }catch{
   if(!token.IsCancellationRequested){lyricSource="offline";lyricRetry=runtime.Elapsed.TotalSeconds+90;}
  }finally{
   if(lyricRequest==request){
    lyricRequest=null;if(!done&&cfg.Mode==0){RefreshIsland();PositionIsland();Status();}
   }
   request.Dispose();
  }
 }
 static void ToggleLyricDisplay(){
  if(!cfg.Lyrics&&!cfg.LyricRow)CancelLyrics();
  else if(lyrics==null)LoadLyrics();
  UpdateModule();
 }
 static void UpdateLyrics(){
  LoadLyrics(true);UpdateModule();
 }
 static void OpenLyrics(){
  if(test)return;
  try{Directory.CreateDirectory(LyricsFolder);Process.Start("explorer.exe","\""+LyricsFolder+"\"");}
  catch{Notice(L("无法打开歌词文件夹。"));}
 }
 // Two identical text runs. The luminous foreground is revealed across the
 // actual glyph width, and long lines pan with the playback position.
 sealed class Sweep:Canvas {
  readonly TextBlock dim,lit;
  readonly RectangleGeometry mask=new RectangleGeometry(),bounds=new RectangleGeometry();
  double width;
  public string Text{get{return dim.Text;}}
  public double Progress{get;private set;}
  public Sweep(double size){
   Clip=bounds;IsHitTestVisible=false;
   dim=T("",size,"#A1D7E6FC");lit=T("",size,"#91F5FF");
   lit.FontWeight=dim.FontWeight=FontWeights.SemiBold;
   lit.Clip=mask;Children.Add(dim);Children.Add(lit);
  }
  public void Crop(double top,double bottom){
   top=Clamp(top,0,Height);bottom=Clamp(bottom,top,Height);
   bounds.Rect=new Rect(0,top,Width,bottom-top);
  }
  public void Show(string text,double f,double glow=1){
   lit.Opacity=glow;
   if(dim.Text!=text){
    dim.Text=lit.Text=text;
    dim.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
    width=Math.Ceiling(dim.DesiredSize.Width)+1;
   }
   Progress=Clamp(f,0,1);
   double x=width<=Width?(Width-width)/2:-Clamp(width*Progress-Width*.5,0,width-Width);
   double y=Math.Round((Height-dim.DesiredSize.Height)/2);
   At(dim,x,y);At(lit,x,y);mask.Rect=new Rect(0,0,width*Progress,Height);
  }
 }
 static Sweep currentVerse,compactVerse,priorVerse,afterVerse,leavingVerse,leavingCompact;
 static double verseStart=-1,verseDuration,verseFold,verseTail,priorProgress;
 static bool rolling;
 static void CreateVerses(){
  leavingVerse=Node(new Sweep(14.5),302,24);
  priorVerse=Node(new Sweep(14.5),302,24);
  currentVerse=Node(new Sweep(14.5),302,24);
  afterVerse=Node(new Sweep(14.5),302,24);
  leavingCompact=Node(new Sweep(12.5),280,21);
  compactVerse=Node(new Sweep(12.5),280,21);
  lineIndex=-2;rolling=false;
  if(lyricBeat==null){
   lyricBeat=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(25)};
   lyricBeat.Tick+=(s,e)=>{if(!RunVerseClock())lyricBeat.Stop();else UpdateVerse(MediaSeconds());};
  }
 }
 static bool RunVerseClock(){return !done&&!test&&HasLyrics&&(playing||rolling)&&island.IsVisible&&(expanded?cfg.Lyrics:cfg.LyricRow);}
 static void PositionVerses(double f,double tail){
  verseFold=f;verseTail=tail;
  compactVerse.Width=leavingCompact.Width=Math.Max(1,miniWidth-36);
  if(HasLyrics)UpdateVerse(MediaSeconds());
  else{rolling=false;ArrangeVerseRows(1);}
  if(RunVerseClock()){if(!lyricBeat.IsEnabled)lyricBeat.Start();}else lyricBeat.Stop();
 }
 static int LocateVerse(Cue[] lines,double seconds){
  int lo=0,hi=lines.Length;
  while(lo<hi){int mid=(lo+hi)/2;if(lines[mid].start<=seconds)lo=mid+1;else hi=mid;}
  return lo-1;
 }
 static void VerseAt(Sweep row,double y,double scale,double opacity){
  Place(row,Mid,y,scale,opacity);row.IsHitTestVisible=false;
  if(opacity<=0)return;
  bool single=row==compactVerse||row==leavingCompact;
  double mid=single?51:Lerp(51,141,verseFold),radius=single?11:32;
  row.Crop(row.Height*.5+(mid-radius-y)/scale,row.Height*.5+(mid+radius-y)/scale);
 }
 // The incoming and outgoing rows share one interpolation. Their positions,
 // scale and brightness at the handoff are the prior frame's endpoints.
 static void ArrangeVerseRows(double phaseOfLine){
  double f=verseFold,t=HasLyrics&&cfg.Lyrics?verseTail:0;
  double u=Ease(phaseOfLine),lift=1-u;
  double y=Lerp(51,141,f),step=22*f;
  const double side=.807,muted=.82;
  VerseAt(leavingVerse,y-step*(1+u),side-.05*u,t*muted*lift*lift);
  VerseAt(priorVerse,y-step*u,Lerp(1,side,u),t*Lerp(1,muted,u)*(lineIndex==0?lift:1));
  VerseAt(currentVerse,y+step*lift,Lerp(side,1,u),t*Lerp(muted,1,u));
  VerseAt(afterVerse,y+step*(1+lift),side-.05*lift,t*muted*u*u);
  double c=HasLyrics&&cfg.LyricRow?1-Ease(f/.32):0;
  VerseAt(leavingCompact,51-18*u,1,c*(1-u*u));
  VerseAt(compactVerse,51+18*lift,1,c*(1-lift*lift));
 }
 static void UpdateVerse(double seconds){
  if(!HasLyrics)return;
  int i=LocateVerse(lyrics,seconds);
  // Ignore small negative jitter when a sample lands on a line boundary.
  if(lineIndex>=0&&lineIndex<lyrics.Length&&i==lineIndex-1&&lyrics[lineIndex].start-seconds<.15)i=lineIndex;
  double begin=i<0?0:lyrics[i].start;
  double end=i+1<lyrics.Length?lyrics[i+1].start:until>begin?until:begin+4;
  double progress=Clamp((seconds-begin)/Math.Max(.01,end-begin),0,1);
  string text=i<0||lyrics[i].text.Length==0?"♪":lyrics[i].text;
  double now=runtime.Elapsed.TotalSeconds;
  if(lineIndex!=i){
   rolling=Fluid&&i==lineIndex+1&&lineIndex>=-1&&seconds-begin<.5;
   priorProgress=rolling?currentVerse.Progress:0;
   if(rolling){
    verseStart=now;verseDuration=Clamp((end-begin)*.42,.12,.38);
    leavingVerse.Show(priorVerse.Text,priorVerse.Progress);
    leavingCompact.Show(compactVerse.Text,compactVerse.Progress);
   }
   lineIndex=i;
  }
  double step=rolling?Clamp((now-verseStart)/verseDuration,0,1):1;
  if(step>=1)rolling=false;
  double u=Ease(step);
  string old=i>0?lyrics[i-1].text:rolling?"♪":"";
  if(rolling&&old.Length==0)old="♪";
  priorVerse.Show(old,priorProgress,1-u);
  afterVerse.Show(i+1<lyrics.Length?(lyrics[i+1].text.Length==0?"♪":lyrics[i+1].text):"",0);
  currentVerse.Show(text,progress,u);compactVerse.Show(text,progress,u);
  ArrangeVerseRows(step);
 }
}
