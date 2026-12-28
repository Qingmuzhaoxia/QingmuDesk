partial class Desk {
 // Isolated transport fixture. Only its own hidden window and local silent
 // streams can receive test actions; no existing playlist is accessed.
 sealed class TestWave{
  [DllImport("winmm.dll",CharSet=CharSet.Unicode)]static extern int mciSendString(string command,StringBuilder output,int capacity,IntPtr callback);
  public Uri Source;
  static string Mci(string cmd){
   var result=new StringBuilder(256);int err=mciSendString(cmd,result,result.Capacity,IntPtr.Zero);
   if(err!=0)throw new InvalidOperationException(cmd.Split(' ')[0]+" wave error "+err);
   return result.ToString();
  }
  public void Open(Uri source){
   Close();Mci("open \""+Path.GetFileName(source.LocalPath)+"\" type waveaudio alias qtest");Source=source;
   Mci("set qtest time format milliseconds");
  }
  public void Close(){if(Source!=null){mciSendString("close qtest",null,0,IntPtr.Zero);Source=null;}}
  public void Play(){Mci("play qtest");}
  public void Pause(){Mci("pause qtest");}
  public TimeSpan Position{get{return TimeSpan.FromMilliseconds(int.Parse(Mci("status qtest position")));}}
 }
 static async void CheckTransport(){
  Directory.SetCurrentDirectory(Root);var paths=new List<string>();
  var device=new TestWave();
  var fixture=new Window{ShowInTaskbar=false,ShowActivated=false,WindowStartupLocation=WindowStartupLocation.Manual,
    Left=-8100,Top=-7500,Width=320,Height=120,Title="Qingmu local transport test"};
  try{
   for(int i=0;i<3;i++){
    var file=Path.Combine(Root,"qingmu-"+Guid.NewGuid().ToString("N")+".wav");paths.Add(file);
    using(var writer=new BinaryWriter(File.Open(file,FileMode.CreateNew))){
     int bytes=16000*(10+i);
     writer.Write(Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+bytes);writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
     writer.Write(16);writer.Write((short)1);writer.Write((short)1);writer.Write(8000);writer.Write(16000);writer.Write((short)2);writer.Write((short)16);
     writer.Write(Encoding.ASCII.GetBytes("data"));writer.Write(bytes);writer.Write(new byte[bytes]);
    }
   }
   int index=1,calls=0;bool live=false;
   var row=new StackPanel{Orientation=Orientation.Horizontal};fixture.Content=row;
   var middle=new System.Windows.Controls.Button{Content="play"};
   System.Windows.Automation.AutomationProperties.SetAutomationId(middle,"btn_pc_minibar_play");
   Action<int> apply=n=>{
    calls++;
    if(n!=0){index=(index+n+3)%3;device.Open(new Uri(paths[index]));live=true;}
    else live=!live;
    middle.Content=live?"pause":"play";
    if(live)device.Play();else device.Pause();
   };
   var prev=new System.Windows.Controls.Button{Content="pre"};var next=new System.Windows.Controls.Button{Content="next"};
   prev.Click+=(s,e)=>apply(-1);middle.Click+=(s,e)=>apply(0);next.Click+=(s,e)=>apply(1);
   var heart=new System.Windows.Controls.Button{Content="like_number 100w+"};
   System.Windows.Automation.AutomationProperties.SetName(heart,"like_number 100w+");
   int touched=0;heart.Click+=(s,e)=>{touched++;System.Windows.Automation.AutomationProperties.SetName(heart,"likenumber_red 100w+");};
   row.Children.Add(heart);row.Children.Add(prev);row.Children.Add(middle);row.Children.Add(next);
   fixture.Show();fixture.UpdateLayout();
   var self=new Running{app=known[0],handle=new WindowInteropHelper(fixture).Handle,owner=Process.GetCurrentProcess().Id};
   self.ids.Add(self.owner);
   fixture.Title="测试单曲 - 测试作者 - 网易云音乐";fixture.Hide();
   var hidden=new Running{app=known[0]};hidden.ids.Add(self.owner);
   RestoreCloudWindow(hidden);
   Assert(hidden.Valid()&&hidden.handle==self.handle&&hidden.title==fixture.Title,"cold start in tray");
   fixture.Show();fixture.UpdateLayout();
   device.Open(new Uri(paths[index]));
   await System.Threading.Tasks.Task.Delay(450);
   Assert(!await DispatchTransport(1,"qqmusic",null,self)&&calls==0,"different player rejected");
   activePlayer="cloudmusic";current="测试单曲";artist="测试作者";
   var before=await System.Threading.Tasks.Task.Run(()=>ReadMusicData(self,current,artist));
   Assert(before.connected&&before.liked==false,"favorite link "+heartProbe+" "+before.liked);
   Assert(!await System.Threading.Tasks.Task.Run(()=>SendHeart(self,"old",artist,false,runtime.ElapsedMilliseconds+1500)),"stale track");
   Assert(await System.Threading.Tasks.Task.Run(()=>SendHeart(self,current,artist,false,runtime.ElapsedMilliseconds+1500)),"heart press");
   await System.Threading.Tasks.Task.Delay(250);
   var after=await System.Threading.Tasks.Task.Run(()=>ReadMusicData(self,current,artist));
   Assert(after.connected&&after.liked==true&&touched==1,"heart readback");
   Assert(!await System.Threading.Tasks.Task.Run(()=>SendHeart(self,current,artist,false,runtime.ElapsedMilliseconds+1500))&&touched==1,"changed state");
   int expected=0;
   foreach(int n in new[]{0,0,0,1,-1}){
    Assert(await DispatchTransport(n,"cloudmusic",null,self),"dispatch "+n);
    expected++;await System.Threading.Tasks.Task.Delay(420);
    Assert(calls==expected&&live==(expected!=2)&&index==(expected==4?2:1),"one intended action");
    Assert(device.Source.LocalPath==paths[index],"local queue");
    for(int step=0;live&&step<18&&device.Position.TotalSeconds<.1;step++)await System.Threading.Tasks.Task.Delay(100);var sec=device.Position.TotalSeconds;await System.Threading.Tasks.Task.Delay(300);
    Assert(live?device.Position.TotalSeconds>sec+.03:Math.Abs(device.Position.TotalSeconds-sec)<.03,"playhead "+expected+" start="+sec+" end="+device.Position);
   }
   Log("PASS heart readback and stale guards, reconnect hidden player, local silent WAV, play, pause, resume, next, previous, clock, wrong player rejected, single delivery");
  }catch(Exception ex){Log("TEST ERROR "+ex);Environment.ExitCode=1;}
  finally{
   device.Close();fixture.Close();
   foreach(string file in paths)try{File.Delete(file);}catch{}
   Application.Current.Shutdown(Environment.ExitCode);
  }
 }
}
