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
 // Keep the lyric clock independent of the two visual playback indicators.
 static bool ShowPlayhead{get{return cfg.MusicTime&&playing&&timelineValid&&(test||clockKind=="smtc"||clockKind=="bar");}}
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
  // The player exposes SVG names as well as localized action labels. Match
  // whole names, never partial matches such as heartbeat, playlist or collect.
  string token=Regex.Split((name??"").Trim(),@"[\s（(]")[0].Replace("_","").Replace("-","").ToLowerInvariant();
  switch(token){
   case "likenumberred":case "likerednumber":case "likednumber":case "likenumberselected":
   case "likenumberactive":case "likenumberfilled":case "unlikenumber":case "likered":
   case "liked":case "unlike":case "取消喜欢":case "取消喜歡":case "取消收藏":case "已喜欢":case "已喜歡":return true;
   case "likenumber":case "like":case "喜欢":case "喜歡":case "收藏":return false;
   default:return null;
  }
 }
 static bool IsHeart(string name){return ReadHeartName(name).HasValue;}
 static bool? HeartState(string label,string icon,string aria,string help){
  var primary=ReadHeartName(label);var glyph=ReadHeartName(icon);
  if(!primary.HasValue&&!glyph.HasValue)return null;
  var flag=Regex.Match(aria??"",@"(?:^|[;\s])(?:pressed|checked)=(true|false)(?:$|[;\s])",RegexOptions.IgnoreCase);
  if(flag.Success)return string.Equals(flag.Groups[1].Value,"true",StringComparison.OrdinalIgnoreCase);
  // Some builds retain the button's generic name after replacing its icon.
  if(glyph==true||primary==true||ReadHeartName(help)==true)return true;
  return false;
 }
 static bool SameCloudSong(Running run,string song,string singer){
  if(run==null||run.app.id!="cloudmusic"||!run.Valid())return false;
  var text=new StringBuilder(512);GetWindowText(run.handle,text,text.Capacity);string title,who;
  return ParseTitle(run.app,text.ToString(),out title,out who)&&MatchName(title)==MatchName(song)&&MatchArtist(who,singer);
 }
 // Only inspect siblings of the validated NetEase mini-player, never list rows.
 static string heartProbe="idle",heartResult="idle";
 static A11y.IUIAutomationElement HeartTarget(Running run,string song,string who,out bool? state,bool force=false){
  state=null;heartProbe="title";if(!SameCloudSong(run,song,who))return null;
  heartProbe="bar";var bar=GetBar(run,force);if(bar==null||!bar.Valid(run))return null;
  var walk=((A11y.IUIAutomation)new A11y.CUIAutomation()).ControlViewWalker;
  heartProbe="siblings";var p=bar.prev;
  for(int n=0;n<9;n++){
   p=walk.GetPreviousSiblingElement(p);if(p==null||!run.ids.Contains(p.CurrentProcessId))break;
   int kind=p.CurrentControlType;if(kind!=50000&&kind!=50002)continue;
   string label=p.CurrentName,icon=null;
   var child=walk.GetFirstChildElement(p);
   if(child!=null&&child.CurrentControlType==50006&&run.ids.Contains(child.CurrentProcessId))icon=child.CurrentName;
   if(!IsHeart(label)&&!IsHeart(icon))continue;
   heartProbe="button";
   state=HeartState(label,icon,p.CurrentAriaProperties,p.CurrentHelpText);
   var toggle=p.GetCurrentPattern(10015) as A11y.IUIAutomationTogglePattern;
   if(toggle!=null){
    int value=(int)toggle.CurrentToggleState;
    state=value==2?(bool?)null:value==1;
   }
   return p;
  }
  return null;
 }
 static bool HeartAction(A11y.IUIAutomationElement heart,bool invoke){
  if(heart==null||heart.CurrentIsEnabled==0)return false;
  var toggle=heart.GetCurrentPattern(10015) as A11y.IUIAutomationTogglePattern;
  if(toggle==null)return CloudBar.ActionType(heart,invoke)!=0;
  if(invoke)toggle.Toggle();
  return true;
 }
 sealed class MusicData{
  public CloudTrack cloud;public bool? liked;public bool connected,liveHeart;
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
 static MusicData ReadMusicData(Running run,string song,string singer,bool needClock=false,bool heartOnly=false){
  // A local playlist snapshot can be incomplete or older than this click.
  // Never let it acknowledge a command or enable a button on its own.
  var data=new MusicData{cloud=heartOnly||test?null:CloudTrack.Read(song,singer)};
  if(data.cloud!=null)data.liked=data.cloud.liked;
  if(run==null||!Monitor.TryEnter(barGate))return data;
  try{
   bool? state;var target=HeartTarget(run,song,singer,out state);
   if(target!=null){data.liked=state;data.liveHeart=state.HasValue;}
   data.connected=data.liveHeart&&HeartAction(target,false);
   if(data.connected)heartProbe="ready";
   if(needClock&&target!=null)data.SetFraction(ReadSeekControl(cachedBar,run));
  }catch{cachedBar=null;retryBarAt=0;heartProbe="reconnect";}finally{Monitor.Exit(barGate);}
  // On cold start Chromium may not expose the minibar until restored.
  // Permit a connection attempt, but SendHeart still requires a live match.
  if(!heartOnly&&!data.connected&&run.Valid()&&(IsIconic(run.handle)||!Native.IsWindowVisible(run.handle))
    &&SameCloudSong(run,song,singer))data.connected=true;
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
 static bool favoriteFromPlayer;
 static void SetFavorite(MusicData data){
  bool keepLive=favoriteFromPlayer&&favoriteKey==PlaybackKey&&data!=null&&!data.liveHeart&&data.connected;
  if(!keepLive){favorite=data==null?null:data.liked;favoriteFromPlayer=data!=null&&data.liveHeart;}
  favoriteKey=PlaybackKey;favoriteAvailable=data!=null&&data.connected;
  PaintHearts();
 }
 // A minimized NetEase window can report an enabled button yet reject
 // Invoke. Wake only the verified player for a deliberate heart click.
 static HeartWindow pendingHeartWindow;
 sealed class HeartWindow : IDisposable {
  [StructLayout(LayoutKind.Sequential)] struct Placement {
   public int size,flags,show;public Pt min,max;public Native.Box normal;
  }
  [DllImport("user32.dll")]static extern bool GetWindowPlacement(IntPtr w,ref Placement p);
  [DllImport("user32.dll")]static extern bool SetWindowPlacement(IntPtr w,ref Placement p);
  readonly Running run;readonly IntPtr hwnd;
  bool opened,hidden,minimized;Placement original;
  public HeartWindow(Running r){run=r;hwnd=r==null?IntPtr.Zero:r.handle;}
  public async System.Threading.Tasks.Task<bool> Prepare(string song,string singer){
   if(!SameCloudSong(run,song,singer)||hwnd!=run.handle)return false;
   hidden=!Native.IsWindowVisible(hwnd);minimized=IsIconic(hwnd);
   if(!hidden&&!minimized)return true;
   original.size=Marshal.SizeOf(typeof(Placement));
   if(!GetWindowPlacement(hwnd,ref original)||(Style(hwnd,-20)&8)!=0)return false; // preserve always-on-top windows
   const int keepSizePositionAndFocus=0x0013|0x0200|0x4000;
   // HWND_BOTTOM followed by SW_SHOWNOACTIVATE keeps the active app in front.
   if(!Native.SetWindowPos(hwnd,new IntPtr(1),0,0,0,0,keepSizePositionAndFocus))return false;
   opened=Native.ShowWindowAsync(hwnd,4);
   if(!opened)return false;
   for(int i=0;i<15;i++){
    await System.Threading.Tasks.Task.Delay(60);
    if(done||!run.Valid()||hwnd!=run.handle)return false;
    if(Native.IsWindowVisible(hwnd)&&!IsIconic(hwnd)){
     if(Native.GetForegroundWindow()!=hwnd)Native.SetWindowPos(hwnd,new IntPtr(1),0,0,0,0,keepSizePositionAndFocus);
     await System.Threading.Tasks.Task.Delay(150);
     return SameCloudSong(run,song,singer);
    }
   }
   return false;
  }
  public void Dispose(){
   if(!opened||hwnd!=run.handle||!run.Valid())return;
   opened=false;
   // Respect manual activation and any new modal dialog owned by this player.
   int pid;GetWindowThreadProcessId(Native.GetForegroundWindow(),out pid);
   if((!test&&run.ids.Contains(pid))||!Native.IsWindowVisible(hwnd)||IsIconic(hwnd))return;
   if(minimized){
    original.show=7; // SW_SHOWMINNOACTIVE. Retain WPF_RESTORETOMAXIMIZED.
    original.flags|=4; // WPF_ASYNCWINDOWPLACEMENT
    if(!SetWindowPlacement(hwnd,ref original))Native.ShowWindowAsync(hwnd,7);
   }
   if(hidden)Native.ShowWindowAsync(hwnd,0);
  }
 }
 static bool SendHeart(Running run,string song,string singer,bool? expected,long deadline){
  if(run==null||!expected.HasValue||!Monitor.TryEnter(barGate,650))return false;
  try{
   bool? state;var heart=HeartTarget(run,song,singer,out state,true);
   if(heart==null||state!=expected||!SameCloudSong(run,song,singer))return false;
   if(runtime.ElapsedMilliseconds>deadline||done||current!=song||artist!=singer||activePlayer!=run.app.id)return false;
   return HeartAction(heart,true);
  }finally{Monitor.Exit(barGate);}
 }
 static bool FavoriteSession(string key){
  return !done&&cfg.Island&&cfg.Mode==0&&key==PlaybackKey;
 }
 static bool HeartConfirmed(MusicData sample,bool before){
  return sample!=null&&sample.liveHeart&&sample.liked==!before;
 }
 static async System.Threading.Tasks.Task<bool> ConfirmHeart(Running run,string song,string singer,string key,bool before){
  // Poll only the live button. Never send a second toggle after a timeout.
  foreach(int delay in new[]{140,240,420,650,900,1100,1300}){
   await System.Threading.Tasks.Task.Delay(delay);
   if(!FavoriteSession(key))return false;
   var read=System.Threading.Tasks.Task.Run(()=>ReadMusicData(run,song,singer,false,true));
   if(await System.Threading.Tasks.Task.WhenAny(read,System.Threading.Tasks.Task.Delay(850))!=read)continue;
   var sample=await read;
   if(!FavoriteSession(key))return false;
   if(HeartConfirmed(sample,before)){SetFavorite(sample);return true;}
  }
  return false;
 }
 static async void FavoriteClick(){
  if(test||done||!cfg.Island||cfg.Mode!=0||favoriteBusy||transportBusy||favoriteKey!=PlaybackKey)return;
  if(!favoriteAvailable){Notice(L("暂时无法确认收藏状态，请打开播放器主窗口。"));return;}
  var run=fallback;string key=PlaybackKey,song=current,singer=artist;bool? requested=favorite;
  favoriteBusy=true;heartResult="preparing";PaintHearts();
  var window=pendingHeartWindow=new HeartWindow(run);
  try{
   if(!await window.Prepare(song,singer)||!FavoriteSession(key)){
    heartResult="unavailable";
    if(FavoriteSession(key))Notice(L("暂时无法确认收藏状态，请打开播放器主窗口。"));
    return;
   }
   if(!requested.HasValue){
    // Unknown state: reconnect and show the real heart first. Do not toggle blindly.
    var snapshot=await System.Threading.Tasks.Task.Run(()=>ReadMusicData(run,song,singer,false,true));
    if(!FavoriteSession(key))return;
    if(snapshot.liveHeart){SetFavorite(snapshot);heartResult="reconnected";}
    else {heartResult="unknown";Notice(L("暂时无法确认收藏状态，请打开播放器主窗口。"));}
    return;
   }
   bool before=requested.Value;
   heartResult="sending";
   long deadline=runtime.ElapsedMilliseconds+1800;
   var op=System.Threading.Tasks.Task.Run(()=>SendHeart(run,song,singer,before,deadline));
   if(await System.Threading.Tasks.Task.WhenAny(op,System.Threading.Tasks.Task.Delay(2200))==op){
    if(!await op){
     heartResult="not-sent";
     if(FavoriteSession(key))Notice(L("暂时无法确认收藏状态，请打开播放器主窗口。"));
     return;
    }
   }else ObserveLateResult(op);
   if(!FavoriteSession(key)){heartResult="changed";return;}
   heartResult="checking";
   if(await ConfirmHeart(run,song,singer,key,before)){heartResult="confirmed";return;}
   if(!FavoriteSession(key)){heartResult="changed";return;}
   heartResult="unconfirmed";
   Notice(L("未能确认收藏变更，请在播放器中查看。"));
  }catch(Exception ex){
   heartResult=heartResult+"-error-"+ex.HResult.ToString("X8");
   if(FavoriteSession(key))Notice(L("播放器未响应，请检查音乐软件是否仍在运行。"));
  }
  finally{
   window.Dispose();pendingHeartWindow=null;favoriteBusy=false;
   if(!done){mediaRevision++;PaintHearts();MediaUpdate();Status();}
  }
 }
}
