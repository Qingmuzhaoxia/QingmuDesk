partial class Desk {
 static partial class DesktopMenu {
  [ComImport,Guid("000214E3-0000-0000-C000-000000000046"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IShellView {
   void GetWindow();void ContextSensitiveHelp();void TranslateAccelerator();void EnableModeless();
   void UIActivate();void Refresh();void CreateViewWindow();void DestroyViewWindow();
   void GetCurrentInfo();void AddPropertySheetPages();void SaveViewState();void SelectItem();
   [PreserveSig]int GetItemObject(uint which,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out IContextMenu menu);
  }
  [ComImport,Guid("000214E6-0000-0000-C000-000000000046"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IShellFolder {
   void ParseDisplayName();void EnumObjects();void BindToObject();void BindToStorage();void CompareIDs();
   [PreserveSig]int CreateViewObject(IntPtr owner,ref Guid iid,[MarshalAs(UnmanagedType.IUnknown)]out object result);
   void GetAttributesOf();
   [PreserveSig]int GetUIObjectOf(IntPtr owner,uint count,[In,MarshalAs(UnmanagedType.LPArray,SizeParamIndex=1)]IntPtr[] ids,ref Guid iid,IntPtr reserved,[MarshalAs(UnmanagedType.Interface)]out IContextMenu result);
   void GetDisplayNameOf();
   [PreserveSig]int SetNameOf(IntPtr owner,IntPtr child,[MarshalAs(UnmanagedType.LPWStr)]string text,uint flags,out IntPtr renamed);
  }
  [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern int SHParseDisplayName(string name,IntPtr context,out IntPtr pidl,uint attrs,out uint actual);
  [DllImport("shell32.dll")]static extern IntPtr ILFindLastID(IntPtr pidl);
  [DllImport("shell32.dll")]static extern int SHBindToParent(IntPtr pidl,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out IShellFolder folder,out IntPtr child);
  [ComImport,Guid("000214E4-0000-0000-C000-000000000046"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IContextMenu {
   [PreserveSig]int QueryContextMenu(IntPtr h,uint index,uint first,uint last,uint flags);
   [PreserveSig]int InvokeCommand(ref InvokeInfo info);
   [PreserveSig]int GetCommandString(UIntPtr id,uint flags,IntPtr reserved,[Out,MarshalAs(UnmanagedType.LPWStr)]StringBuilder text,uint len);
  }
  [StructLayout(LayoutKind.Sequential)]
  struct InvokeInfo {
   public int size,mask;public IntPtr owner,verb,parameters,directory;
   public int show,hotkey;public IntPtr icon,title,verbW,parametersW,directoryW,titleW;public Pt point;
  }
  [DllImport("shell32.dll")] static extern int SHGetDesktopFolder(out IShellFolder folder);
  [DllImport("user32.dll")] static extern IntPtr CreatePopupMenu();
  [DllImport("user32.dll")] static extern bool DestroyMenu(IntPtr menu);
  [DllImport("user32.dll")] static extern int GetMenuItemCount(IntPtr menu);
  [DllImport("user32.dll")] static extern uint GetMenuItemID(IntPtr menu,int pos);
  [DllImport("user32.dll")] static extern IntPtr GetSubMenu(IntPtr menu,int pos);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetMenuString(IntPtr h,uint pos,StringBuilder name,int length,uint flags);
  static string Caption(IntPtr h,int pos){
   var s=new StringBuilder(512);GetMenuString(h,(uint)pos,s,s.Capacity,0x400);return s.ToString();
  }
  static string Verb(IContextMenu menu,uint id){
   if(id<1||id>0x7fff)return "";
   var name=new StringBuilder(128);
   try{if(menu.GetCommandString(new UIntPtr(id-1),4,IntPtr.Zero,name,128)>=0)return name.ToString();}catch{}
   return "";
  }
  [ComImport,Guid("BCFCE0A0-EC17-11D0-8D10-00A0C90F2719"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IContextMenu3 {
   void QueryContextMenu();void InvokeCommand();void GetCommandString();void HandleMenuMsg();
   [PreserveSig]int HandleMenuMsg2(uint msg,IntPtr wp,IntPtr lp,out IntPtr result);
  }
  [ComImport,Guid("000214F4-0000-0000-C000-000000000046"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IContextMenu2 {
   void QueryContextMenu();void InvokeCommand();void GetCommandString();
   [PreserveSig]int HandleMenuMsg(uint msg,IntPtr wp,IntPtr lp);
  }
  const uint Position=0x400,Popup=0x10;
  const uint Header=0x9000;
  [DllImport("user32.dll")] static extern bool RemoveMenu(IntPtr h,uint position,uint flags);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool InsertMenu(IntPtr h,uint position,uint flags,IntPtr id,string text);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool AppendMenu(IntPtr h,uint flags,IntPtr id,string text);
  [DllImport("user32.dll")] static extern uint TrackPopupMenuEx(IntPtr h,uint flags,int x,int y,IntPtr owner,IntPtr options);
  static readonly int[] sizes={36,28,22};
  public static bool showing;
  public static string state="ready";

  static bool SortLabel(string caption){
   string label=caption.Split('\t')[0].Replace("&","").Trim();
   label=Regex.Replace(label,@"\s*[\(（]\w[\)）]\s*$","").TrimEnd(' ','.','…');
   return label=="排序方式"||label=="排序依据"||label=="排序依據"||label=="排列方式"||
    new[]{"Sort by","Trier par","Sortieren nach","Сортировка","Сортировать по","Ordenar por","並べ替え","並び替え","排序依照"}.Contains(label,StringComparer.OrdinalIgnoreCase);
  }
  // A fresh, private menu each time. Never edit Explorer's windows or menus.
  sealed class PopupSession:IDisposable {
   public IntPtr root,display;
   IShellFolder folder;IShellView shell;IContextMenu menu;
   IContextMenu3 advanced;IContextMenu2 legacy;
   List<IntPtr> detached=new List<IntPtr>();
   public uint refresh;
   public void BuildFiles(IntPtr owner,List<Entry> entries,bool extended){
    // All item commands and third-party extensions come from the Shell.
    // Never run the background sorting filter on this menu.
    root=CreatePopupMenu();Require(root!=IntPtr.Zero);
    var pidls=new IntPtr[entries.Count];

    try{
     for(int n=0;n<entries.Count;n++){
      uint ignored;
      Marshal.ThrowExceptionForHR(SHParseDisplayName(entries[n].path,IntPtr.Zero,out pidls[n],0,out ignored));
     }
     Guid id=typeof(IContextMenu).GUID;
     Guid folderId=typeof(IShellFolder).GUID;
     var relative=new IntPtr[entries.Count];
     if(entries.Count==1||entries.All(t=>Path.IsPathRooted(t.path)&&string.Equals(Path.GetDirectoryName(t.path),
        Path.GetDirectoryName(entries[0].path),StringComparison.OrdinalIgnoreCase))){
      Marshal.ThrowExceptionForHR(SHBindToParent(pidls[0],ref folderId,out folder,out relative[0]));
      for(int i=1;i<entries.Count;i++)relative[i]=ILFindLastID(pidls[i]);
     }else{
      Marshal.ThrowExceptionForHR(SHGetDesktopFolder(out folder));relative=pidls;
     }
     Marshal.ThrowExceptionForHR(folder.GetUIObjectOf(owner,(uint)relative.Length,relative,ref id,IntPtr.Zero,out menu));
     uint flags=extended?0x100u:0u;
     if(entries.Count==1&&Path.IsPathRooted(entries[0].path))flags|=0x10;
     Marshal.ThrowExceptionForHR(menu.QueryContextMenu(root,0,1,0x7fff,flags));
     advanced=menu as IContextMenu3;legacy=menu as IContextMenu2;
     bool handled=false;Forward(owner,0x117,root,IntPtr.Zero,ref handled);
     Require(GetMenuItemCount(root)>0);
    }finally{
     foreach(var p in pidls)if(p!=IntPtr.Zero)Marshal.FreeCoTaskMem(p);

    }
   }
   public string Command(uint cmd){return Verb(menu,cmd);}
   public void Rename(Entry entry,Pt point){
    string path=entry.path;
    if(!Path.IsPathRooted(path))return;
    string name=Path.GetFileName(path);
    var input=new TextBox{Text=name,FontSize=14,Foreground=Brushes.White,CaretBrush=Brushes.White,
     BorderThickness=new Thickness(0),Background=Brushes.Transparent,VerticalContentAlignment=VerticalAlignment.Center};
    var field=Lens(input,11);field.Padding=new Thickness(10,5,10,5);field.Height=36;
    var content=new StackPanel{Margin=new Thickness(17)};
    var caption=LeftText(L("重命名"),15,"#EFFAFF",true);caption.Margin=new Thickness(0,0,0,12);
    content.Children.Add(caption);content.Children.Add(field);
    var pane=Lens(content,17);pane.Background=Blend("#243C5D","#0C172B",66);
    var win=new Window{Title=L("重命名"),Content=pane,WindowStyle=WindowStyle.None,AllowsTransparency=true,
     ShowInTaskbar=false,Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,Width=360,Height=163,
     Left=Clamp(point.X/dpi-180,area.Left,area.Right-360),Top=Clamp(point.Y/dpi,area.Top,area.Bottom-163)};
    var row=Inline(Button(L("取消"),()=>win.DialogResult=false),Button(L("确定"),()=>win.DialogResult=true,true));
    row.HorizontalAlignment=HorizontalAlignment.Right;row.Margin=new Thickness(0,15,0,0);content.Children.Add(row);
    win.KeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Escape)win.DialogResult=false;
     else if(e.Key==System.Windows.Input.Key.Enter)win.DialogResult=true;};
    win.ContentRendered+=(s,e)=>{input.Focus();input.Select(0,Directory.Exists(path)?name.Length:Path.GetFileNameWithoutExtension(name).Length);};
    if(win.ShowDialog()!=true||input.Text==name)return;
    string target=input.Text.Trim();
    if(target.Length==0||target.IndexOfAny(Path.GetInvalidFileNameChars())>=0||target.EndsWith(".")){Notice(L("文件名无效。"));return;}
    IntPtr pidl=IntPtr.Zero,renamed=IntPtr.Zero;IShellFolder parent=null;
    try{
     uint ignored;IntPtr child;Guid iid=typeof(IShellFolder).GUID;
     Marshal.ThrowExceptionForHR(SHParseDisplayName(path,IntPtr.Zero,out pidl,0,out ignored));
     Marshal.ThrowExceptionForHR(SHBindToParent(pidl,ref iid,out parent,out child));
     Marshal.ThrowExceptionForHR(parent.SetNameOf(Handle(),child,target,0x8001,out renamed));
     string nextPath=Path.Combine(Path.GetDirectoryName(path),target);
     if(File.Exists(nextPath)||Directory.Exists(nextPath)){
      entry.path=nextPath;entry.key=Key(nextPath);entry.label=target;Reload(true);
     }
    }finally{
     if(parent!=null)Marshal.ReleaseComObject(parent);
     if(pidl!=IntPtr.Zero)Marshal.FreeCoTaskMem(pidl);
     if(renamed!=IntPtr.Zero)Marshal.FreeCoTaskMem(renamed);
    }
   }
   public void Build(IntPtr owner,bool extended){
    root=CreatePopupMenu();if(root==IntPtr.Zero)throw new InvalidOperationException();
    Marshal.ThrowExceptionForHR(SHGetDesktopFolder(out folder));
    var id=typeof(IShellView).GUID;object obj;
    Marshal.ThrowExceptionForHR(folder.CreateViewObject(owner,ref id,out obj));shell=(IShellView)obj;
    id=typeof(IContextMenu).GUID;
    Marshal.ThrowExceptionForHR(shell.GetItemObject(0,ref id,out menu));
    Marshal.ThrowExceptionForHR(menu.QueryContextMenu(root,0,1,0x7fff,extended?0x100u:0u));
    advanced=menu as IContextMenu3;legacy=menu as IContextMenu2;
    bool handled=false;Forward(owner,0x117,root,IntPtr.Zero,ref handled);
    if(GetMenuItemCount(root)<1)throw new InvalidOperationException();
   }
   public IntPtr Forward(IntPtr owner,int msg,IntPtr wp,IntPtr lp,ref bool handled){
    IntPtr result=IntPtr.Zero;
    if(msg!=0x117&&msg!=0x2b&&msg!=0x2c&&msg!=0x120)return result;
    if(msg==0x117&&wp==display)return result;
    try{
     if(advanced!=null)handled=advanced.HandleMenuMsg2((uint)msg,wp,lp,out result)==0;
     else if(legacy!=null&&msg!=0x120)handled=legacy.HandleMenuMsg((uint)msg,wp,lp)==0;
    }catch{handled=false;}
    return result;
   }
   static void Require(bool ok){if(!ok)throw new InvalidOperationException("desktop menu");}
   void Detach(int pos,IntPtr sub){
    Require(RemoveMenu(root,(uint)pos,Position));
    if(sub!=IntPtr.Zero)detached.Add(sub);
   }
   void AddDisplay(int pos,string label){
    display=CreatePopupMenu();Require(display!=IntPtr.Zero);
    if(!InsertMenu(root,(uint)pos,Position|Popup,display,label)){DestroyMenu(display);display=IntPtr.Zero;Require(false);}
    var labels=new[]{L("大图标(&R)"),L("中等图标(&M)"),L("小图标(&N)")};
    for(int i=0;i<sizes.Length;i++)Require(AppendMenu(display,cfg.Size==sizes[i]?8u:0u,new IntPtr(Header+i),labels[i]));
    Require(AppendMenu(display,0x800,IntPtr.Zero,null));
    Require(AppendMenu(display,0,new IntPtr(Header+3),L("外观与吸附")+"…"));
   }
   public void Filter(){
    for(int pos=GetMenuItemCount(root)-1;pos>=0;pos--){
     string label=Caption(root,pos);
     var sub=GetSubMenu(root,pos);
     if(SortLabel(label)){Detach(pos,sub);continue;}
     if(sub==IntPtr.Zero){
      uint cmd=GetMenuItemID(root,pos);
      if(Verb(menu,cmd)=="refresh")refresh=cmd;
      continue;
     }
     // The folder view also supplies grouping and folder-only view styles.
     // Identify built-ins by their canonical verbs, independent of UI language.
     bool sort=false,group=false,icons=false;
     for(int j=0;j<GetMenuItemCount(sub);j++){
      string v=Verb(menu,GetMenuItemID(sub,j));
      if(v=="sortascending"||v=="sortdescending")sort=true;
      if(v=="groupascending"||v=="groupdescending")group=true;
      if(v=="viewlogicaliconsmedium")icons=true;
     }
     if(sort||group)Detach(pos,sub);
     else if(icons){Detach(pos,sub);AddDisplay(pos,label);}
    }
    Require(refresh!=0);
   }
   public uint Choose(HwndSource source,Pt point){
    source.AddHook(ForwardPopup);
    try{return TrackPopupMenuEx(root,0x102,point.X,point.Y,source.Handle,IntPtr.Zero);}
    finally{if(!source.IsDisposed)source.RemoveHook(ForwardPopup);}
   }
   IntPtr ForwardPopup(IntPtr h,int msg,IntPtr wp,IntPtr lp,ref bool handled){
    // The root was initialized once, before filtering.
    if(msg==0x117&&wp==root)return IntPtr.Zero;
    return Forward(h,msg,wp,lp,ref handled);
   }
   public void Execute(uint cmd,IntPtr owner,Pt point){
    if(cmd==refresh){Reload(true);return;}
    if(cmd==Header+3){ShowSettings(2);return;}
    if(cmd>=Header&&cmd<Header+3){
     cfg.Size=sizes[cmd-Header];SyncAll();Save();
     if(manager!=null&&manager.IsVisible&&pageIndex==2)RenderPage();
     return;
    }
    if(cmd==0||cmd>0x7fff)return;
    var verb=new IntPtr(cmd-1);
    var info=new InvokeInfo{size=Marshal.SizeOf(typeof(InvokeInfo)),mask=0x20004000,owner=owner,
     verb=verb,verbW=verb,show=1,point=point};
    Marshal.ThrowExceptionForHR(menu.InvokeCommand(ref info));
    itemsPending=true;
   }
   public void Dispose(){
    if(root!=IntPtr.Zero)DestroyMenu(root);
    foreach(var h in detached)DestroyMenu(h);
    if(menu!=null)Marshal.ReleaseComObject(menu);
    if(shell!=null)Marshal.ReleaseComObject(shell);
    if(folder!=null)Marshal.ReleaseComObject(folder);
   }
  }
  static void Basic(){
   var menu=new ContextMenu{Placement=PlacementMode.MousePoint,PlacementTarget=board};
   AddMenu(menu,L("查看桌面文件"),()=>Process.Start("explorer.exe","shell:desktop"));
   AddMenu(menu,L("刷新"),()=>Reload(true));
   AddMenu(menu,L("外观与吸附"),()=>ShowSettings(2));
   AddMenu(menu,L("切换到原桌面"),ToggleDesktop);
   menu.IsOpen=true;
  }
  public static void Show(Pt point,Entry clicked=null){
   if(showing||!active||!cfg.Enabled||done)return;
   showing=true;bool selected=false;
   try{
    using(var session=new PopupSession()){
     bool shift=(Keyboard.Modifiers&ModifierKeys.Shift)!=0;
     List<Entry> targets=null;
     if(clicked==null){
      session.Build(Handle(),shift);session.Filter();state="filtered";
     }else{
      if(!selection.Contains(clicked.key))SelectKeys(new HashSet<string>{clicked.key});
      targets=items.Where(t=>selection.Contains(t.key)).ToList();
      session.BuildFiles(Handle(),targets,shift);state="shell-items";
     }
     uint choice=MoreOptions;
     if(!shift&&!SystemParameters.HighContrast){
      try{
       choice=new FluentPopup(session,point).Choose();
       state=clicked==null?"fluent-desktop":"fluent-files";
      }catch(Exception err){state="classic-"+err.HResult;}
     }
     if(choice==MoreOptions&&active&&!done)choice=session.Choose(layer,point);
     if(choice!=0&&active&&cfg.Enabled&&!done){
      selected=true;
      if(targets!=null&&targets.Count==1&&session.Command(choice)=="rename")session.Rename(clicked,point);
      else session.Execute(choice,Handle(),point);
     }
    }
   }catch(Exception e){
    state="fallback-"+e.HResult;
    if(selected)Notice(L("这个菜单命令未能执行。"));
    else if(active&&!done){
     if(clicked==null)Basic();
     else{Notice(L("系统菜单暂时不可用，已在资源管理器中定位。"));OpenItem(clicked,true);}
    }
   }finally{showing=false;}
  }
  public static void Check(){
   Assert(SortLabel("排序方式(&O)")&&SortLabel("排序方式")&&SortLabel("Sort &by")&&!SortLabel("查看(&V)"),"menu match");
   var report=new StringBuilder();
   foreach(bool extended in new[]{false,true})using(var session=new PopupSession()){
    session.Build(Handle(),extended);
    var before=Enumerable.Range(0,GetMenuItemCount(session.root)).Select(n=>Caption(session.root,n)).ToList();
    session.Filter();
    var after=Enumerable.Range(0,GetMenuItemCount(session.root)).Select(n=>Caption(session.root,n)).ToList();
    Assert(before.Any(SortLabel)&&!after.Any(SortLabel),"sort suppressed");
    Assert(session.refresh>0&&session.display!=IntPtr.Zero,"refresh and view");
    foreach(string word in new[]{"查看","刷新","新建","粘贴","显示设置","个性化"})
     Assert(!before.Any(x=>x.Contains(word))||after.Any(x=>x.Contains(word)),"missing "+word);
    new FluentPopup(session,new Pt{X=150,Y=80},extended).Check(extended?"dark":"desktop");
    report.Append(" "+(extended?"shift":"normal")+"="+before.Count+"->"+after.Count);
   }
   var targets=new List<Entry>{new Entry{path=Path.Combine(Root,"Frost.png")}};
   for(int i=0;i<3;i++){
    using(var file=new PopupSession()){
     file.BuildFiles(Handle(),targets,false);
     var verbs=Enumerable.Range(0,GetMenuItemCount(file.root)).Select(n=>file.Command(GetMenuItemID(file.root,n))).Where(v=>v!="").ToList();
     new FluentPopup(file,new Pt{X=150,Y=80},false).Check("file"+i);
     report.Append(" file"+i+"="+verbs.Count);
     Assert(verbs.Contains("cut")&&(i==1||verbs.Contains("rename")),"cut and rename");
     Assert(verbs.Contains("copy")&&verbs.Contains("properties")&&verbs.Contains("delete"),"system file commands "+report);
    }
    if(i==0)targets.Add(new Entry{path=Path.Combine(Root,"QingmuDesk.exe")});
    else if(i==1)targets.RemoveAt(0);
   }
   var sample=new[]{DeskPath,Common}.Where(Directory.Exists)
    .SelectMany(path=>Directory.EnumerateFiles(path,"*.lnk")).FirstOrDefault();
   if(sample!=null)using(var link=new PopupSession()){
    link.BuildFiles(Handle(),new List<Entry>{new Entry{path=sample}},false);
    var verbs=Enumerable.Range(0,GetMenuItemCount(link.root)).Select(n=>link.Command(GetMenuItemID(link.root,n))).ToList();
    Assert(verbs.Contains("properties")&&verbs.Contains("copy")&&verbs.Contains("open"),"Windows shortcut");
    new FluentPopup(link,new Pt{X=150,Y=80},false).Check("shortcut");
    report.Append(" shortcut=true");
   }
   Log("PASS Win11 desktop, light/dark, toolbar, private desktop shell menu, no sort, view/refresh/paste/new preserved, native PNG/multi/EXE menus"+report);
  }
 }
}
