// Qingmu Desk © 2026 清暮工作室 / Qingmu Studio
// SPDX-License-Identifier: GPL-3.0-only
// See LICENSE for the source code and BRANDING.md for optional artwork.
using A11y=DeskAutomation;
using System.Xml.Linq;
using System.Windows.Shapes;
using Path=System.IO.Path;
using System.Net.NetworkInformation;
using System.Windows.Media.Effects;
using System.Globalization;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Linq;
using System.Threading;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms=System.Windows.Forms;
using MediaManager=Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
using MediaSession=Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Playback=Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus;
partial class Desk {
 static string Title{get{return L("清暮桌面");}}
 static readonly string Root=AppDomain.CurrentDomain.BaseDirectory;
 static readonly string DeskPath=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
 static readonly string Common=Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory);
 static bool test,done,expanded,playing,mediaBusy;
 static Window island;
 static TextBlock track,sub,play;

 static Forms.NotifyIcon tray;

 static MediaManager media;
 static MediaSession session;
 static string current="";
 static EventWaitHandle leave,wake;
 static Mutex mutex;

 static string Mode="pending";
 static class Native {
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]public static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string name);
  [DllImport("user32.dll")]public static extern bool IsWindowVisible(IntPtr w);
  [DllImport("user32.dll")]public static extern bool IsWindow(IntPtr w);
  [DllImport("user32.dll")]public static extern bool ShowWindowAsync(IntPtr w,int cmd);
  [DllImport("user32.dll")]public static extern bool SetWindowPos(IntPtr w,IntPtr after,int x,int y,int width,int height,int flags);
  [DllImport("user32.dll")]public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")]public static extern bool GetWindowRect(IntPtr w,out Box r);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]public static extern int GetClassName(IntPtr w,StringBuilder b,int max);
  [DllImport("user32.dll")]public static extern bool DestroyIcon(IntPtr h);
  [StructLayout(LayoutKind.Sequential)]public struct Box{public int left,top,right,bottom;}
  [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] public struct Info{ public IntPtr icon;public int index; public uint attr;[MarshalAs(UnmanagedType.ByValTStr, SizeConst=260)]public string name;[MarshalAs(UnmanagedType.ByValTStr, SizeConst=80)]public string type;}
  [DllImport("shell32.dll",CharSet=CharSet.Unicode)]public static extern IntPtr SHGetFileInfo(string p,uint attr,ref Info info,uint size,uint flags);
 }
 static string Class(IntPtr w){var b=new StringBuilder(100);Native.GetClassName(w,b,100);return b.ToString();}
 static IntPtr IconList(){
  foreach(var c in new[]{"Progman","WorkerW"}){
   IntPtr w=IntPtr.Zero;
   while((w=Native.FindWindowEx(IntPtr.Zero,w,c,null))!=IntPtr.Zero){
    IntPtr v=Native.FindWindowEx(w,IntPtr.Zero,"SHELLDLL_DefView",null);
    if(v==IntPtr.Zero)continue;
    IntPtr l=Native.FindWindowEx(v,IntPtr.Zero,"SysListView32",null);if(l!=IntPtr.Zero)return l;
   }
  }return IntPtr.Zero;
 }
 static void Log(string s){try{File.WriteAllText(Path.Combine(Root,test?"check.txt":"status.txt"),DateTime.Now.ToString("s")+" "+s,Encoding.UTF8);}catch{}}
 static Brush B(string c){return new SolidColorBrush((Color)ColorConverter.ConvertFromString(c));}
 static TextBlock T(string s,double size,string color="#FFFFFFFF"){
  return new TextBlock{Text=s,FontSize=size,Foreground=B(color),VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis,TextAlignment=TextAlignment.Center};
 }
 static Border Tap(UIElement child,Action action,string tip){
  var b=new Border{Background=Brushes.Transparent,CornerRadius=new CornerRadius(9),Child=child,Cursor=Cursors.Hand,ToolTip=tip};
  b.MouseEnter+=(s,e)=>b.Background=B("#27FFFFFF");b.MouseLeave+=(s,e)=>b.Background=Brushes.Transparent;
  b.MouseLeftButtonDown+=(s,e)=>{e.Handled=true;b.CaptureMouse();};b.MouseLeftButtonUp+=(s,e)=>{if(!b.IsMouseCaptured)return;b.ReleaseMouseCapture();e.Handled=true;if(b.IsMouseOver)action();};return b;
 }
 static TextBlock Symbol(string s,double size){var v=T(s,size);v.FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");return v;}
 static Border Glyph(string s,Action a,string tip,int width=32){var b=Tap(Symbol(s,15),a,tip);b.Width=width;b.Height=30;return b;}
 static double zoom=1;
 static Window WindowFor(string label,double width,double height){
  var w=new Window{Title=label,WindowStyle=WindowStyle.None,AllowsTransparency=true,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,ShowActivated=false,Background=Brushes.Transparent,Width=width*zoom,Height=height*zoom,FontFamily=new FontFamily("Segoe UI, Microsoft YaHei UI"),UseLayoutRounding=true,SnapsToDevicePixels=true};
  TextOptions.SetTextFormattingMode(w,TextFormattingMode.Display);
  RenderOptions.SetBitmapScalingMode(w,BitmapScalingMode.HighQuality);
  w.Closing+=(s,e)=>{if(!done&&!test){e.Cancel=true;ShowSettings(0);}};
  return w;
 }
 static double baseSeconds,until,anchorTime,playRate=1;
 static bool timelineValid;
 static string artist="";
 static string MediaClock(double seconds){
  var t=TimeSpan.FromSeconds(Clamp(seconds,0,359999));
  return t.TotalHours>=1?((int)t.TotalHours)+":"+t.ToString(@"mm\:ss"):((int)t.TotalMinutes)+":"+t.ToString("ss");
 }
 static double MediaSeconds(){
  double seconds=baseSeconds+(playing?Math.Max(0,runtime.Elapsed.TotalSeconds-anchorTime)*playRate:0);
  return until>0?Math.Min(until,seconds):seconds;
 }
 [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr window,int attr,ref int value,int size);
 [DllImport("user32.dll")]static extern bool GetClientRect(IntPtr window,out Native.Box bounds);
 static bool peekProtected;static int peekResult;
 static void ProtectIsland(){
  var w=new WindowInteropHelper(island).Handle;int yes=1;
  if(w==IntPtr.Zero)return;
  // Only the island opts out of taskbar live preview. System settings stay unchanged.
  DwmSetWindowAttribute(w,11,ref yes,4);
  peekResult=DwmSetWindowAttribute(w,12,ref yes,4);peekProtected=peekResult==0;
 }
 static IntPtr fullCandidate;
 static double fullSince;
 static bool CoversScreen(Native.Box b,System.Drawing.Rectangle bounds){
  return b.left<=bounds.Left&&b.top<=bounds.Top&&b.right>=bounds.Right&&b.bottom>=bounds.Bottom;
 }
 static bool PreviewWindow(string c){
  return c=="Progman"||c=="WorkerW"||c=="Shell_TrayWnd"||c=="Shell_SecondaryTrayWnd"||c=="TaskListThumbnailWnd"||
    c=="XamlExplorerHostIslandWindow"||
    c=="MultitaskingViewFrame"||c=="tooltips_class32"||c=="#32768"||c=="Shell_TrayWndPreview";
 }
 static bool VerifiedFullscreen(){
  var w=Native.GetForegroundWindow();var c=Class(w);
  if(w==IntPtr.Zero||PreviewWindow(c)||!Native.IsWindowVisible(w)||IsIconic(w)||Cloaked(w)){
   fullCandidate=IntPtr.Zero;return false;
  }
  int pid;GetWindowThreadProcessId(w,out pid);
  if(opened.Any(r=>r.ids.Contains(pid))){fullCandidate=IntPtr.Zero;return false;}
  Native.Box b;var p=new Pt();
  if(!GetClientRect(w,out b)||!ClientToScreen(w,ref p)){fullCandidate=IntPtr.Zero;return false;}
  b.left+=p.X;b.right+=p.X;b.top+=p.Y;b.bottom+=p.Y;
  if(!CoversScreen(b,Forms.Screen.PrimaryScreen.Bounds)){fullCandidate=IntPtr.Zero;return false;}
  if(fullCandidate!=w){fullCandidate=w;fullSince=runtime.Elapsed.TotalSeconds;return false;}
  return runtime.Elapsed.TotalSeconds-fullSince>=.32;
 }
 static void Paint(Window win,string name){
  win.UpdateLayout();var p=new RenderTargetBitmap((int)Math.Ceiling(win.Width*1.5),(int)Math.Ceiling(win.Height*1.5),144,144,PixelFormats.Pbgra32);p.Render(win);
  var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(p));using(var f=File.Create(Path.Combine(Root,name+".png")))enc.Save(f);
 }
 
}



