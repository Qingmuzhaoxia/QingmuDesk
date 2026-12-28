partial class Desk {
 static partial class DesktopMenu {
  [DllImport("user32.dll")]static extern uint GetMenuState(IntPtr menu,uint item,uint flags);
  const uint MoreOptions=0xfffe;
  // Keep the Shell session alive until the popup and all its children have closed.
  sealed class FluentPopup {
   sealed class ActionItem {
    public uint id; public int pos; public IntPtr sub;
    public string name,hint,key; public bool disabled,tick;
   }
   sealed class Skin {
    public readonly ControlTemplate panel,row,line,button;
    public readonly string ink,accent;
    ControlTemplate Parse(string target,string body,bool dark){
     string xml="<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='"+target+"'>"+body+"</ControlTemplate>";
     return (ControlTemplate)System.Windows.Markup.XamlReader.Parse(xml
      .Replace("@surface",dark?"#EB262628":"#E8FCFBFC").Replace("@rim",dark?"#32FFFFFF":"#23000000")
      .Replace("@hover",dark?"#14FFFFFF":"#0D000000").Replace("@press",dark?"#22FFFFFF":"#18000000")
      .Replace("@muted",dark?"#CECBCD":"#625F62").Replace("@rule",dark?"#20FFFFFF":"#19000000")
      .Replace("@solid",dark?"#FF29292B":"#FFFAF9FA"));
    }
    public Skin(bool dark){
     ink=dark?"#F7F7F7":"#1C1C1C";accent=dark?"#68CDFF":"#006FBB";
     const string items=@"<ScrollViewer VerticalScrollBarVisibility='Auto' HorizontalScrollBarVisibility='Disabled' Focusable='False'>
        <StackPanel IsItemsHost='True' KeyboardNavigation.DirectionalNavigation='Cycle'/></ScrollViewer>";
     panel=Parse("ContextMenu",@"
      <Grid Margin='12,9,12,16'>
       <Border Background='{TemplateBinding Background}' CornerRadius='8' Margin='1'>
        <Border.Effect><DropShadowEffect BlurRadius='16' Direction='270' ShadowDepth='4' Opacity='.23'/></Border.Effect>
       </Border>
       <Border CornerRadius='9' Background='@surface' BorderBrush='@rim' BorderThickness='1' Padding='4'>
        <DockPanel>
         <ContentPresenter Content='{TemplateBinding Tag}' DockPanel.Dock='Top'/>"+items+@"
        </DockPanel>
       </Border>
      </Grid>",dark);
     line=Parse("Separator","<Border Height='1' Background='@rule' Margin='3,4'/>",dark);
     button=Parse("Button",@"
      <Border x:Name='bg' Background='Transparent' CornerRadius='5'>
       <ContentPresenter VerticalAlignment='Center' HorizontalAlignment='Center'/>
      </Border>
      <ControlTemplate.Triggers>
       <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='bg' Property='Background' Value='@hover'/></Trigger>
       <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='bg' Property='Background' Value='@hover'/></Trigger>
       <Trigger Property='IsPressed' Value='True'><Setter TargetName='bg' Property='Background' Value='@press'/></Trigger>
       <Trigger Property='IsEnabled' Value='False'><Setter TargetName='bg' Property='Opacity' Value='.42'/></Trigger>
      </ControlTemplate.Triggers>",dark);
     row=Parse("MenuItem",@"
      <Border x:Name='hot' Background='Transparent' CornerRadius='5' Height='33' Padding='5,0,11,0'>
       <Grid>
        <Grid.ColumnDefinitions>
         <ColumnDefinition Width='29'/><ColumnDefinition Width='*'/><ColumnDefinition Width='Auto'/>
        </Grid.ColumnDefinitions>
        <ContentPresenter ContentSource='Icon' VerticalAlignment='Center' HorizontalAlignment='Center'/>
        <ContentPresenter Grid.Column='1' ContentSource='Header' Margin='5,0,6,0' VerticalAlignment='Center'/>
        <TextBlock Grid.Column='2' Text='{TemplateBinding InputGestureText}' Foreground='@muted' FontFamily='Segoe UI' FontSize='12' VerticalAlignment='Center'/>
        <TextBlock x:Name='arrow' Grid.Column='2' Visibility='Collapsed' Foreground='@muted' FontFamily='Segoe Fluent Icons, Segoe MDL2 Assets' FontSize='11' Text='&#xE76C;' VerticalAlignment='Center'/>
        <Popup x:Name='PART_Popup' IsOpen='{Binding IsSubmenuOpen, RelativeSource={RelativeSource TemplatedParent}}'
         Placement='Right' HorizontalOffset='-10' VerticalOffset='-11' AllowsTransparency='True' Focusable='False' PopupAnimation='Fade'>
         <Grid Margin='10,7,10,14' Width='242'>
          <Border Background='@solid' CornerRadius='8'>
           <Border.Effect><DropShadowEffect BlurRadius='13' ShadowDepth='3' Direction='270' Opacity='.2'/></Border.Effect>
          </Border>
          <Border BorderThickness='1' BorderBrush='@rim' CornerRadius='8' Padding='4' Background='Transparent'>"+items+@"</Border>
         </Grid>
        </Popup>
       </Grid>
      </Border>
      <ControlTemplate.Triggers>
       <Trigger Property='HasItems' Value='True'><Setter TargetName='arrow' Property='Visibility' Value='Visible'/></Trigger>
       <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='hot' Property='Background' Value='@hover'/></Trigger>
       <Trigger Property='IsSubmenuOpen' Value='True'><Setter TargetName='hot' Property='Background' Value='@hover'/></Trigger>
       <Trigger Property='IsEnabled' Value='False'><Setter TargetName='hot' Property='Opacity' Value='.43'/></Trigger>
      </ControlTemplate.Triggers>",dark);
    }
   }
   static readonly Skin[] skins=new Skin[2];
   readonly Skin skin;
   readonly PopupSession source;
   readonly ContextMenu popup;
   readonly List<ActionItem> entries;
   uint picked;
   bool closed;
   static bool DarkMode(){
    try{return Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1))==0;}catch{return false;}
   }
   // Only change captions for known verbs. Keep the Shell command IDs,
   // dynamic undo titles, and third-party extension text untouched.
   static readonly Dictionary<string,string> commandLabels=new Dictionary<string,string>{
    {"view","查看"},{"refresh","刷新"},{"paste","粘贴"},{"pastelink","粘贴快捷方式"},{"new","新建"},
    {"display","显示设置"},{"personalize","个性化"},{"open","打开"},{"openwith","打开方式"},
    {"openlocation","打开文件所在的位置"},{"opencontaining","打开文件所在的位置"},{"runas","以管理员身份运行"},
    {"pintohome","固定到快速访问"},{"pintostartscreen","固定到开始屏幕"},{"unpinfromhome","从快速访问取消固定"},
    {"unpinfromstart","从开始屏幕取消固定"},{"setdesktopwallpaper","设为桌面背景"},{"print","打印"},
    {"cut","剪切"},{"copy","复制"},{"rename","重命名"},{"delete","删除"},{"windows.modernshare","共享"},
    {"copyaspath","复制文件地址"},{"properties","属性"}
   };
   IEnumerable<ActionItem> Read(IntPtr handle){
    for(int i=0;i<GetMenuItemCount(handle);i++){
     uint flags=GetMenuState(handle,(uint)i,Position);
     if(flags==uint.MaxValue)continue;
     if((flags&0x800)!=0&&GetSubMenu(handle,i)==IntPtr.Zero){yield return null;continue;}
     var parts=Caption(handle,i).Split('\t');
     string name=Regex.Replace(parts[0].TrimEnd('\u200b',' '),@"\s*[\(（]&?\w[\)）]\s*$","").Replace("&&","\u0001").Replace("&","").Replace("\u0001","&").Trim();
     var sub=GetSubMenu(handle,i);
     uint id=GetMenuItemID(handle,i);
     if(name.Length==0||(sub==IntPtr.Zero&&(id==0||id==uint.MaxValue)))continue;
     string key=handle==source.root?source.Command(id).ToLowerInvariant():"";
     if(sub!=IntPtr.Zero){
      if(sub==source.display)key="view";
      else if(Locale.Matches(name,"新建"))key="new";
      else if(Locale.Matches(name,"打开方式")||name=="開啟方式")key="openwith";
      
     }
     if(key==""||key=="openas"){
      if(Locale.Matches(name,"粘贴快捷方式"))key="pastelink";
      if(name.StartsWith("撤消")||name.StartsWith("撤销"))key="undo";
      if(name.StartsWith("重做"))key="redo";
      if(Locale.Matches(name,"打开方式")||name=="開啟方式")key="openwith";
      if(Locale.Matches(name,"打开文件所在的位置")||name=="打开文件位置")key="openlocation";
     }
     string label;
     if(handle==source.root&&commandLabels.TryGetValue(key,out label))name=L(label);
     yield return new ActionItem{id=id,pos=i,sub=sub,name=name,hint=parts.Length>1?parts[1]:"",key=key,disabled=(flags&3)!=0,tick=(flags&8)!=0};
    }
   }
   FrameworkElement Mark(string key,bool tick=false){
    string glyph;bool accent=false;
    switch(key){
     case "view":
      var tiles=new UniformGrid{Rows=2,Columns=2,Width=17,Height=17};
      for(int n=0;n<4;n++)tiles.Children.Add(new Border{Margin=new Thickness(1.1),BorderBrush=B(skin.ink),
       BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(1.8),RenderTransformOrigin=new Point(.5,.5),
       RenderTransform=new RotateTransform(n==1?18:0)});
      return tiles;
     case "refresh":glyph="\uE72C";break;
     case "paste":case "pastelink":glyph="\uE77F";break;
     case "undo":glyph="\uE7A7";accent=true;break;
     case "redo":glyph="\uE7A6";accent=true;break;
     case "new":glyph="\uECC8";break;
     case "display":glyph="\uE7F4";break;
     case "personalize":glyph="\uE790";accent=true;break;
     case "open":glyph="\uE8E5";break;
     case "openwith":glyph="\uE8A5";break;
     case "openlocation":case "opencontaining":glyph="\uE838";break;
     case "runas":glyph="\uEA18";accent=true;break;
     case "pintohome":case "pintohomefile":case "pintostartscreen":glyph="\uE718";break;
     case "unpinfromhome":case "unpinfromstart":glyph="\uE77A";break;
     case "setdesktopwallpaper":glyph="\uE91B";break;
     case "print":glyph="\uE749";break;
     case "cut":glyph="\uE8C6";break;
     case "copy":glyph="\uE8C8";break;
     case "rename":glyph="\uE8AC";break;
     case "delete":glyph="\uE74D";break;
     case "windows.modernshare":glyph="\uE72D";break;
     case "copyaspath":glyph="\uE71B";break;
     case "properties":glyph="\uE946";break;
     case "more":glyph="\uE8A7";break;
     default:glyph="\uE8A5";break;
    }
    if(tick){glyph="\uE73E";accent=true;}
    var icon=Symbol(glyph,16);icon.Foreground=B(accent?skin.accent:skin.ink);
    if(key!="pastelink")return icon;
    var layer=new Grid{Width=20,Height=20};layer.Children.Add(icon);
    var badge=new System.Windows.Shapes.Path{Data=Geometry.Parse("M 2.5,7.5 L 7.5,2.5 M 3,2.5 L 7.5,2.5 L 7.5,7"),
     Stroke=Brushes.White,StrokeThickness=1.15,StrokeLineJoin=PenLineJoin.Round};
    layer.Children.Add(new Border{CornerRadius=new CornerRadius(2),VerticalAlignment=VerticalAlignment.Bottom,
     HorizontalAlignment=HorizontalAlignment.Right,Background=B("#0078D4"),Width=10,Height=10,Child=badge});
    return layer;
   }
   void Pick(uint id){
    if(closed)return;
    picked=id;popup.IsOpen=false;
   }
   Separator Divider(){return new Separator{Template=skin.line,Focusable=false};}
   void Populate(MenuItem parent,ActionItem action){
    if(closed)return;
    bool handled=false;
    source.Forward(Handle(),0x117,action.sub,new IntPtr(action.pos),ref handled);
    parent.Items.Clear();
    bool gap=false;
    foreach(var child in Read(action.sub)){
     if(child==null){gap=parent.Items.Count!=0;continue;}
     if(gap)parent.Items.Add(Divider());
     gap=false;
     if(action.key=="new"&&Locale.Matches(child.name,"文件夹")){child.key="openlocation";child.name=L("文件夹");}
     if(action.key=="new"&&Locale.Matches(child.name,"快捷方式")){child.key="pastelink";child.name=L("快捷方式");}
     if(child.name==L("外观与吸附")+"…")child.key="personalize";
     parent.Items.Add(Row(child));
    }
    if(parent.Items.Count==0||(action.key=="new"&&parent.Items.Count<5)){
     if(parent.Items.Count!=0)parent.Items.Add(Divider());
     var more=More();more.hint="";parent.Items.Add(Row(more));
    }
   }
   MenuItem Row(ActionItem action){
    var label=new TextBlock{Text=action.name,TextTrimming=TextTrimming.CharacterEllipsis,Foreground=B(skin.ink)};
    var row=new MenuItem{Foreground=B(skin.ink),Template=skin.row,Header=label,Icon=Mark(action.key,action.tick),IsEnabled=!action.disabled,
     InputGestureText=action.hint,StaysOpenOnClick=true,Tag=action};
    System.Windows.Automation.AutomationProperties.SetName(row,action.name);
    if(action.name.Length>12)row.ToolTip=action.name;
    if(action.sub!=IntPtr.Zero){
     row.Items.Add(new MenuItem());
     bool loaded=false;
     row.SubmenuOpened+=(s,e)=>{
      if(loaded||closed||e.OriginalSource!=row)return;
      loaded=true;Populate(row,action);
     };
    }else row.Click+=(s,e)=>{if(e.OriginalSource==row){e.Handled=true;Pick(action.id);}};
    return row;
   }
   void Group(params string[] keys){
    bool gap=popup.Items.Count!=0;
    foreach(string key in keys){
     var action=entries.FirstOrDefault(x=>x.key==key);
     if(action==null)continue;
     if(gap)popup.Items.Add(Divider());
     gap=false;popup.Items.Add(Row(action));
    }
   }
   ActionItem More(){return new ActionItem{id=MoreOptions,name=L("显示更多选项"),key="more",hint="Shift+F10"};}
   void Toolbar(){
    var tools=new UniformGrid{Rows=1,Margin=new Thickness(2,0,2,0)};
    foreach(string key in new[]{"cut","copy","paste","rename","windows.modernshare","delete"}){
     var action=entries.FirstOrDefault(x=>x.key==key&&x.sub==IntPtr.Zero);
     if(action==null)continue;
     var btn=new System.Windows.Controls.Button{Content=Mark(key),ToolTip=action.name,Template=skin.button,Height=36,
      Tag=action,IsEnabled=!action.disabled};
     System.Windows.Automation.AutomationProperties.SetName(btn,action.name);
     ToolTipService.SetInitialShowDelay(btn,300);
     btn.Click+=(s,e)=>{e.Handled=true;Pick(action.id);};
     tools.Children.Add(btn);
    }
    if(tools.Children.Count!=0){
     var top=new StackPanel();top.Children.Add(tools);top.Children.Add(Divider());popup.Tag=top;
    }
   }
   public FluentPopup(PopupSession session,Pt pt,bool? dark=null){
    source=session;
    int index=(dark??DarkMode())?1:0;
    skin=skins[index]??(skins[index]=new Skin(index==1));
    var frost=FrostLens();
    FrostAt(frost,new Rect(pt.X/dpi,pt.Y/dpi,260,330));
    popup=new ContextMenu{Template=skin.panel,Width=284,MaxHeight=Math.Max(150,SystemParameters.WorkArea.Height-6),
     Background=backdrop==null?B(index==1?"#272629":"#FAF9FA"):frost,FontFamily=new FontFamily("Microsoft YaHei UI, Segoe UI"),
     FontSize=14,PlacementTarget=board,Placement=PlacementMode.AbsolutePoint,HorizontalOffset=pt.X/dpi-12,VerticalOffset=pt.Y/dpi-9,
     UseLayoutRounding=true,SnapsToDevicePixels=true};
    TextOptions.SetTextFormattingMode(popup,TextFormattingMode.Display);
    popup.PreviewKeyDown+=(s,e)=>{
     if(e.Key==System.Windows.Input.Key.F10&&(Keyboard.Modifiers&ModifierKeys.Shift)!=0){e.Handled=true;Pick(MoreOptions);}
    };
    entries=Read(source.root).Where(a=>a!=null).ToList();
    if(source.refresh!=0){
     Group("view","refresh");
     Group("paste","pastelink","undo","redo");
     Group("new");
     Group("display","personalize");
    }else{
     Toolbar();
     Group("open","runas","openlocation","opencontaining","openwith","setdesktopwallpaper","print");
     Group("pintohome","pintohomefile","unpinfromhome","pintostartscreen","unpinfromstart");
     Group("copyaspath","properties");
    }
    entries.Add(More());Group("more");
   }
   public uint Choose(){
    var frame=new DispatcherFrame();
    popup.Closed+=(s,e)=>{closed=true;frame.Continue=false;};
    try{
     popup.IsOpen=true;
     if(popup.IsOpen&&!closed)Dispatcher.PushFrame(frame);
     return picked;
    }finally{closed=true;popup.IsOpen=false;}
   }
   public void Check(string name){
    var rows=popup.Items.OfType<MenuItem>().Select(r=>(ActionItem)r.Tag).ToList();
    Assert(rows.Last().id==MoreOptions&&!rows.Any(x=>SortLabel(x.name)),"menu grouping");
    if(source.refresh!=0){
     foreach(string key in new[]{"undo","pastelink","redo","paste","personalize"})
      Assert(!entries.Any(a=>a.key==key)||rows.Any(a=>a.key==key),"missing "+key);
     Assert(rows.Any(x=>x.id==source.refresh)&&rows.Any(x=>x.key=="new")&&rows.Any(x=>x.key=="display"),"Win11 desktop");
     var view=popup.Items.OfType<MenuItem>().First(r=>((ActionItem)r.Tag).key=="view");
     Populate(view,(ActionItem)view.Tag);
     Assert(view.Items.Count==5,"size options");
    }else{
     Assert(rows.Any(x=>x.key=="properties")&&popup.Tag!=null,"Win11 file");
     var strip=(UniformGrid)((StackPanel)popup.Tag).Children[0];
     Assert(strip.Children.Count>=3,"file toolbar");
    }
    popup.Measure(new Size(400,950));popup.Arrange(new Rect(popup.DesiredSize));popup.UpdateLayout();
    Assert(popup.ActualHeight>120,"menu layout");
    Snapshot(popup,"menu-"+name);
    if(name=="desktop"||name=="file0"){
     // Exercise the actual popup and routed events without invoking any Shell operation.
     var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(135)};
     uint expected=0;string result="";int stage=0;
     string key=name=="desktop"?"new":"openwith";
     var item=popup.Items.OfType<MenuItem>().First(r=>((ActionItem)r.Tag).key==key);
     timer.Tick+=(s,e)=>{
      try{
       if(stage++==0){
        item.IsSubmenuOpen=true;return;
       }
       timer.Stop();
       var children=item.Items.OfType<MenuItem>().Where(r=>r.Tag!=null).ToList();
       if(!children.Any(r=>((ActionItem)r.Tag).id!=MoreOptions)||!item.IsSubmenuOpen)result="missing "+key;
       if(name=="desktop"){
        var btn=popup.Items.OfType<MenuItem>().First(r=>((ActionItem)r.Tag).key=="refresh");
        expected=source.refresh;btn.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent,btn));
       }else{
        var strip=(UniformGrid)((StackPanel)popup.Tag).Children[0];
        var b=strip.Children.OfType<System.Windows.Controls.Button>().First(r=>((ActionItem)r.Tag).key=="copy");
        expected=((ActionItem)b.Tag).id;b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent,b));
       }
      }catch(Exception ex){result=ex.Message;}
      finally{if(stage>1||result!="")popup.IsOpen=false;}
     };
     timer.Start();uint selected=Choose();timer.Stop();
     Assert(result==""&&selected!=0&&selected==expected,"click test "+key+" "+result+" "+selected+"/"+expected);
    }
   }
  }
 }
}
