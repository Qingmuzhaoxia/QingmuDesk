partial class Desk{
 const double ColStep=72,TransportStep=60;
 static double ButtonY{get{return 134+VerseOffset;}}
 static Canvas titleViewport;
 static TextBlock truncated,smallPlay,smallTimer,defaultNote;
 static Image appBadge;
 static FrameworkElement smallControls;
 static TranslateTransform crawl;
 static double overflowTitle;
 static bool crawling;
 static bool HasMusic(){return activePlayer!=""||!string.IsNullOrWhiteSpace(current)||playing;}
 static bool OverTransport(){
  return cfg.Mode==0&&smallControls!=null&&(smallControls.IsMouseOver||smallControls.IsMouseCaptureWithin);
 }
 static void ArmOpen(){
  if(!expanded&&!foldedByClick&&Mouse.LeftButton!=MouseButtonState.Pressed&&!pickerOpen&&drawer==0&&cfg.Hover&&capture==null&&!openDelay.IsEnabled&&!NoteInUse()&&!OverTransport()&&!islandMenu.IsOpen)openDelay.Start();
 }
 static void UpdateCrawl(){
  if(crawl==null)return;
  bool start=cfg.MusicScroll&&expanded&&phase>=.999&&cfg.Mode==0&&island.IsVisible&&overflowTitle>0;
  if(crawling==start)return;
  crawling=start;
  if(!start){crawl.BeginAnimation(TranslateTransform.XProperty,null);return;}
  double seconds=overflowTitle/36;
  var keys=new DoubleAnimationUsingKeyFrames{RepeatBehavior=RepeatBehavior.Forever,AutoReverse=true};
  keys.KeyFrames.Add(new LinearDoubleKeyFrame(0,TimeSpan.FromSeconds(.7)));
  keys.KeyFrames.Add(new LinearDoubleKeyFrame(-overflowTitle,TimeSpan.FromSeconds(.7+seconds)));
  keys.KeyFrames.Add(new LinearDoubleKeyFrame(-overflowTitle,TimeSpan.FromSeconds(1.35+seconds)));
  crawl.BeginAnimation(TranslateTransform.XProperty,keys);
 }
 static void ApplyTitleStyle(){
  track.TextTrimming=cfg.MusicScroll?TextTrimming.None:TextTrimming.CharacterEllipsis;
  track.MaxWidth=cfg.MusicScroll?double.PositiveInfinity:titleViewport.Width;
 }
 static void SetMusicTitle(string name){
  if(track.Text==name)return;
  crawl.BeginAnimation(TranslateTransform.XProperty,null);crawling=false;
  track.MaxWidth=double.PositiveInfinity;track.Text=name;track.Measure(new Size(double.PositiveInfinity,24));
  double width=Math.Ceiling(track.DesiredSize.Width)+1;
  overflowTitle=Math.Max(0,width-titleViewport.Width);
  ApplyTitleStyle();
  At(track,Math.Max(0,(titleViewport.Width-width)*.5),0);UpdateCrawl();
 }
 static FrameworkElement Transport(bool compact){
  int step=compact?28:(int)TransportStep;
  var grid=new UniformGrid{Rows=1,Columns=4};
  for(int i=-1;i<=1;i++){
   int n=i;
   var mark=Symbol(n==0?(playing?"\uE769":"\uE768"):n<0?"\uE892":"\uE893",compact?(n==0?15:13):(n==0?20:17));
   if(n==0){if(compact)smallPlay=mark;else play=mark;}
   var btn=Tap(mark,()=>MediaButton(n),n==0?L("播放或暂停"):n<0?L("上一首"):L("下一首"));
   btn.Width=compact?28:44;btn.Height=compact?32:36;btn.HorizontalAlignment=HorizontalAlignment.Center;
   btn.VerticalAlignment=VerticalAlignment.Center;grid.Children.Add(btn);
  }
  grid.Children.Add(Heart(compact));
  var row=Node(grid,step*4,compact?32:36);
  if(compact){row.MouseEnter+=(s,e)=>openDelay.Stop();row.MouseLeave+=(s,e)=>{if(UnderPointer(0))ArmOpen();};}
  return row;
 }
 // Canvas sizes the text box explicitly. Align the visible digits, not its font em square.
 static TextBlock MusicDigits(double points,double width){
  var block=Node(Digits("",points),width,20);
  TextOptions.SetTextFormattingMode(block,TextFormattingMode.Ideal);
  var sample=new FormattedText("00:00",CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
    new Typeface(block.FontFamily,block.FontStyle,block.FontWeight,block.FontStretch),points,block.Foreground,dpi);
  Rect ink=sample.BuildGeometry(new Point()).Bounds;
  if(!ink.IsEmpty)block.Padding=new Thickness(0,Math.Max(0,10-ink.Top-ink.Height*.5),0,0);
  return block;
 }
 static void CreateMusicFace(){
  pulse=Node(new WaveStrip(),72,24);primaryIcon=pulse;
  CreateArt();titleViewport=Node(new Canvas{ClipToBounds=true},238,24);
  track=T("",15,"#FFF7FAFF");track.FontWeight=FontWeights.SemiBold;track.Height=24;
  track.TextTrimming=TextTrimming.None;track.RenderTransform=crawl=new TranslateTransform();
  titleViewport.Children.Add(track);
  sub=Node(T("",12,"#DCE8EAEE"),238,20);
  truncated=Node(T("",12,"#FFF8FAFF"),112,20);truncated.FontWeight=FontWeights.SemiBold;
  smallTimer=MusicDigits(12,68);
  timeRead=MusicDigits(12,68);
  meter1=Meter(out fill1,214);
  controlRow=Transport(false);smallControls=Transport(true);PaintHearts();CreateVerses();
 }
 static void Badge(){
  var player=players.FirstOrDefault(p=>p.id==activePlayer);
  if(player==null||player.icon==null)player=known.FirstOrDefault(p=>p.id==activePlayer);
  ImageSource icon=player!=null?player.icon:null;
  ShowArt();
  if(appBadge.Source!=icon)appBadge.Source=icon;
  appBadge.Visibility=icon!=null?Visibility.Visible:Visibility.Hidden;
  defaultNote.Visibility=icon==null||drawer>0?Visibility.Visible:Visibility.Hidden;
 }
 // Measure visible content independently from the wider click targets.
 const double MusicGap=14,WaveHalf=25,ControlsHalf=48,Inset=14;
 const double WaveX=Inset+20+MusicGap+WaveHalf;
 const double ArtSpan=29,TitleX=WaveX+WaveHalf+MusicGap+ArtSpan;
 const double RowBase=TitleX+MusicGap+ControlsHalf*2+Inset;
 static double TextSpan(TextBlock block){
  var ft=new FormattedText(block.Text,CultureInfo.CurrentUICulture,FlowDirection.LeftToRight,
   new Typeface(block.FontFamily,block.FontStyle,block.FontWeight,block.FontStretch),block.FontSize,block.Foreground,dpi);
  return Math.Ceiling(ft.Width)+1;
 }
 static double timerSpan;
 static double MusicWidth(bool timed){
  if(!HasMusic())return 134;
  if(timed)timerSpan=TextSpan(smallTimer)+MusicGap;
  return Math.Min(timed?360:334,RowBase+TextSpan(truncated)+(timed?timerSpan:0)-(current.Length==0||!cfg.MusicArt?ArtSpan:0));
 }
 static void PlaceMusic(double f,double tail){
  bool rich=HasMusic();
  double d=inlinePicker?drawer:0;
  double width=Lerp(miniWidth,DrawerWidth(),d);
  // The drawer adds width without consuming the title or time budget.
  double right=Mid+width*.5,edge=right-miniWidth;
  double savedSpace=current.Length==0||!cfg.MusicArt?ArtSpan:0;
  double shift=Clamp((miniWidth-134)/(RowBase-savedSpace-134),0,1);
  double compact=rich?(1-Ease(f/.26))*Ease((shift-.55)/.35):0;
  double entry=Ease((f-.3)/.52);
  double mainX=Lerp(edge+84,edge+WaveX,shift);
  double cx=right-Inset-ControlsHalf;
  double timeSpace=timerSpan*playingPhase;
  double titleStart=edge+TitleX-savedSpace;
  truncated.Width=Math.Max(1,miniWidth-RowBase-timeSpace+savedSpace);
  truncated.TextAlignment=TextAlignment.Left;
  double textAlpha=compact;
  Place(truncated,titleStart+truncated.Width*.5,26,1,textAlpha);
  Place(smallControls,cx,26,1,compact);
  Place(smallTimer,cx-ControlsHalf-MusicGap-(timerSpan-MusicGap)*.5,26,1,textAlpha*Ease((playingPhase-.4)/.6));
  Place(primaryIcon,Lerp(mainX,Mid,f),Lerp(26,32,f),Lerp((70-20*shift)/69.7,1.13,f),1);
  bool withArt=current.Length!=0;
  double textCenter=Mid+(withArt?26:0);
  double wideX=Mid-124;
  Place(sleeve,Lerp(titleStart-ArtSpan+11,wideX,f),Lerp(26,75-5*playingPhase,f),.55+.45*f,withArt?Math.Max(cfg.MusicArt?compact:0,entry):0);
  sleeve.IsHitTestVisible=false;
  Place(titleViewport,textCenter,Lerp(44,63-5*playingPhase,f),.74+.26*f,entry);
  Place(sub,textCenter,Lerp(57,87-5*playingPhase,f),.74+.26*f,Ease((f-.41)/.51));
  Place(meter1,Mid-33,Lerp(26,104,f),.03+.97*f,tail*playingPhase);
  Place(timeRead,Mid+114,Lerp(26,104,f),1,tail*playingPhase);
  Place(controlRow,Mid+TransportStep*.5,Lerp(26,ButtonY,f),1,tail*(1-Ease(drawer/.35)));
  PositionPicker(f,tail);PositionVerses(f,tail);
  UpdateCrawl();
 }
}


