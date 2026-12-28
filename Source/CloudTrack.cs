partial class Desk {
 static string MatchName(string name){
  return Regex.Replace((name??"").Normalize(NormalizationForm.FormKC).ToLowerInvariant(),@"[^\p{L}\p{Nd}]","");
 }
 static bool MatchArtist(string a,string b){
  if(string.IsNullOrWhiteSpace(a)||string.IsNullOrWhiteSpace(b))return false;
  if(MatchName(a)==MatchName(b))return true;
  return Regex.Split(a,@"\s*(?:[,;/&、，]| feat\.? | ft\.? )\s*",RegexOptions.IgnoreCase).Select(MatchName)
   .Intersect(Regex.Split(b,@"\s*(?:[,;/&、，]| feat\.? | ft\.? )\s*",RegexOptions.IgnoreCase).Select(MatchName)).Any(x=>x.Length>0);
 }
 static System.Web.Script.Serialization.JavaScriptSerializer JsonReader(){
  return new System.Web.Script.Serialization.JavaScriptSerializer{MaxJsonLength=2097152,RecursionLimit=48};
 }
 // Read only the local music library. Do not open the browser profile or session store.
 sealed class CloudTrack {
  public string id;public long started;public double duration;public bool? liked;
  public class Artist {public string name{get;set;}}
  public class Song {public string id{get;set;}public string name{get;set;}public Artist[] artists{get;set;}public long playtime{get;set;}public double duration{get;set;}}
  public class EntryId {public string id{get;set;}}
  public class Playlist {public EntryId[] trackIds{get;set;}}
  [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_open_v2(byte[] name,out IntPtr db,int flags,IntPtr vfs);
  [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_prepare16_v2(IntPtr db,[MarshalAs(UnmanagedType.LPWStr)]string query,int bytes,out IntPtr stmt,IntPtr tail);
  [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_step(IntPtr stmt);
  [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern IntPtr sqlite3_column_text16(IntPtr stmt,int col);
  [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_column_bytes16(IntPtr stmt,int col);
  [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_finalize(IntPtr stmt);
  [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_close(IntPtr db);
  [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_bind_text16(IntPtr stmt,int index,[MarshalAs(UnmanagedType.LPWStr)]string value,int size,IntPtr release);
  static IEnumerable<string> Rows(IntPtr db,string query,string target=null){
   IntPtr stmt;
   if(sqlite3_prepare16_v2(db,query,-1,out stmt,IntPtr.Zero)!=0)yield break;
   try{
    if(target!=null&&sqlite3_bind_text16(stmt,1,target,-1,new IntPtr(-1))!=0)yield break;
    int step;
    while((step=sqlite3_step(stmt))==100){
     if(sqlite3_column_bytes16(stmt,0)>4194304)continue;
     var str=Marshal.PtrToStringUni(sqlite3_column_text16(stmt,0));
     if(!string.IsNullOrEmpty(str))yield return str;
    }
    if(step!=101)throw new IOException();
   }finally{sqlite3_finalize(stmt);}
  }
  public static CloudTrack Read(string title,string singer,string path=null){
   if(string.IsNullOrWhiteSpace(title)||string.IsNullOrWhiteSpace(singer))return null;
   var db=IntPtr.Zero;
   try{
    string file=path??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"NetEase\CloudMusic\Library\webdb.dat");
    if(!File.Exists(file)||sqlite3_open_v2(Encoding.UTF8.GetBytes(file+"\0"),out db,1,IntPtr.Zero)!=0)return null;
    string key=MatchName(title);
    var reader=JsonReader();
    CloudTrack result=null;
    foreach(var row in Rows(db,"SELECT jsonStr FROM historyTracks ORDER BY playtime DESC LIMIT 12")
     .Concat(Rows(db,"SELECT jsonStr FROM dbTrack WHERE instr(jsonStr, ?)>0 LIMIT 20",title))){
     var song=reader.Deserialize<Song>(row);
     if(song==null||song.artists==null||string.IsNullOrEmpty(song.id)||MatchName(song.name)!=key||
      !song.artists.Any(a=>a!=null&&MatchArtist(a.name,singer)))continue;
     result=new CloudTrack{id=song.id,started=song.playtime,duration=song.duration*.001};break;
    }
    if(result==null)return null;
    try{
     var lists=Rows(db,@"SELECT p.jsonStr FROM playlistTrackIds p JOIN historyPlaylists h ON p.id=h.id
         WHERE h.jsonStr LIKE '%喜欢的音乐%' ORDER BY h.playtime DESC LIMIT 2").ToArray();
     if(lists.Length==1){
      var list=reader.Deserialize<Playlist>(lists[0]);
      if(list!=null&&list.trackIds!=null&&list.trackIds.All(x=>x!=null&&x.id!=null))result.liked=list.trackIds.Any(x=>x.id==result.id);
     }
    }catch{}
    return result;
   }catch{return null;}
   finally{if(db!=IntPtr.Zero)sqlite3_close(db);}
  }
 }
 static string PlaybackKey{get{return activePlayer+"\n"+current+"\n"+artist;}}
 static string lastClockKey,clockKind="none";
 static long lastStart;
 static bool clockWasPlaying;
 static bool ShowPlayhead{get{return playing&&timelineValid&&(test||clockKind=="smtc"||clockKind=="bar");}}
 static void SetClock(bool precise,double seconds,double length,double speed,CloudTrack cloud){
  string key=PlaybackKey;
  bool changed=key!=lastClockKey;
  double now=runtime.Elapsed.TotalSeconds;
  double previous=baseSeconds+(clockWasPlaying?Math.Max(0,now-anchorTime)*playRate:0);
  if(cloud!=null&&length<=0)length=cloud.duration;
  if(precise){
   clockKind="smtc";
  }else if(!changed&&timelineValid&&(cloud==null||cloud.started==lastStart||cloud.started<=0)){
   seconds=previous;if(length<=0)length=until;
   if(clockKind=="smtc"||clockKind=="bar")clockKind="estimate";
  }else{
   double age=cloud==null?-1:(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()-cloud.started)/1000.0;
   if(playing&&age>=0&&age<length){seconds=age;clockKind="history";}
   else if(playing&&lastClockKey!=null&&changed&&current.Length>0){seconds=0;clockKind="estimate";}
   else{seconds=0;clockKind="none";}
  }
  lastClockKey=key;clockWasPlaying=playing;if(changed||cloud!=null)lastStart=cloud==null?0:cloud.started;
  timelineValid=clockKind!="none";until=length;baseSeconds=Math.Max(0,seconds);playRate=speed;anchorTime=now;
 }
 static bool? ReadHeartName(string name){
  string first=(name??"").Trim().Split(' ')[0].ToLowerInvariant();
  switch(first){
   case "likenumberred":case "likenumber_red":case "liked_number":case "like_number_selected":case "like_number_filled":case "unlike_number":case "liked":case "取消喜欢":case "取消收藏":return true;
   case "likenumber":case "like_number":case "like":case "喜欢":case "收藏":return false;
   default:return null;
  }
 }
 static bool IsHeart(string name){
  return ReadHeartName(name).HasValue;
 }
 // Only inspect siblings of the validated NetEase mini-player, never list rows.
 static string heartProbe="idle";
 static A11y.IUIAutomationElement HeartTarget(Running run,string song,string who,out bool? state){
  state=null;heartProbe="window";
  if(run==null||run.app.id!="cloudmusic"||!run.Valid())return null;
  heartProbe="bar";var bar=GetBar(run,false);if(bar==null||!bar.Valid(run))return null;
  heartProbe="title";var text=new StringBuilder(512);GetWindowText(run.handle,text,text.Capacity);string title,artistName;
  if(!ParseTitle(run.app,text.ToString(),out title,out artistName)||MatchName(title)!=MatchName(song)||!MatchArtist(artistName,who))return null;
  var walk=((A11y.IUIAutomation)new A11y.CUIAutomation()).ControlViewWalker;
  heartProbe="siblings";var p=bar.prev;
  for(int n=0;n<9;n++){
   p=walk.GetPreviousSiblingElement(p);if(p==null||!run.ids.Contains(p.CurrentProcessId))break;
   if(p.CurrentControlType!=50000||!IsHeart(p.CurrentName))continue;
   heartProbe="button";state=ReadHeartName(p.CurrentName);
   var toggle=p.GetCurrentPattern(10015) as A11y.IUIAutomationTogglePattern;
   if(toggle!=null&&(int)toggle.CurrentToggleState<2)state=(int)toggle.CurrentToggleState==1;
   if(!state.HasValue)state=ReadHeartName(p.CurrentHelpText);
   return p;
  }
  return null;
 }
 sealed class MusicData{
  public CloudTrack cloud;public bool? liked;public bool connected;
  public double fraction=double.NaN;public double observedAt;
  public void SetFraction(double f){
   if(f<0||f>1||double.IsNaN(f))return;
   fraction=f;observedAt=runtime.Elapsed.TotalSeconds;
  }
 }
 static double ReadSeekControl(CloudBar bar,Running run){
  if(bar==null||!bar.Valid(run))return double.NaN;
  var automation=(A11y.IUIAutomation)new A11y.CUIAutomation();
  var parent=automation.ControlViewWalker.GetParentElement(bar.center);
  if(parent==null||!run.ids.Contains(parent.CurrentProcessId))return double.NaN;
  var slider=parent.FindFirst(A11y.TreeScope.TreeScope_Children,automation.CreatePropertyCondition(30003,50015));
  if(slider==null||!run.ids.Contains(slider.CurrentProcessId))return double.NaN;
  string identity=slider.CurrentAutomationId+" "+slider.CurrentName;
  if(!Regex.IsMatch(identity,"seek|timeline|playback progress|播放进度",RegexOptions.IgnoreCase)||Regex.IsMatch(identity,"volume|音量",RegexOptions.IgnoreCase))return double.NaN;
  var value=slider.GetCurrentPattern(10003) as A11y.IUIAutomationRangeValuePattern;
  if(value==null||value.CurrentMaximum<=value.CurrentMinimum)return double.NaN;
  return (value.CurrentValue-value.CurrentMinimum)/(value.CurrentMaximum-value.CurrentMinimum);
 }
 static MusicData ReadMusicData(Running run,string song,string singer,bool needClock=false){
  var data=new MusicData{cloud=CloudTrack.Read(song,singer)};
  if(data.cloud!=null)data.liked=data.cloud.liked;
  if(run==null||!Monitor.TryEnter(barGate))return data;
  try{
   bool? state;var target=HeartTarget(run,song,singer,out state);
   if(state.HasValue)data.liked=state;
   data.connected=target!=null&&CloudBar.ActionType(target,false)!=0;
   if(data.connected)heartProbe="ready";
   if(needClock&&target!=null)data.SetFraction(ReadSeekControl(cachedBar,run));
  }catch{}finally{Monitor.Exit(barGate);}
  if(needClock&&double.IsNaN(data.fraction))data.SetFraction(SeekBar.Read(run,song,singer));
  return data;
 }
 static void ApplyMusicTime(bool timed,double seconds,double length,double speed,MusicData data){
  if(length<=0&&data!=null&&data.cloud!=null)length=data.cloud.duration;
  if(!timed&&data!=null&&length>0&&!double.IsNaN(data.fraction)){
   double sample=data.fraction*length+(playing?(runtime.Elapsed.TotalSeconds-data.observedAt)*speed:0);
   SetClock(true,Clamp(sample,0,length),length,speed,data.cloud);clockKind="bar";
  }else SetClock(timed,seconds,length,speed,data==null?null:data.cloud);
 }
 static bool? favorite;
 static bool favoriteAvailable,favoriteBusy;
 static string favoriteKey;
 static void SetFavorite(MusicData data){
  favoriteKey=PlaybackKey;favorite=data==null?null:data.liked;favoriteAvailable=data!=null&&data.connected;
  PaintHearts();
 }
 static bool SendHeart(Running run,string song,string singer,bool? expected,long deadline){
  if(run==null||!Monitor.TryEnter(barGate,550))return false;
  try{
   bool? state;var heart=HeartTarget(run,song,singer,out state);
   if(heart==null)return false;
   if(!state.HasValue&&expected.HasValue){
    var meta=CloudTrack.Read(song,singer);if(meta!=null)state=meta.liked;
   }
   if(expected.HasValue&&state!=expected)return false;
   if(runtime.ElapsedMilliseconds>deadline||done||current!=song||artist!=singer||activePlayer!=run.app.id||!run.Valid())return false;
   return CloudBar.ActionType(heart,true)!=0;
  }finally{Monitor.Exit(barGate);}
 }
 static async void FavoriteClick(){
  if(test||done||favoriteBusy||transportBusy||favoriteKey!=PlaybackKey)return;
  if(!favoriteAvailable||!favorite.HasValue){Notice(L("暂时无法确认收藏状态，请打开播放器主窗口。"));return;}
  var run=fallback;string key=PlaybackKey,song=current,singer=artist;bool? before=favorite;
  favoriteBusy=true;PaintHearts();
  try{
   long deadline=runtime.ElapsedMilliseconds+1600;
   var op=System.Threading.Tasks.Task.Run(()=>SendHeart(run,song,singer,before,deadline));
   if(await System.Threading.Tasks.Task.WhenAny(op,System.Threading.Tasks.Task.Delay(2100))!=op){
    ObserveLateResult(op);Notice(L("未能确认收藏变更，请在播放器中查看。"));return;
   }
   if(!await op){Notice(L("未能确认收藏变更，请在播放器中查看。"));return;}
   for(int i=0;i<4;i++){
    await System.Threading.Tasks.Task.Delay(300+i*210);
    if(done||key!=PlaybackKey||cfg.Mode!=0)return;
    var read=await System.Threading.Tasks.Task.Run(()=>ReadMusicData(run,song,singer));
    if(done||key!=PlaybackKey||cfg.Mode!=0)return;
    SetFavorite(read);
    if(favorite.HasValue&&favorite!=before)return;
   }
   Notice(L("未能确认收藏变更，请在播放器中查看。"));
  }catch{Notice(L("未能确认收藏变更，请在播放器中查看。"));}
  finally{favoriteBusy=false;if(!done){PaintHearts();MediaUpdate();}}
 }
}
