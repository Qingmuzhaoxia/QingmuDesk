partial class Desk {
 const string LoginArg="--startup";
 static readonly string testLinkFolder=Path.Combine(Root,"login-test-"+Guid.NewGuid().ToString("N"));
 static readonly string executablePath=System.Reflection.Assembly.GetExecutingAssembly().Location;
 static readonly string loginTag="清暮桌面 · 登录时启动";
 static Border loginHost;
 static bool loginChecked;
 static string LoginFile(bool create){
  // Tests use the same link format but never access the real startup directory.
  string dir=test?testLinkFolder:Environment.GetFolderPath(Environment.SpecialFolder.Startup,
   create?Environment.SpecialFolderOption.Create:Environment.SpecialFolderOption.DoNotVerify);
  if(string.IsNullOrEmpty(dir))throw new IOException(L("无法访问当前用户的启动文件夹。"));
  if(create&&test)Directory.CreateDirectory(dir);
  return Path.Combine(dir,"清暮桌面.lnk");
 }
 static bool LoginEnabled(){
  string file=LoginFile(false);
  if(!File.Exists(file))return false;
  if((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)throw new IOException(L("同名启动项已存在。"));
  object shellObject=null,link=null;
  try{
   shellObject=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
   link=((dynamic)shellObject).CreateShortcut(file);
   dynamic shortcut=link;
   if(!string.Equals((string)shortcut.TargetPath,executablePath,StringComparison.OrdinalIgnoreCase)
       ||(string)shortcut.Arguments!=LoginArg||(string)shortcut.Description!=loginTag)
    throw new IOException(L("启动目录里已有其他同名快捷方式，已保留原文件。"));
   return true;
  }finally{ReleaseCom(link);ReleaseCom(shellObject);}
 }
 static void SetLogin(bool enable){
  if(LoginEnabled()==enable)return;
  string file=LoginFile(enable);
  if(enable){
   object shellObject=null,link=null;
   try{
    shellObject=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
    link=((dynamic)shellObject).CreateShortcut(file);
    dynamic shortcut=link;
    shortcut.TargetPath=executablePath;
    shortcut.WorkingDirectory=Root;
    shortcut.Arguments=LoginArg;
    shortcut.Description=loginTag;
    if(File.Exists(file))throw new IOException(L("启动目录中已有同名文件。"));
    shortcut.Save();
   }finally{ReleaseCom(link);ReleaseCom(shellObject);}
  }else File.Delete(file); // LoginEnabled verified the target, arguments and ownership above.
  if(LoginEnabled()!=enable)throw new IOException(L("启动项未能保存。"));
 }
 static bool ChangeLogin(bool enable){
  try{
   SetLogin(enable);loginChecked=enable;LoginHint();return true;
  }catch(Exception ex){
   Notice(L("无法更改开机自启动。")+" "+ex.Message);
   RefreshLogin(true);return false;
  }
 }
 static void LoginHint(){
  loginHost.ToolTip=loginChecked?L("已添加到当前用户的启动文件夹。登录后自动运行并收起控制中心。"):L("登录 Windows 时自动运行清暮桌面并收起控制中心");
  System.Windows.Automation.AutomationProperties.SetName(loginHost.Child,L("开机自启动")+(loginChecked?L("，已开启"):L("，已关闭")));
 }
 static void RefreshLogin(bool force=false){
  if(loginHost==null)return;
  bool on;
  try{on=LoginEnabled();}catch(Exception ex){
   loginHost.Child=Symbol("\uE7BA",16);loginHost.ToolTip=ex.Message;return;
  }
  if(!force&&loginHost.Child is Border&&on==loginChecked)return;
  loginChecked=on;loginHost.Child=SwitchControl(on,ChangeLogin);
  LoginHint();
 }
 static FrameworkElement LoginRow(){
  loginHost=new Border{VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Right};
  var label=Inline(Symbol("\uE768",15),FixedLabel("开机自启动",11.5));
  var row=Row(label,loginHost,40);row.Margin=new Thickness(10,0,7,0);
  RefreshLogin(true);
  manager.Activated+=(s,e)=>RefreshLogin();
  return row;
 }
 static void LaunchPanel(bool atLogin){
  if(atLogin){launched=true;return;}
  ShowSettings(0);
 }
 static void CheckLogin(){
  Assert(test&&loginHost!=null&&!LoginEnabled()&&!loginChecked,"startup off by default");
  string file=LoginFile(false);
  try{
   SetLogin(true);SetLogin(true);RefreshLogin();
   Assert(loginChecked&&LoginEnabled()&&File.Exists(file),"login shortcut readback");
   Paint(manager,"startup-on");
   SetLogin(false);SetLogin(false);RefreshLogin();
   Assert(!loginChecked&&!File.Exists(file),"remove login shortcut");
   File.WriteAllText(file,"reserved");
   bool blocked=false;
   try{SetLogin(false);}catch{blocked=true;}
   Assert(blocked&&File.ReadAllText(file)=="reserved","keep unrelated startup item");
  }finally{
   if(File.Exists(file))File.Delete(file);
   if(Directory.Exists(testLinkFolder))Directory.Delete(testLinkFolder);
  }
 }
}
