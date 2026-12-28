partial class Desk{
 // Peak metering only: no capture client, microphone, audio buffers or files.
 [ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface OutputLevel{
  void Register();void Unregister();void Count();void SetDb();void SetScalar();void GetDb();
  void GetScalar(out float volume);
  void SetChannelDb();void SetChannelScalar();void GetChannelDb();void GetChannelScalar();void SetMute();
  void GetMute([MarshalAs(UnmanagedType.Bool)]out bool muted);
 }
 const int WaveCount=15;
 const double QuietHeight=2.5,WaveHeight=21;
 static double Loudness(float peak,float volume,bool mute){
  if(mute||volume<=0||peak<=.0001f||float.IsNaN(peak)||float.IsNaN(volume))return 0;
  return Math.Pow(Clamp(peak*volume,0,1),.39);
 }
 class History{
  public readonly double[] values=new double[WaveCount];
  double envelope;
  public bool Push(double input,bool reset){
   double next=reset?0:input>=envelope?input:envelope*.43+input*.57;
   envelope=next<.008?0:next;
   bool change=false;
   for(int i=0;i<WaveCount;i++){
    double value=reset?0:i==WaveCount-1?envelope:values[i+1];
    if(values[i]!=value){values[i]=value;change=true;}
   }
   return change;
  }
 }
 // One fixed-size drawing with round caps even at the silence floor.
 sealed class WaveStrip:FrameworkElement{
  readonly RectangleGeometry[] bars=new RectangleGeometry[WaveCount];
  readonly Brush[] ink=new Brush[WaveCount];
  public WaveStrip(){
   for(int i=0;i<WaveCount;i++){bars[i]=new RectangleGeometry{RadiusX=1.25,RadiusY=1.25};ink[i]=B("#FFE0F2F6");}
   Update(null);
  }
  public void Update(double[] values){
   for(int i=0;i<WaveCount;i++){
    double n=values==null?0:values[i],h=QuietHeight+(WaveHeight-QuietHeight)*n;
    bars[i].Rect=new Rect(1.15+i*4.8,12-h*.5,2.5,h);
    ink[i].Opacity=.62+.38*Math.Min(1,2*n);
   }
  }
  protected override void OnRender(DrawingContext d){
   for(int i=0;i<WaveCount;i++)d.DrawGeometry(ink[i],null,bars[i]);
  }
 }
 static void DrawWave(double[] values){
  if(pulse!=null&&cfg.Mode==0)pulse.Update(values);
 }
 [ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Outputs{void Count(out uint n);void Item(uint index,out Device dev);}
 [ComImport,Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface SessionVolume{void SetGain();void GetGain(out float gain);void SetMute();void GetMute([MarshalAs(UnmanagedType.Bool)]out bool muted);}
 sealed class Route{
  public readonly string id;public readonly int[] ids;public readonly bool paused;
  public long lastSignal;
  public Route(string name,int[] processes,bool stopped){id=name;ids=processes;paused=stopped;}
  public bool Accept(int pid){return !paused&&pid>0&&id!=""&&Array.IndexOf(ids,pid)>=0;}
 }
 static volatile Route route=new Route("",new int[0],true);
 static void RouteMeter(string id,Running app,bool paused){
  var ids=app!=null&&app.app.id==id?app.ids.OrderBy(x=>x).ToArray():new int[0];
  if(route.id==id&&route.paused==paused&&route.ids.SequenceEqual(ids))return;
  route=new Route(id,ids,paused);DrawWave(null);meterWake.Set();
 }
 static bool RecentSound(string id){
  var r=route;long at=Interlocked.Read(ref r.lastSignal);
  return r.id==id&&!r.paused&&at>0&&runtime.ElapsedMilliseconds-at<650;
 }
 sealed class PeakReader:IDisposable{
  class Source{
   public object level;public readonly List<object> streams=new List<object>();
   public void Close(){foreach(object s in streams)ReleaseCom(s);streams.Clear();ReleaseCom(level);level=null;}
  }
  object enumerator;
  List<Source> inputs=new List<Source>();
  Route bound;double refresh;
  public bool Matching{get{return inputs.Count!=0;}}
  static Source Open(Device device,Route target){
   object manager=null;SessionList list=null;Source found=new Source();
   try{
    Guid id=typeof(Sessions).GUID;device.Activate(ref id,23,IntPtr.Zero,out manager);
    ((Sessions)manager).Enumerate(out list);int count;list.Count(out count);
    for(int i=0;i<count;i++){
     object stream=null;
     try{
      list.Get(i,out stream);int pid;((AudioControl)stream).Pid(out pid);
      if(!target.Accept(pid)||!(stream is MeterInfo))continue;
      found.streams.Add(stream);stream=null;
     }catch{}finally{ReleaseCom(stream);}
    }
    if(found.streams.Count==0)return null;
    id=typeof(OutputLevel).GUID;device.Activate(ref id,23,IntPtr.Zero,out found.level);
    return found;
   }catch{found.Close();return null;}finally{ReleaseCom(list);ReleaseCom(manager);}
  }
  public bool Connect(Route target,double now){
   bool changed=bound!=target;
   if(!changed&&now<refresh)return false;
   if(changed){Clear();bound=target;}
   if(target.paused||target.ids.Length==0||target.id==""){refresh=now+1;return changed;}
   if(enumerator==null)enumerator=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
   Outputs devices=null;
   try{
    ((Endpoints)enumerator).Enum(0,1,out devices);
    uint n;devices.Count(out n);
    bool had=Matching;Clear();
    for(uint i=0;i<n;i++){
     Device device=null;
     try{
      devices.Item(i,out device);var source=Open(device,target);
      if(source!=null)inputs.Add(source);
     }catch{}finally{ReleaseCom(device);}
    }
    refresh=now+(Matching?.94:.45);return changed||had!=Matching;
   }finally{ReleaseCom(devices);}
  }
  public double Level(out bool silent){
   silent=true;double max=0;
   foreach(var source in inputs){
    bool mute;float volume;
    var level=(OutputLevel)source.level;level.GetMute(out mute);level.GetScalar(out volume);
    if(mute||volume<=0)continue;
    foreach(var stream in source.streams){
     try{
      int state;((AudioControl)stream).State(out state);if(state!=1)continue;
      var channel=stream as SessionVolume;float gain=1;
      if(channel!=null){channel.GetMute(out mute);if(mute)continue;channel.GetGain(out gain);if(gain<=0)continue;}
      float peak;((MeterInfo)stream).Peak(out peak);
      silent=false;max=Math.Max(max,Loudness(peak,volume*gain,false));
     }catch{refresh=0;}
    }
   }
   return max;
  }
  void Clear(){foreach(var s in inputs)s.Close();inputs.Clear();}
  public void Dispose(){Clear();ReleaseCom(enumerator);enumerator=null;bound=null;refresh=0;}
 }
 static volatile string meterState="off";
 static volatile bool waveOn;
 static AutoResetEvent meterWake=new AutoResetEvent(false);
 static Thread meterWorker;
 static void SyncMeter(){
  if(test)return;
  bool need=!done&&cfg.Island&&cfg.Mode==0&&island.IsVisible;
  if(need==waveOn)return;
  waveOn=need;
  if(need&&meterWorker==null){
   Dispatcher ui=Application.Current.Dispatcher;
   meterWorker=new Thread(()=>MeterLoop(ui)){IsBackground=true,Name="Qingmu Output Meter"};
   meterWorker.SetApartmentState(ApartmentState.MTA);meterWorker.Start();
  }
  meterWake.Set();
  if(!need)DrawWave(null);
 }
 static void MeterLoop(Dispatcher ui){
  var history=new History();var display=new double[WaveCount];var gate=new object();
  bool pending=false;Route shown=null;
  Action paint=()=>{
   lock(gate){pending=false;if(waveOn&&!done&&shown==route)DrawWave(display);}
  };
  Action<Route> publish=target=>{
   lock(gate){
    shown=target;Array.Copy(history.values,display,WaveCount);if(pending||ui.HasShutdownStarted)return;
    pending=true;ui.BeginInvoke(DispatcherPriority.Render,paint);
   }
  };
  using(var reader=new PeakReader()){
   while(!done&&!ui.HasShutdownStarted){
    if(!waveOn){
     meterState="off";reader.Dispose();history.Push(0,true);meterWake.WaitOne();continue;
    }
    int delay=32;var target=route;
    try{
     bool reset=reader.Connect(target,runtime.Elapsed.TotalSeconds),mute;
     double n=reader.Level(out mute);
     meterState=target.paused?"paused":reader.Matching?"session":target.ids.Length==0?"idle":"waiting";
     if(n>0)Interlocked.Exchange(ref target.lastSignal,runtime.ElapsedMilliseconds);
     if(reset)history.Push(0,true);
     if(history.Push(n,mute)||reset)publish(target);
     if(mute)delay=reader.Matching?85:230;
    }catch{
     meterState="retry";reader.Dispose();if(history.Push(0,true))publish(target);delay=900;
    }
    meterWake.WaitOne(delay);
   }
  }
 }
 static void CheckWave(){
  var h=new History();
  Assert(Loudness(1,1,true)==0&&Loudness(1,0,false)==0&&Loudness(0,1,false)==0,"muted level");
  Assert(Loudness(.6f,1,false)>Loudness(.2f,1,false)&&Loudness(.6f,1,false)>Loudness(.6f,.1f,false),"amplitude");
  h.Push(1,false);h.Push(0,false);
  Assert(h.values[WaveCount-2]==1&&h.values[WaveCount-1]<1,"peak travels");
  for(int n=0;n<30;n++)h.Push(0,false);
  Assert(h.values.All(v=>v==0),"silence settles");
  h.Push(.8,false);h.Push(0,true);Assert(h.values.All(v=>v==0),"endpoint change");
  foreach(float p in new float[]{.01f,.04f,.2f,.06f,.012f,.03f,.51f,.2f,.08f,.77f,.8f,.05f,.02f,.1f,.03f})h.Push(Loudness(p,.74f,false),false);
  DrawWave(h.values);
 }
}
