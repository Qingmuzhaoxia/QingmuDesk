partial class Desk{
 // Read per-application peak meters on the default output. No recording.
 [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Endpoints{void Enum(int flow,uint state,out Outputs outputs);void Default(int flow,int role,out Device endpoint);}
 [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Device{
  void Activate(ref Guid id,uint context,IntPtr data,[MarshalAs(UnmanagedType.IUnknown)]out object manager);
  void PropertyStore();
  void GetId([MarshalAs(UnmanagedType.LPWStr)]out string id);
 }
 [ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Sessions{void Control();void Volume();void Enumerate(out SessionList list);}
 [ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface SessionList{void Count(out int count);void Get(int index,[MarshalAs(UnmanagedType.IUnknown)]out object control);}
 [ComImport,Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface AudioControl{
  void State(out int state);void Name();void SetName();void Icon();void SetIcon();void Group();void SetGroup();
  void Register();void Unregister();void Identifier();void Instance();void Pid(out int pid);
 }
 [ComImport,Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface MeterInfo{void Peak(out float peak);}
 static void ReadMeters(Dictionary<int,Running> byPid){
  if(byPid.Count==0)return;
  object en=null,mgr=null;Device endpoint=null;SessionList list=null;
  try{
   en=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
   ((Endpoints)en).Default(0,1,out endpoint);
   var iid=typeof(Sessions).GUID;endpoint.Activate(ref iid,23,IntPtr.Zero,out mgr);
   ((Sessions)mgr).Enumerate(out list);int n;list.Count(out n);
   for(int i=0;i<n;i++){
    object obj=null;
    try{
     list.Get(i,out obj);var s=(AudioControl)obj;int id,state;s.Pid(out id);
     Running r;if(!byPid.TryGetValue(id,out r))continue;
     s.State(out state);if(state!=1)continue;
     r.hasAudio=true;float peak;((MeterInfo)obj).Peak(out peak);r.audible|=peak>.00002f;
    }catch{}finally{ReleaseCom(obj);}
   }
  }catch{}finally{ReleaseCom(list);ReleaseCom(mgr);ReleaseCom(endpoint);ReleaseCom(en);}
 }
 static List<Running> FindRunning(){
  var byPid=new Dictionary<int,Running>();var list=new List<Running>();
  int front;GetWindowThreadProcessId(Native.GetForegroundWindow(),out front);
  var byName=new Dictionary<string,Player>(StringComparer.OrdinalIgnoreCase);
  foreach(var p in known)foreach(string exe in p.files)byName[exe]=p;
  foreach(var proc in Process.GetProcesses()){
   try{
    Player def;if(!byName.TryGetValue(proc.ProcessName,out def))continue;
    var r=list.FirstOrDefault(a=>a.app==def);
    if(r==null){r=new Running{app=def};list.Add(r);}
    byPid[proc.Id]=r;r.ids.Add(proc.Id);
    if(def.icon==null)try{LoadBadge(def,proc.MainModule.FileName);}catch{}
    if(proc.MainWindowHandle!=IntPtr.Zero&&(r.handle==IntPtr.Zero||proc.Id==front)){
     r.owner=proc.Id;r.handle=proc.MainWindowHandle;r.title=proc.MainWindowTitle;
    }
   }catch{}finally{proc.Dispose();}
  }
  ReadMeters(byPid);foreach(var run in list)RestoreCloudWindow(run);return list;
 }
 static bool ParseTitle(Player app,string title,out string song,out string singer){
  song=singer="";if(string.IsNullOrWhiteSpace(title)||title.Length>320)return false;
  string t=title.Trim();
  foreach(string name in new[]{app.name,app.id,"QQ 音乐","Soda Music"}){
   foreach(var sep in new[]{" - "," | "," – "," — "}){
    if(t.EndsWith(sep+name,StringComparison.OrdinalIgnoreCase))t=t.Substring(0,t.Length-name.Length-sep.Length).Trim();
    if(t.StartsWith(name+sep,StringComparison.OrdinalIgnoreCase))t=t.Substring(name.Length+sep.Length).Trim();
   }
  }
  var m=Regex.Match(t,@"^(.+?)\s+[-–—]\s+(.+)$");if(!m.Success)return false;
  song=m.Groups[1].Value.Trim();singer=m.Groups[2].Value.Trim();
  if(app.id=="spotify"){var swap=song;song=singer;singer=swap;}
  return song.Length>0&&singer.Length>0;
 }
 class Candidate{
  public string id;public Running run;public MediaSession source;
  public bool live,system;
 }
 // Only a transition into playback takes priority over a paused choice.
 sealed class PlayerFollow {
  string last="";
  HashSet<string> previous=new HashSet<string>();
  List<int> lastPids=new List<int>();
  HashSet<string> seenProcess=new HashSet<string>();
  public Candidate Choose(List<Candidate> input){
   foreach(var c in input)if(c.run!=null)seenProcess.Add(c.id);
   // Windows can keep a closed player's old media session around.
   var all=input.Where(c=>(c.run!=null||!seenProcess.Contains(c.id))&&known.Any(k=>k.id==c.id))
    .OrderBy(c=>Array.FindIndex(known,k=>k.id==c.id))
    .ThenByDescending(c=>c.live).ThenByDescending(c=>c.system)
    .GroupBy(c=>c.id).Select(g=>g.First()).ToList();
   var kept=all.FirstOrDefault(c=>c.id==last);
   if(kept==null||(lastPids.Count>0&&(kept.run==null||!kept.run.ids.Any(lastPids.Contains)))){
    previous.Remove(last);last="";kept=null;lastPids.Clear();
   }
   var live=all.Where(c=>c.live).ToList();
   var pick=live.FirstOrDefault(c=>!previous.Contains(c.id))
    ??live.FirstOrDefault(c=>c==kept)??live.FirstOrDefault()??kept??all.FirstOrDefault();
   previous=new HashSet<string>(live.Select(c=>c.id));
   if(pick!=null&&pick.live){
    last=pick.id;lastPids=pick.run==null?new List<int>():new List<int>(pick.run.ids);
   }
   return pick;
  }
 }
 static PlayerFollow follow=new PlayerFollow();
 static Dictionary<string,double> heard=new Dictionary<string,double>();
 static Running fallback;static bool reportedPlay;
 static string DisplayPlayer(string id){var p=known.FirstOrDefault(x=>x.id==id);return p==null?L("系统媒体"):p.name;}
 static async void MediaUpdate(){
  if(mediaBusy||test||done||!cfg.Island)return;
  mediaBusy=true;int rev=mediaRevision;string before=activePlayer,oldMode=Mode,oldTransport=transportPath;
  string oldClock=clockKind,oldSeek=SeekBar.reason;bool oldAvailable=favoriteAvailable;
  try{
   var list=new List<Candidate>();
   var scan=System.Threading.Tasks.Task.Run(()=>FindRunning());
   try{
    if(media==null)media=await MediaManager.RequestAsync();
    var focus=media.GetCurrentSession();
    string primary=focus==null?"":focus.SourceAppUserModelId;
    foreach(var s in media.GetSessions()){
     try{
      string app=s.SourceAppUserModelId;
      var def=known.FirstOrDefault(p=>p.Matches(app));
      if(def==null)continue;
      var info=s.GetPlaybackInfo();
      if(info==null||info.PlaybackStatus==Playback.Closed)continue;
      list.Add(new Candidate{id=def.id,source=s,live=info.PlaybackStatus==Playback.Playing,system=app==primary});
     }catch{}
    }
   }catch{media=null;}
   opened=await scan;
   if(done||rev!=mediaRevision||!cfg.Island)return;
   if(cfg.Mode==0&&!list.Any(c=>c.id=="cloudmusic")){
    var netease=opened.FirstOrDefault(x=>x.app.id=="cloudmusic");
    if(netease!=null){
     var query=System.Threading.Tasks.Task.Run(()=>ReadBar(netease));
     await System.Threading.Tasks.Task.WhenAny(query,System.Threading.Tasks.Task.Delay(400));
    }
   }
   if(done||rev!=mediaRevision||!cfg.Island)return;
   double now=runtime.Elapsed.TotalSeconds;
   foreach(var r in opened){
    if(list.Any(c=>c.id==r.app.id)){
     foreach(var c in list.Where(c=>c.id==r.app.id))c.run=r;
     continue;
    }
    if(r.audible||RecentSound(r.app.id))heard[r.app.id]=now;
    double last;
    bool live=r.audible||RecentSound(r.app.id)||(r.hasAudio&&heard.TryGetValue(r.app.id,out last)&&now-last<1.1);
    list.Add(new Candidate{id=r.app.id,run=r,live=r.barPlaying??live});
   }
   foreach(var id in heard.Keys.Where(id=>!opened.Any(r=>r.app.id==id)).ToArray())heard.Remove(id);
   var pick=follow.Choose(list);
   if(cfg.Mode!=0)return;
   var source=pick==null?null:pick.source;
   Windows.Storage.Streams.IRandomAccessStreamReference thumbnail=null;
   string song="",who="";double length=0,seconds=0,speed=1;bool timed=false;
   if(source!=null){
    try{
     var props=await source.TryGetMediaPropertiesAsync();
     song=props.Title??"";who=props.Artist??"";thumbnail=props.Thumbnail;
    }catch{}
    try{
     var pos=source.GetTimelineProperties();var info=source.GetPlaybackInfo();
     speed=info!=null&&info.PlaybackRate.HasValue?Clamp(info.PlaybackRate.Value,.1,4):1;
     length=(pos.EndTime-pos.StartTime).TotalSeconds;seconds=(pos.Position-pos.StartTime).TotalSeconds;
     double age=(DateTimeOffset.UtcNow-pos.LastUpdatedTime).TotalSeconds;
     timed=seconds>=0&&(length>0||seconds>0)&&age>=-1&&age<86400;
     if(timed&&pick.live&&age>0)seconds+=age*speed;
     if(length>0&&seconds>length+1)timed=false;
    }catch{timed=false;}
   }
   if(done||rev!=mediaRevision||cfg.Mode!=0)return;
   var run=pick==null?null:pick.run;
   if(run!=null&&string.IsNullOrWhiteSpace(song))ParseTitle(run.app,run.title,out song,out who);
   MusicData data=null;
   if(pick!=null&&pick.id=="cloudmusic"&&song.Length!=0){
    bool needClock=!timed&&(cfg.MusicTime||cfg.Lyrics||cfg.LyricRow);
    var probe=System.Threading.Tasks.Task.Run(()=>ReadMusicData(run,song,who,needClock));
    if(await System.Threading.Tasks.Task.WhenAny(probe,System.Threading.Tasks.Task.Delay(550))==probe)data=await probe;
    if(done||rev!=mediaRevision||cfg.Mode!=0||!cfg.Island)return;
   }
   session=source;fallback=run;
   transportPath=source!=null?"smtc":run==null?"idle":run.barConnected?"cloud-bar":run.app.id=="cloudmusic"?"waiting":"window";
   activePlayer=pick==null?"":pick.id;
   current=song;artist=who;playing=pick!=null&&pick.live;
   UpdateArt(thumbnail);
   RouteMeter(activePlayer,run,source!=null&&!playing);
   ApplyMusicTime(timed,seconds,length,speed,data);
   if(!favoriteBusy||favoriteKey!=PlaybackKey)SetFavorite(data);
   LoadLyrics();
   Mode=pick==null?"idle":source!=null?"session":song!=""?"title":"open";
   playerHint=pick==null?"点左侧音符选择音乐软件":
    playing?"正在播放":source!=null||(run!=null&&run.barPlaying.HasValue)?"已暂停":song!=""?"未检测到播放":"已打开";
  }catch{
   if(rev==mediaRevision)Mode="offline";
  }finally{
   mediaBusy=false;
   if(!done&&cfg.Mode==0&&island!=null){
    if(rev!=mediaRevision)MediaUpdate();
    else{
     RefreshIsland();
     bool changed=before!=activePlayer||oldMode!=Mode||reportedPlay!=playing||oldTransport!=transportPath;
     if(changed){reportedPlay=playing;if(pickerOpen)RenderPlayers();}
     if(changed||oldClock!=clockKind||oldSeek!=SeekBar.reason||oldAvailable!=favoriteAvailable)Status();
    }
   }
  }
 }
}
