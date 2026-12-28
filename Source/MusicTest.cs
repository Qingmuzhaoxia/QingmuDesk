partial class Desk {
 static void CheckDigits(TextBlock sample){
  var probe=Digits("3:17",sample.FontSize);
  probe.Padding=sample.Padding;probe.Height=20;probe.Width=68;
  TextOptions.SetTextFormattingMode(probe,TextFormattingMode.Ideal);
  probe.Measure(new Size(68,20));probe.Arrange(new Rect(0,0,68,20));probe.UpdateLayout();
  var render=new RenderTargetBitmap(136,40,192,192,PixelFormats.Pbgra32);render.Render(probe);
  var pixels=new byte[136*40*4];render.CopyPixels(pixels,136*4,0);
  int top=40,bottom=-1;
  for(int y=0;y<40;y++)for(int x=0;x<136;x++)if(pixels[4*(y*136+x)+3]>95){top=Math.Min(top,y);bottom=Math.Max(bottom,y);}
  Assert(bottom>top&&Math.Abs(top+bottom-39)<=3,"vertical ink centering "+top+".."+bottom);
 }
 static void CheckMusicFeatures(){
  CheckDigits(smallTimer);CheckDigits(timeRead);
  foreach(int width in new[]{1280,2560}){
   int[] pix=new int[width*56];double scale=width==1280?1:1.5;
   Assert(double.IsNaN(SeekBar.Locate(pix,width,56,scale)),"no false progress on empty surface");
   foreach(int endpoint in new[]{width/5,width/2,(int)Math.Round(width*245.0/255.0)}){
    for(int y=25;y<=28;y++)for(int x=0;x<width;x++)pix[y*width+x]=x>=endpoint?0x162138:0x172342+(int)(x*115.0/endpoint);
    Assert(Math.Abs(SeekBar.Locate(pix,width,56,scale)-endpoint/(double)width)<.002,"gradient position");
    for(int y=25;y<=28;y++)for(int x=0;x<width;x++)pix[y*width+x]=x>=endpoint?0xEEEEEE:0xFA4456;
    Assert(Math.Abs(SeekBar.Locate(pix,width,56,scale)-endpoint/(double)width)<.002,"light position");
    for(int y=20;y<=32;y++)for(int x=endpoint-8;x<=endpoint+8;x++)pix[y*width+x]=0xFFFFFF;
    Assert(Math.Abs(SeekBar.Locate(pix,width,56,scale)-endpoint/(double)width)<.002,"thumb position");
    Array.Clear(pix,0,pix.Length);
   }
  }
  var testLyrics="[offset:+100]\r\n[00:00.10]清暮桌面\r\n[00:03.100][00:11.100]这是当前行的同步显示测试\n[00:07.10]下一行预览\n[00:15.1]";
  var lines=ParseLyrics(testLyrics);
  Assert(lines.Length==5&&LocateVerse(lines,3.5)==1&&LocateVerse(lines,7)==2&&LocateVerse(lines,1)==0&&LocateVerse(lines,13)==3,"timestamp and rewind");
  Assert(ParseLyrics("untimed")==null&&ParseLyrics("[ar:demo]\n[00:03]")==null,"ignore invalid lyrics");
  var candidates=JsonReader().Deserialize<LibraryText[]>(@"[{""trackName"":""Test"",""artistName"":""A"",""duration"":15,""syncedLyrics"":""[00:01]test""}]");
  Assert(MatchLyrics(candidates,"Test","A",15)!=null&&MatchLyrics(candidates,"Test","B",15)==null&&MatchLyrics(candidates,"Test","A",55)==null,"match title artist duration");
  current="清暮桌面";artist="清暮工作室";activePlayer="cloudmusic";playing=false;
  SetClock(true,4.8,15,1,null);
  lyrics=lines;lyricKey=PlaybackKey;cfg.Lyrics=cfg.LyricRow=true;
  SetFavorite(new MusicData{liked=true,connected=true});
  RefreshIsland();PositionIsland();island.UpdateLayout();
  Assert(CompactHeight==63&&glass.outline.Rect.Height==63&&compactVerse.Text==lines[1].text,"second row");
  Assert(Math.Abs(compactVerse.Progress-.45)<.02&&Math.Abs(currentVerse.Progress-.45)<.02,"sweep");
  Paint(island,"lyrics-mini");Expand(true);island.UpdateLayout();Paint(island,"lyrics-wide");
  Assert(priorVerse.Text==lines[0].text&&afterVerse.Text==lines[2].text&&glass.outline.Rect.Height==278,"previous and next");
  Assert(heartLarge.ToolTip.ToString()==L("已收藏，点击取消收藏"),"favorite true");
  ArrangeVerseRows(0);double y0=Centre(currentVerse).Y;
  ArrangeVerseRows(.5);double y1=Centre(currentVerse).Y;
  Assert(Math.Abs(y0-163)<.1&&Math.Abs(y1-152)<.1&&Centre(priorVerse).Y<y1&&currentVerse.Opacity>.7,"continuous upward scroll");
  ArrangeVerseRows(1);Assert(Centre(currentVerse).Y==141&&leavingVerse.Opacity==0,"scroll finish");
  cfg.Smooth=true;
  UpdateVerse(6.99);UpdateVerse(7.01);
  Assert(rolling&&priorVerse.Text==lines[1].text&&currentVerse.Text==lines[2].text&&leavingVerse.Text==lines[0].text,"hand-off with no blank frame");
  UpdateVerse(6.94);Assert(lineIndex==2&&rolling,"ignore sample jitter");
  verseStart-=verseDuration*.5;UpdateVerse(7.19);Paint(island,"lyrics-roll");
  verseFold=0;ArrangeVerseRows(.5);
  Assert(compactVerse.Opacity>.7&&leavingCompact.Opacity>.7&&Centre(compactVerse).Y-Centre(leavingCompact).Y>=17,"compact crossfade");
  verseFold=1;verseStart-=1;
  UpdateVerse(8);Assert(currentVerse.Text==lines[2].text&&!rolling&&priorVerse.Progress>.99,"stable long-line viewport");
  UpdateVerse(2);Assert(currentVerse.Text==lines[0].text&&!rolling,"back");
  cfg.Smooth=false;UpdateVerse(3.01);Assert(!rolling&&lineIndex==1,"reduced motion");cfg.Smooth=true;
  cfg.LyricRow=false;Expand(false);PositionIsland();Paint(island,"lyrics-off");
  Assert(glass.outline.Rect.Height==40&&compactVerse.Opacity==0&&Decode(Encode()).LyricRow==false,"single line option");
  Expand(true);Assert(currentVerse.Opacity==1,"expanded independent");Expand(false);
  SetFavorite(null);Assert(!favorite.HasValue&&!favoriteAvailable,"unknown favorite");
  SetFavorite(new MusicData{liked=false,connected=true});
  Assert(heartSmall.ToolTip.ToString()==L("收藏到我喜欢的音乐"),"favorite false");
  Assert(IsHeart("like_number 100w+")&&!IsHeart("heartbeat")&&!IsHeart("collect")&&ReadHeartName("likenumber_red 123")==true&&ReadHeartName("like_number 100w+")==false,"only heart button");
  cfg.LyricRow=true;current="Example";Assert(!HasLyrics,"track guard");
  ClearMusicTest();
  ShowSettings(1);Paint(manager,"lyrics-options");
  Assert(!SpaceTarget(new TextBox())&&!SpaceTarget(new Slider())&&!SpaceTarget(heartLarge)&&!SpaceTarget(new ComboBox()),"preserve entry and controls");
  Assert(SpaceTarget(board),"desktop allowed");
  cfg.SpaceMusic=false;Assert(!SpaceTarget(board),"shortcut off");cfg.SpaceMusic=true;
  Assert(LyricTitle("Sample (feat. Guest)")=="Sample"&&LyricTitle("Sample (Live)")=="Sample (Live)","credit and version");
  var meta=CloudTrack.Read("Sample","Artist",Path.Combine(Root,"sample-library.db"));
  Assert(meta!=null&&meta.liked==true&&meta.duration==60,"local favorite read");
  playing=true;current="Sample";artist="Artist";activePlayer="cloudmusic";
  meta.started=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()-15000;
  SetClock(false,0,0,1,meta);Assert(Math.Abs(MediaSeconds()-15)<.5&&clockKind=="history","library fallback");
  playing=false;SetClock(false,0,0,1,meta);double frozen=MediaSeconds();
  Thread.Sleep(90);SetClock(false,0,0,1,meta);Assert(Math.Abs(frozen-MediaSeconds())<.005,"pause preserves position");
  SetClock(true,35,60,1,null);Assert(MediaSeconds()==35&&clockKind=="smtc","seek overrides estimate");
  var info=new MusicData{cloud=meta};
  info.SetFraction(245.0/255);ApplyMusicTime(false,197,255,1,info);
  Assert(MediaClock(MediaSeconds())=="4:05"&&clockKind=="bar","real position overrides history");
  info.SetFraction(22.0/255);ApplyMusicTime(false,197,255,1,info);
  Assert(MediaClock(MediaSeconds())=="0:22","backwards seek");
  ApplyMusicTime(true,104,255,1,info);
  Assert(MediaClock(MediaSeconds())=="1:44"&&clockKind=="smtc","system position takes precedence");
  Log("PASS centered timer, playhead priority and rewind, local library read-only favorite state, playback fallback, pause, seek, no input interception, track match, 3 lines, sweep, continuous roll, jitter, fade, compact on/off, heart");
 }
 static void ClearMusicTest(){CancelLyrics();current=artist=activePlayer="";playing=timelineValid=false;RefreshIsland();}
}
