partial class Desk {
 static Border heartLarge,heartSmall,heartSettings;
 static Border Heart(bool compact,bool inSettings=false){
  var button=Tap(Symbol("\uEB51",compact?14:18),FavoriteClick,"");
  button.Width=compact?28:44;button.Height=compact?32:36;
  button.HorizontalAlignment=HorizontalAlignment.Center;button.VerticalAlignment=VerticalAlignment.Center;
  if(inSettings)heartSettings=button;else if(compact)heartSmall=button;else heartLarge=button;
  return button;
 }
 static void PaintHearts(){
  if(cfg.Mode!=0||heartLarge==null||heartSmall==null)return;
  bool? state=favoriteKey==PlaybackKey?favorite:null;
  string hint=favoriteBusy?L("正在确认收藏状态"):!state.HasValue?L("暂时无法确认收藏状态，请打开播放器主窗口。"):
    state.Value?L("已收藏，点击取消收藏"):L("收藏到我喜欢的音乐");
  if(state.HasValue&&!favoriteAvailable)hint=(state.Value?L("已收藏"):L("未收藏"))+" · "+L("请打开播放器主窗口");
  foreach(var b in new[]{heartLarge,heartSmall,heartSettings}){
   if(b==null)continue;
   if(b==heartSettings)b.Visibility=cfg.Island&&activePlayer=="cloudmusic"&&current!=""?Visibility.Visible:Visibility.Collapsed;
   var icon=(TextBlock)b.Child;
   icon.Text=state==true?"\uEB52":"\uEB51";
   icon.Foreground=state==true?B("#FF889F"):state==false?Brushes.White:B("#99AEC1D5");
   b.ToolTip=b==heartSettings?current+" · "+hint:hint;b.Cursor=favoriteAvailable&&!favoriteBusy?Cursors.Hand:Cursors.Arrow;
   System.Windows.Automation.AutomationProperties.SetName(b,hint);
   if(favoriteBusy)b.Opacity=.52;else b.Opacity=1;
  }
 }
 static bool SpaceTarget(object origin){
  if(!cfg.SpaceMusic||done||capture!=null||DesktopMenu.showing||transportBusy||favoriteBusy||
     pickerOpen||islandMenu==null||islandMenu.IsOpen||PickerMenuOpen()||trayPanel!=null||opening!=null)return false;
  if(origin==board)return active&&selection.Count==0;
  return origin!=null&&(origin==island||origin==manager);
 }
 static bool spacePending;
 static async void PlayFromSpace(){
  if(spacePending)return;
  spacePending=true;
  try{
   if(cfg.Mode==0&&cfg.Island&&activePlayer!=""&&(session!=null||fallback!=null)){MediaButton(0);return;}
   if(media==null)media=await MediaManager.RequestAsync();
   var selectedSession=media.GetCurrentSession();
   if(selectedSession!=null&&known.Any(p=>p.Matches(selectedSession.SourceAppUserModelId))){
    if(!done)await SendSession(selectedSession,0);
   }else if(selectedSession==null){
    var list=await System.Threading.Tasks.Task.Run(()=>FindRunning());
    var player=list.FirstOrDefault(p=>p.audible)??(list.Count==1?list[0]:null);
    if(!done&&player!=null)await DispatchTransport(0,player.app.id,null,player);
   }
  }catch{}finally{spacePending=false;}
 }
 // Only receive unhandled, unmodified input routed to our own empty surface.
 // No system-wide keyboard hook or hotkey reservation.
 static void MusicKeyDown(object sender,KeyEventArgs e){
  if(e.Handled||e.Key!=System.Windows.Input.Key.Space||Keyboard.Modifiers!=ModifierKeys.None||
    e.OriginalSource!=Keyboard.FocusedElement||!SpaceTarget(e.OriginalSource))return;
  e.Handled=true;if(!e.IsRepeat)PlayFromSpace();
 }
}
