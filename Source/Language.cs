partial class Desk {
 // Store the choice separately from the Windows display language. No changes
 // to CurrentCulture: geometry, media metadata and file paths are not UI text.
 static class Locale {
  public static readonly string[] Codes={"zh-CN","zh-TW","en-US","fr-FR","de-DE","ru-RU","es-ES","ja-JP"};
  public static readonly string[] Names={"简体中文","繁體中文","English","Français","Deutsch","Русский","Español","日本語"};
  [DllImport("kernel32.dll")]static extern ushort GetUserDefaultUILanguage();
  static string WindowsLanguage(){
   try{return CultureInfo.GetCultureInfo(GetUserDefaultUILanguage()).Name;}
   catch(CultureNotFoundException){return CultureInfo.CurrentUICulture.Name;}
  }
  public static int Resolve(string language){
   var tag=(language??"").Trim().Replace('_','-').ToLowerInvariant().Split('-');
   if(tag[0]=="zh"){
    if(tag.Contains("hans")||tag.Contains("chs"))return 0;
    return tag.Any(p=>p=="hant"||p=="cht"||p=="tw"||p=="hk"||p=="mo")?1:0;
   }
   for(int i=2;i<Codes.Length;i++)if(Codes[i].StartsWith(tag[0]+"-",StringComparison.OrdinalIgnoreCase))return i;
   return 2;
  }
  public static readonly int SystemIndex=Resolve(WindowsLanguage());
  public static int Index=SystemIndex;
  public static CultureInfo Culture{get{return CultureInfo.GetCultureInfo(Codes[Index]);}}
  public static bool EastAsian{get{return Index<2||Index==7;}}
  public static readonly Dictionary<string,string[]> Catalog=new Dictionary<string,string[]>(StringComparer.Ordinal);
  static Locale(){
   using(var input=typeof(Desk).Assembly.GetManifestResourceStream("Languages.txt"))
   using(var reader=new StreamReader(input,Encoding.UTF8)){
    string row;
    while((row=reader.ReadLine())!=null){
     if(string.IsNullOrWhiteSpace(row))continue;
     var columns=row.Split('|');
     if(columns.Length!=Codes.Length||columns.Any(string.IsNullOrWhiteSpace))throw new InvalidDataException(columns[0]);
     Catalog.Add(columns[0],columns);
    }
   }
  }
  public static void Use(string preference){
   Index=preference=="auto"?SystemIndex:Resolve(preference);
  }
  public static bool Matches(string label,string key){
   return Catalog[key].Contains(label,StringComparer.OrdinalIgnoreCase);
  }
 }
 static string L(string key){
  if(string.IsNullOrEmpty(key))return "";
  return Locale.Catalog[key][Locale.Index];
 }
 static string LF(string key,params object[] args){return string.Format(Locale.Culture,L(key),args);}
 static string StudioTitle{get{return Title+"  ·  "+L("控制中心");}}
 static string TrayHint{get{return Title+" · "+L("单击管理");}}
 static Action refreshChrome;
 static TextBlock FixedLabel(string key,double size,string color="#FFF3F1FA",bool bold=false){
  var label=LeftText(L(key),size,color,bold);
  refreshChrome+=()=>label.Text=L(key);
  return label;
 }
 static void ChangeLanguage(string choice){
  if(choice==cfg.Language)return;
  cfg.Language=choice;Locale.Use(choice);
  if(tray!=null)tray.Text=TrayHint;
  if(manager!=null){
   manager.Title=StudioTitle;refreshChrome();RefreshLogin(true);RenderPage();
  }
  if(island!=null){
   island.Title=Title+" · "+L("灵动岛");
   FillIslandMenu(islandMenu);BuildContent();
  }
  foreach(var frame in frames)frame.RefreshCommands();
  Save();
 }
 static ControlTemplate languageSkin,choiceSkin;
 static ComboBox languageBox;
 static UIElement LanguageRow(){
  if(languageSkin==null){
   const string ns="xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'";
   languageSkin=(ControlTemplate)System.Windows.Markup.XamlReader.Parse("<ControlTemplate "+ns+@" TargetType='ComboBox'>
    <Grid>
     <ToggleButton x:Name='drop' Focusable='False' ClickMode='Press' IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'>
      <ToggleButton.Template><ControlTemplate TargetType='ToggleButton'>
       <Border x:Name='bg' CornerRadius='11' BorderBrush='#60B6E4FF' BorderThickness='1' Background='#223A91C5'/>
       <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='bg' Property='Background' Value='#464EB4E9'/></Trigger>
        <Trigger Property='IsChecked' Value='True'><Setter TargetName='bg' Property='BorderBrush' Value='#BC9EEFFF'/></Trigger>
       </ControlTemplate.Triggers>
      </ControlTemplate></ToggleButton.Template>
     </ToggleButton>
     <DockPanel IsHitTestVisible='False' Margin='12,0'>
      <TextBlock Text='&#xE774;' FontSize='15' FontFamily='Segoe Fluent Icons, Segoe MDL2 Assets' Foreground='#A3EBFF' VerticalAlignment='Center'/>
      <TextBlock DockPanel.Dock='Right' Text='&#xE70D;' FontSize='11' FontFamily='Segoe Fluent Icons, Segoe MDL2 Assets' Foreground='#C3E8FB' VerticalAlignment='Center'/>
      <ContentPresenter Content='{TemplateBinding SelectionBoxItem}' VerticalAlignment='Center' HorizontalAlignment='Center' Margin='5,0'/>
     </DockPanel>
     <Popup Name='PART_Popup' IsOpen='{TemplateBinding IsDropDownOpen}' Placement='Bottom' AllowsTransparency='True' Focusable='False' VerticalOffset='3'>
      <Border CornerRadius='14' BorderBrush='#7195C4DE' Background='#FB152A44' BorderThickness='1' Padding='5' Width='{Binding ActualWidth,RelativeSource={RelativeSource TemplatedParent}}'>
       <ScrollViewer MaxHeight='310' VerticalScrollBarVisibility='Auto' HorizontalScrollBarVisibility='Disabled'>
        <ItemsPresenter KeyboardNavigation.DirectionalNavigation='Contained'/>
       </ScrollViewer>
      </Border>
     </Popup>
    </Grid>
    <ControlTemplate.Triggers>
     <Trigger Property='IsKeyboardFocusWithin' Value='True'><Setter TargetName='drop' Property='Opacity' Value='0.85'/></Trigger>
    </ControlTemplate.Triggers>
   </ControlTemplate>");
   choiceSkin=(ControlTemplate)System.Windows.Markup.XamlReader.Parse("<ControlTemplate "+ns+@" TargetType='ComboBoxItem'>
    <Border x:Name='row' Background='Transparent' Padding='11,0' Height='32' CornerRadius='9'>
     <DockPanel VerticalAlignment='Center'>
      <TextBlock x:Name='tick' DockPanel.Dock='Right' Text='&#xE73E;' FontFamily='Segoe Fluent Icons, Segoe MDL2 Assets' Foreground='#8CE8FF' Opacity='0' VerticalAlignment='Center'/>
      <ContentPresenter VerticalAlignment='Center'/>
     </DockPanel>
    </Border>
    <ControlTemplate.Triggers>
     <Trigger Property='IsSelected' Value='True'><Setter TargetName='row' Property='Background' Value='#304FB9FE'/><Setter TargetName='tick' Property='Opacity' Value='1'/></Trigger>
     <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='row' Property='Background' Value='#405CBFF1'/></Trigger>
    </ControlTemplate.Triggers>
   </ControlTemplate>");
  }
  var style=new Style(typeof(ComboBoxItem));style.Setters.Add(new Setter(Control.TemplateProperty,choiceSkin));
  style.Setters.Add(new Setter(Control.ForegroundProperty,Brushes.White));
  var picker=languageBox=new ComboBox{Template=languageSkin,ItemContainerStyle=style,Height=34,Width=252,Cursor=Cursors.Hand,
   VerticalAlignment=VerticalAlignment.Center,Foreground=Brushes.White,FontFamily=new FontFamily("Segoe UI, Microsoft YaHei UI, Yu Gothic UI"),FontSize=13};
  picker.Items.Add(L("跟随系统")+" · "+Locale.Names[Locale.SystemIndex]);
  foreach(string name in Locale.Names)picker.Items.Add(name);
  picker.SelectedIndex=cfg.Language=="auto"?0:Locale.Index+1;
  System.Windows.Automation.AutomationProperties.SetName(picker,L("语言"));
  Action apply=()=>{
   if(picker!=languageBox||picker.SelectedIndex<0)return;
   bool focused=picker.IsKeyboardFocusWithin;
   ChangeLanguage(picker.SelectedIndex==0?"auto":Locale.Codes[picker.SelectedIndex-1]);
   if(focused&&languageBox!=null&&languageBox!=picker)languageBox.Focus();
  };
  picker.DropDownClosed+=(s,e)=>apply();
  picker.SelectionChanged+=(s,e)=>{if(!picker.IsDropDownOpen)apply();};
  picker.PreviewMouseWheel+=(s,e)=>{if(!picker.IsDropDownOpen){e.Handled=true;managerScroll.ScrollToVerticalOffset(managerScroll.VerticalOffset-e.Delta*.4);}};
  return Row(LeftText(L("语言"),14),picker,46);
 }
}

partial class Desk {
 static byte[] GlassPixels(BitmapSource wallpaper){
  var original=backdrop;
  try{
   backdrop=wallpaper;
   var sample=new IslandGlass();
   sample.Measure(new Size(556,306));sample.Arrange(new Rect(0,0,556,306));
   var rect=new Rect(Mid-172,6,344,208);sample.Update(rect,29,1);
   var bmp=new RenderTargetBitmap(556,306,96,96,PixelFormats.Pbgra32);bmp.Render(sample);
   var pixel=new byte[556*306*4];bmp.CopyPixels(pixel,556*4,0);return pixel;
  }finally{backdrop=original;}
 }
 static void CheckLanguages(){
  foreach(string t in new[]{"zh-HK","zh-MO","zh-Hant","zh-TW","zh-CHT"})Assert(Locale.Resolve(t)==1,t);
  foreach(string t in new[]{"zh-CN","zh-Hans","zh-SG","zh-Hans-HK"})Assert(Locale.Resolve(t)==0,t);
  foreach(string t in new[]{"en-GB","ko-KR","it-IT","ar-EG","pt-BR","",null})Assert(Locale.Resolve(t)==2,"fallback "+t);
  Assert(Locale.Resolve("fr-CA")==3&&Locale.Resolve("de-AT")==4&&Locale.Resolve("ru-RU")==5&&Locale.Resolve("es-MX")==6&&Locale.Resolve("ja-JP")==7,"locales");
  var names=cfg.Cards.Select(c=>c.Name).ToArray();
  var old=Encode();old.Root.Attribute("Language").Remove();
  Assert(Decode(old).Language=="auto","existing settings");
  var pixels=GlassPixels(backdrop);
  int alpha=pixels[4*(556*110+278)+3];
  Assert(alpha>180&&alpha<255&&pixels.SequenceEqual(GlassPixels(null)),"translucent, no wallpaper");
  ShowSettings(2);manager.Width=716;
  manager.UpdateLayout();languageBox.ApplyTemplate();
  var popup=(Popup)languageBox.Template.FindName("PART_Popup",languageBox);
  var body=(FrameworkElement)popup.Child;body.Measure(new Size(252,360));body.Arrange(new Rect(0,0,252,body.DesiredSize.Height));body.UpdateLayout();
  Assert(popup!=null&&languageBox.Items.Count==9&&languageBox.SelectedIndex==0,"language popup template");
  for(int i=0;i<8;i++){
   languageBox.SelectedIndex=i+1;
   Assert(Locale.Index==i&&languageBox.SelectedIndex==i+1&&languageBox.Items.Count==9,"language picker "+i);
   Assert(Decode(Encode()).Language==Locale.Codes[i]&&cfg.Cards.Select(c=>c.Name).SequenceEqual(names),"choice and user data "+i);
   Assert(manager.Title==StudioTitle&&((TextBlock)content.Children[0]).Text==L("外观与吸附"),"translated manager");
   foreach(var pair in Locale.Catalog)string.Format(Locale.Culture,pair.Value[i],2,5,10);
   Paint(manager,"lang-"+i);
   for(int n=0;n<3;n++){
    Switch(n);Expand(true);RefreshIsland();
    Assert(islandChoices.Count(c=>c.IsChecked)==1&&islandChoices[n].IsChecked&&(string)islandChoices[n].Header==modes[n],"island mode");
    if(i==2||i==7)Paint(island,"island-"+i+"-"+n);
    Expand(false);
   }
   islandMenu.Measure(new Size(450,750));islandMenu.Arrange(new Rect(islandMenu.DesiredSize));islandMenu.UpdateLayout();
   Assert(islandMenu.ActualHeight>260&&islandMenu.Items.Count==9,"island menu");
   if(i==0||i==2||i==5)Snapshot(islandMenu,"island-menu-"+i);
   ShowSettings(0);manager.UpdateLayout();if(i==3||i==5)Paint(manager,"cards-"+i);
   Switch(1);ShowSettings(1);manager.UpdateLayout();if(i==3||i==5)Paint(manager,"performance-"+i);
   ShowSettings(2);
  }
  languageBox.SelectedIndex=0;
  Assert(cfg.Language=="auto"&&Locale.Index==Locale.SystemIndex,"follow system");
  Log("PASS "+Locale.Catalog.Count+" x 8 language resources, variants, English fallback, settings, 24 island views, menu selection, glass alpha="+alpha+" with and without wallpaper, auto="+Locale.Codes[Locale.Index]);
 }
}
