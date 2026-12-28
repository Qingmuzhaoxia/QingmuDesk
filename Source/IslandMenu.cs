partial class Desk {
 // Retain WPF menu keyboard navigation, focus, placement and dismissal.
 static class IslandSkin {
  static ControlTemplate Template(string target,string markup){
   return (ControlTemplate)System.Windows.Markup.XamlReader.Parse(
    "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='"+target+"'>"+markup+"</ControlTemplate>");
  }
  public static readonly ControlTemplate Panel=Template("ContextMenu",@"
   <Grid Margin='12,8,12,15'>
    <Border CornerRadius='18' Background='#800A142A' Margin='1'>
     <Border.Effect><DropShadowEffect BlurRadius='16' Direction='270' ShadowDepth='3' Opacity='.36'/></Border.Effect>
    </Border>
    <Border CornerRadius='18' Padding='7' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' Background='{TemplateBinding Background}'>
     <ScrollViewer VerticalScrollBarVisibility='Auto' HorizontalScrollBarVisibility='Disabled' Focusable='False'>
      <StackPanel IsItemsHost='True' KeyboardNavigation.DirectionalNavigation='Cycle'/>
     </ScrollViewer>
    </Border>
   </Grid>");
  public static readonly ControlTemplate Line=Template("Separator","<Border Background='#29B0D9F4' Height='1' Margin='10,5'/>");
  public static readonly ControlTemplate Row=Template("MenuItem",@"
   <Border x:Name='row' Background='Transparent' CornerRadius='11' Height='36' Margin='0,1'>
    <DockPanel LastChildFill='True' Margin='12,0'>
     <ContentPresenter ContentSource='Icon' Width='19' VerticalAlignment='Center' Margin='0,0,12,0'/>
     <TextBlock x:Name='tick' DockPanel.Dock='Right' FontFamily='Segoe Fluent Icons, Segoe MDL2 Assets' FontSize='13'
      Text='&#xE73E;' Foreground='#95F2FF' Margin='9,0,2,0' Visibility='Collapsed' VerticalAlignment='Center'/>
     <ContentPresenter ContentSource='Header' VerticalAlignment='Center'/>
    </DockPanel>
   </Border>
   <ControlTemplate.Triggers>
    <Trigger Property='IsChecked' Value='True'>
     <Setter TargetName='tick' Property='Visibility' Value='Visible'/>
     <Setter TargetName='row' Property='Background' Value='#3057C8FF'/>
     <Setter Property='Foreground' Value='#C0F7FF'/>
    </Trigger>
    <Trigger Property='IsHighlighted' Value='True'>
     <Setter TargetName='row' Property='Background' Value='#435CB8F7'/>
    </Trigger>
    <MultiTrigger>
     <MultiTrigger.Conditions><Condition Property='IsHighlighted' Value='True'/><Condition Property='Tag' Value='exit'/></MultiTrigger.Conditions>
     <Setter TargetName='row' Property='Background' Value='#38FF8394'/>
    </MultiTrigger>
   </ControlTemplate.Triggers>");
 }
 static void StyleIslandMenu(ContextMenu menu){
  menu.Template=IslandSkin.Panel;
  menu.Background=Blend("#EE2A496B","#F311203B",68);menu.BorderBrush=Rim(.64);
  menu.FontFamily=new FontFamily("Microsoft YaHei UI, Segoe UI, Yu Gothic UI");
  menu.FontSize=13;menu.Foreground=Brushes.White;menu.MinWidth=242;
  menu.MaxHeight=Math.Max(140,SystemParameters.WorkArea.Height-8);
  menu.HorizontalOffset=-10;menu.VerticalOffset=-6;
  menu.UseLayoutRounding=true;menu.SnapsToDevicePixels=true;
 }
 static MenuItem IslandCommand(ContextMenu menu,string glyph,string text,Action click,bool exit=false){
  var icon=Symbol(glyph,16);icon.Foreground=B(exit?"#FFAFBC":"#A0E8FF");
  var item=new MenuItem{Template=IslandSkin.Row,Header=text,Icon=icon,Cursor=Cursors.Hand,Padding=new Thickness(0)};
  if(exit){item.Foreground=B("#FFD1D8");item.Tag="exit";}
  item.Click+=(s,e)=>click();
  menu.Items.Add(item);return item;
 }
 static MenuItem[] islandChoices=new MenuItem[3];
 static void UpdateIslandSelection(){
  for(int i=0;i<3;i++)if(islandChoices[i]!=null)islandChoices[i].IsChecked=cfg.Mode==i;
 }
 static void FillIslandMenu(ContextMenu menu){
  menu.Items.Clear();StyleIslandMenu(menu);
  IslandCommand(menu,"\uE713",L("灵动岛设置"),()=>ShowSettings(1));
  IslandCommand(menu,"\uE80A",L("管理收纳卡片"),()=>ShowSettings(0));
  menu.Items.Add(new Separator{Template=IslandSkin.Line});
  string[] glyphs={"\uE8D6","\uE950","\uE917"};
  for(int i=0;i<3;i++){
   int n=i;islandChoices[n]=IslandCommand(menu,glyphs[n],modes[n],()=>Switch(n));
  }
  UpdateIslandSelection();
  menu.Items.Add(new Separator{Template=IslandSkin.Line});
  IslandCommand(menu,"\uE7F4",L("切换原桌面 / 美化"),ToggleDesktop);
  IslandCommand(menu,"\uE7E8",L("退出清暮桌面"),Exit,true);
 }
}
