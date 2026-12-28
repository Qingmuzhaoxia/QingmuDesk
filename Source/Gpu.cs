partial class Desk {
 // PDH exposes one instance per process and physical engine. Sum the processes
 // using each engine, then take the busiest engine across integrated/discrete GPUs.
 sealed class GpuReader:IDisposable {
  [DllImport("pdh.dll",CharSet=CharSet.Unicode)]static extern uint PdhOpenQueryW(string path,IntPtr user,out IntPtr query);
  [DllImport("pdh.dll",CharSet=CharSet.Unicode)]static extern uint PdhAddEnglishCounterW(IntPtr query,string path,IntPtr user,out IntPtr counter);
  [DllImport("pdh.dll")]static extern uint PdhCollectQueryData(IntPtr query);
  [DllImport("pdh.dll")]static extern uint PdhCloseQuery(IntPtr query);
  [DllImport("pdh.dll")]static extern uint PdhGetFormattedCounterArrayW(IntPtr counter,uint format,ref uint bytes,out uint count,IntPtr data);
  [StructLayout(LayoutKind.Sequential)]struct Reading{public IntPtr name;public uint status;public double value;}
  IntPtr query,counter,memory;
  uint capacity;
  [StructLayout(LayoutKind.Sequential)]struct NvUtil {public uint gpu,memory;}
  [DllImport("nvml.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]static extern int nvmlInit_v2();
  [DllImport("nvml.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]static extern int nvmlDeviceGetCount_v2(out uint count);
  [DllImport("nvml.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]static extern int nvmlDeviceGetHandleByIndex_v2(uint index,out IntPtr device);
  [DllImport("nvml.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]static extern int nvmlDeviceGetUtilizationRates(IntPtr device,out NvUtil utilization);
  [DllImport("nvml.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]static extern int nvmlShutdown();
  bool nv;
  public string Source{get{return nv?"NVIDIA":"Windows";}}
  public int engines;
  double ReadNv(){
   if(!nv){if(nvmlInit_v2()!=0)throw new InvalidOperationException("NVML unavailable");nv=true;}
   uint count;double peak=-1;
   if(nvmlDeviceGetCount_v2(out count)==0)for(uint i=0;i<count;i++){
    IntPtr device;NvUtil util;
    if(nvmlDeviceGetHandleByIndex_v2(i,out device)==0&&nvmlDeviceGetUtilizationRates(device,out util)==0&&util.gpu<=100)
     peak=Math.Max(peak,util.gpu);
   }
   if(peak<0)throw new InvalidOperationException("No GPU reading");
   return peak;
  }
  public void Dispose(){
   if(nv){nv=false;try{nvmlShutdown();}catch{}}
   if(memory!=IntPtr.Zero){Marshal.FreeHGlobal(memory);memory=IntPtr.Zero;capacity=0;}
   if(query!=IntPtr.Zero){PdhCloseQuery(query);query=counter=IntPtr.Zero;}
  }
  static void Require(uint result){if(result!=0)throw new InvalidOperationException("GPU counter 0x"+result.ToString("X"));}
  public double Read(){
   if(!nv){
    try{
     double load=ReadWindows();
     if(!double.IsNaN(load)||warming)return load;
    }catch{ /* Driver-only systems may not publish a PDH counter set. */ }
    Dispose();
   }
   return ReadNv();
  }
  bool warming;
  double ReadWindows(){
   warming=false;
   if(query==IntPtr.Zero){
    Require(PdhOpenQueryW(null,IntPtr.Zero,out query));
    Require(PdhAddEnglishCounterW(query,@"\GPU Engine(*)\Utilization Percentage",IntPtr.Zero,out counter));
    Require(PdhCollectQueryData(query));warming=true;return double.NaN;
   }
   Require(PdhCollectQueryData(query));
   uint count,bytes=capacity;
   uint code=PdhGetFormattedCounterArrayW(counter,0x200,ref bytes,out count,memory);
   if(code==0x800007D2){
    if(bytes==0||bytes>32*1024*1024)throw new InvalidOperationException("GPU sample size");
    if(memory!=IntPtr.Zero)Marshal.FreeHGlobal(memory);
    memory=IntPtr.Zero;capacity=bytes+4096;memory=Marshal.AllocHGlobal((int)capacity);bytes=capacity;
    code=PdhGetFormattedCounterArrayW(counter,0x200,ref bytes,out count,memory);
   }
   Require(code);
   int stride=Marshal.SizeOf(typeof(Reading));
   var sums=new Dictionary<string,double>(StringComparer.OrdinalIgnoreCase);
   for(int i=0;i<count&&i<capacity/stride;i++){
    var row=(Reading)Marshal.PtrToStructure(IntPtr.Add(memory,i*stride),typeof(Reading));
    if(row.status>1||row.name==IntPtr.Zero||row.value<0||double.IsNaN(row.value)||double.IsInfinity(row.value))continue;
    var name=Marshal.PtrToStringUni(row.name);
    int k=name.IndexOf("luid_",StringComparison.OrdinalIgnoreCase);if(k<0)continue;
    var id=name.Substring(k);double sum;
    sums.TryGetValue(id,out sum);sums[id]=sum+row.value;
   }
   engines=sums.Count;
   return engines>0?Clamp(sums.Values.Max(),0,100):double.NaN;
  }
 }
 static string gpuSource="";
 static double gpu=double.NaN;
 static string GpuText(){return double.IsNaN(gpu)?"—":gpu.ToString("0")+"%";}
 static Queue<double> gpuSamples=new Queue<double>();
 static GpuReader gpuReader;
 static bool gpuBusy;
 static long gpuRetry;
 static void UpdateGpu(){
  if(test||gpuBusy)return;
  if(done||cfg.Mode!=1||(!island.IsVisible&&!(manager!=null&&manager.IsVisible&&pageIndex==1))){
   if(gpuReader!=null){gpuReader.Dispose();gpuReader=null;gpu=double.NaN;gpuSamples.Clear();}
   return;
  }
  if(runtime.ElapsedMilliseconds<gpuRetry)return;
  if(gpuReader==null)gpuReader=new GpuReader();
  var reader=gpuReader;var dispatcher=Application.Current.Dispatcher;gpuBusy=true;
  ThreadPool.QueueUserWorkItem(_=>{
   double result=double.NaN;bool failed=false;
   try{result=reader.Read();}catch{failed=true;reader.Dispose();}
   if(done||dispatcher.HasShutdownStarted){reader.Dispose();return;}
   dispatcher.BeginInvoke(new Action(()=>{
    gpuBusy=false;
    if(done||cfg.Mode!=1){reader.Dispose();gpuReader=null;gpu=double.NaN;gpuSamples.Clear();return;}
    if(failed)gpuRetry=runtime.ElapsedMilliseconds+20000;
    gpu=result;gpuSource=failed?"":reader.Source;
    if(!double.IsNaN(gpu)){gpuSamples.Enqueue(gpu);if(gpuSamples.Count>40)gpuSamples.Dequeue();}
    else gpuSamples.Clear();
    RefreshGpu();Live();
   }));
  });
 }
 static void CheckGpu(){
  using(var reader=new GpuReader()){
   reader.Read();Thread.Sleep(1020);
   var value=reader.Read();
   Assert(!double.IsNaN(value)&&value>=0&&value<=100,"GPU sample unavailable");
   Log("PASS GPU "+reader.Source+" busy="+value.ToString("0.0")+"% engines="+reader.engines);
  }
 }
}
