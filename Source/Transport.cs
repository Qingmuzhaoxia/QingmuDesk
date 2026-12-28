partial class Desk{
 // Native playback bar in NetEase Cloud Music 3.x. Use its accessibility
 // actions from a worker thread. No focus changes, coordinates or key injection.
 sealed class CloudBar{
  public A11y.IUIAutomationElement prev,center,next;
  public int pid;public IntPtr handle;
  public bool? Playing(){
   string state=(center.CurrentName??"").Trim().ToLowerInvariant();
   if(state=="play"||state=="播放"||state=="继续播放")return false;
   if(state=="pause"||state=="暂停")return true;
   return null;
  }
  public bool Valid(Running target){
   return target.Valid()&&target.owner==pid&&target.handle==handle&&center.CurrentAutomationId=="btn_pc_minibar_play"
    &&target.ids.Contains(center.CurrentProcessId)&&prev!=null&&next!=null
    &&target.ids.Contains(prev.CurrentProcessId)&&target.ids.Contains(next.CurrentProcessId)
    &&prev.CurrentName=="pre"&&next.CurrentName=="next";
  }
  public static CloudBar Connect(Running r){
   if(r==null||r.app.id!="cloudmusic"||!r.Valid())return null;
   var ui=(A11y.IUIAutomation)new A11y.CUIAutomation();
   var root=ui.ElementFromHandle(r.handle);
   if(root==null||root.CurrentProcessId!=r.owner)return null;
   var anchor=root.FindFirst(A11y.TreeScope.TreeScope_Descendants,ui.CreatePropertyCondition(30011,"btn_pc_minibar_play"));
   if(anchor==null)return null;
   var walk=ui.ControlViewWalker;
   var bar=new CloudBar{pid=r.owner,handle=r.handle,center=anchor,
    prev=walk.GetPreviousSiblingElement(anchor),next=walk.GetNextSiblingElement(anchor)};
   return bar.Valid(r)?bar:null;
  }
  public static int ActionType(A11y.IUIAutomationElement el,bool invoke){
   if(el.CurrentIsEnabled==0)return 0;
   var action=el.GetCurrentPattern(10000) as A11y.IUIAutomationInvokePattern;
   if(action!=null){if(invoke)action.Invoke();return 1;}
   var legacy=el.GetCurrentPattern(10018) as A11y.IUIAutomationLegacyIAccessiblePattern;
   if(legacy==null)return 0;
   if(invoke)legacy.DoDefaultAction();
   return 2;
  }
  public bool Press(Running target,int command){
   if(!Valid(target))return false;
   return ActionType(command<0?prev:command>0?next:center,true)!=0;
  }
 }
 static readonly object barGate=new object();
 static CloudBar cachedBar;
 static long retryBarAt;
 static CloudBar GetBar(Running r,bool force){
  if(r==null||r.app.id!="cloudmusic"||!r.Valid())return null;
  if(cachedBar!=null){
   try{if(cachedBar.Valid(r))return cachedBar;}catch{}
   cachedBar=null;barChecked=false;retryBarAt=0;
  }
  if(!force&&runtime.ElapsedMilliseconds<retryBarAt)return null;
  retryBarAt=runtime.ElapsedMilliseconds+5000;
  cachedBar=CloudBar.Connect(r);return cachedBar;
 }
 // Keep using the same verified player window while it is in the tray.
 static IntPtr lastCloudWindow;
 static int lastCloudOwner;
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr window,StringBuilder title,int length);
 delegate bool VisitPlayerWindow(IntPtr window,IntPtr state);
 [DllImport("user32.dll")]static extern bool EnumWindows(VisitPlayerWindow visit,IntPtr state);
 static long probeAt;
 static void FindTrayPlayer(Running r){
  // MainWindowHandle excludes a window hidden in the notification area.
  // Inspect titles only for known player PIDs. Actions still require a
  // matching playback bar and validated window/element owners.
  if(runtime.ElapsedMilliseconds<probeAt)return;
  probeAt=runtime.ElapsedMilliseconds+4000;
  int best=0;
  EnumWindows((h,state)=>{
   int pid;if(GetWindowThreadProcessId(h,out pid)==0||!r.ids.Contains(pid))return true;
   var buf=new StringBuilder(321);if(GetWindowText(h,buf,buf.Capacity)==0)return true;
   string text=buf.ToString(),song,who;
   int score=ParseTitle(r.app,text,out song,out who)?4:(text==r.app.name?1:0);
   if(score==0)return true;
   Native.Box box;
   if(Native.GetWindowRect(h,out box)&&box.right-box.left>=600&&box.bottom-box.top>=300)score+=2;
   if(score>best){r.handle=h;r.owner=pid;r.title=text;best=score;}
   return true;
  },IntPtr.Zero);
  if(r.Valid()){lastCloudWindow=r.handle;lastCloudOwner=r.owner;}
 }
 static void RestoreCloudWindow(Running r){
  if(r==null||r.app.id!="cloudmusic")return;
  if(r.Valid()){lastCloudWindow=r.handle;lastCloudOwner=r.owner;return;}
  int pid;
  if(lastCloudWindow==IntPtr.Zero||!r.ids.Contains(lastCloudOwner)||
     GetWindowThreadProcessId(lastCloudWindow,out pid)==0||pid!=lastCloudOwner){FindTrayPlayer(r);return;}
  r.handle=lastCloudWindow;r.owner=pid;
  var buf=new StringBuilder(321);GetWindowText(r.handle,buf,buf.Capacity);r.title=buf.ToString();
 }
 static void ReadBar(Running r){
  if(r==null||r.app.id!="cloudmusic"||!Monitor.TryEnter(barGate))return;
  try{
   var bar=GetBar(r,false);if(bar==null)return;
   r.barPlaying=bar.Playing();r.barConnected=true;
   if(!barChecked){
    barActions=CloudBar.ActionType(bar.prev,false)+"-"+CloudBar.ActionType(bar.center,false)+"-"+CloudBar.ActionType(bar.next,false);
    barChecked=true;
   }
  }catch{cachedBar=null;}finally{Monitor.Exit(barGate);}
 }
 static bool barChecked;
 static string barActions="unknown";
 static string transportPath="idle",lastCommand="none";
 static bool transportBusy;
 static long commandTimestamp=-1000;
 // A successful or indeterminate delivery must never be repeated: a second
 // toggle would immediately undo the user's click.
 static async System.Threading.Tasks.Task<bool> SendSession(MediaSession target,int n){
  var info=target.GetPlaybackInfo();
  if(info==null||info.PlaybackStatus==Playback.Closed)return false;
  var c=info.Controls;
  if(n<0)return c.IsPreviousEnabled && await target.TrySkipPreviousAsync();
  if(n>0)return c.IsNextEnabled && await target.TrySkipNextAsync();
  bool pause=info.PlaybackStatus==Playback.Playing;
  if(pause&&c.IsPauseEnabled)return await target.TryPauseAsync();
  if(!pause&&c.IsPlayEnabled)return await target.TryPlayAsync();
  return c.IsPlayPauseToggleEnabled && await target.TryTogglePlayPauseAsync();
 }
 static bool SendWindow(Running r,int n,long deadline){
  if(r==null||!r.Valid())return false;
  if(r.app.id=="cloudmusic"){
   if(!Monitor.TryEnter(barGate,950))return false;
   try{
    var bar=GetBar(r,true);
    if(bar!=null&&runtime.ElapsedMilliseconds<deadline&&(!done||test))return bar.Press(r,n);
   }finally{Monitor.Exit(barGate);}
   return false;
  }
  int command=n==0?14:n<0?12:11;
  return PostMessage(r.handle,0x319,r.handle,new IntPtr(command<<16));
 }
 static async System.Threading.Tasks.Task<bool> DispatchTransport(int n,string id,MediaSession selectedSession,Running target){
  if(id==""||n< -1||n>1)return false;
  long deadline=runtime.ElapsedMilliseconds+2000;
  if(selectedSession!=null&&known.Any(p=>p.id==id&&p.Matches(selectedSession.SourceAppUserModelId))){
   if(await SendSession(selectedSession,n)){lastCommand="smtc";return true;}
  }
  if(runtime.ElapsedMilliseconds>=deadline||target==null||target.app.id!=id||!target.Valid()||(!test&&activePlayer!=id))return false;
  bool sent=await System.Threading.Tasks.Task.Run(()=>SendWindow(target,n,deadline));
  if(sent)lastCommand=id=="cloudmusic"?"cloud-bar":"window";
  return sent;
 }
 static async void ObserveLateResult(System.Threading.Tasks.Task<bool> pending){
  try{await pending;}catch{}
 }
 static async void MediaButton(int n){
  if(test||done||transportBusy||runtime.ElapsedMilliseconds-commandTimestamp<170)return;
  string id=activePlayer;
  if(id==""){Expand(true);SetPicker(true);return;}
  var active=session;var target=fallback;
  transportBusy=true;commandTimestamp=runtime.ElapsedMilliseconds;
  try{
   var op=DispatchTransport(n,id,active,target);
   var completed=await System.Threading.Tasks.Task.WhenAny(op,System.Threading.Tasks.Task.Delay(2200));
   if(completed!=op){
    lastCommand="timeout";
    Notice(LF("{0} 暂未响应，已停止重复发送。",DisplayPlayer(id)));
    ObserveLateResult(op);return;
   }
   if(!await op){
    lastCommand="unavailable";
    Notice(id=="cloudmusic"?L("未连接到网易云播放栏。请打开网易云主窗口，或在其设置中开启 SMTC。"):LF("{0} 暂时无法执行该操作，请检查播放队列。",DisplayPlayer(id)));
   }
  }catch{lastCommand="error";Notice(L("播放器未响应，请检查音乐软件是否仍在运行。"));}
  finally{
   transportBusy=false;
   if(!done){mediaRevision++;MediaUpdate();Status();}
  }
  foreach(int delay in new[]{170,420,800}){
   await System.Threading.Tasks.Task.Delay(delay);
   if(done||cfg.Mode!=0||!cfg.Island||activePlayer!=id)return;
   MediaUpdate();
  }
 }
}
