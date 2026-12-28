param([string]$BrandingDirectory = '')
$ErrorActionPreference = "Stop"
Set-Location -LiteralPath $PSScriptRoot
$fx = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$sdk=(Get-ChildItem 'C:\Program Files (x86)\Windows Kits\10\UnionMetadata\10.*\Windows.winmd' | Sort-Object FullName -Descending | Select-Object -First 1).FullName
$out = '.'
if(!(Test-Path $out)){New-Item -Type Directory $out | Out-Null}
$files='Core.cs','Grid.cs','Icons.cs','Frames.cs','Glass.cs','Input.cs','Arrange.cs','Selection.cs','DesktopMenu.cs','FluentMenu.cs','Pictures.cs','TrayFace.cs','Artwork.cs','InteractionTest.cs','Players.cs','Playback.cs','Transport.cs','TransportTest.cs','OutputMeter.cs','MusicFace.cs','Island.cs','Gpu.cs','Modules.cs','CardOrder.cs','Config.cs','Tide.cs','Language.cs','CloudTrack.cs','SeekBar.cs','Lyrics.cs','MusicKeys.cs','MusicTest.cs','IslandMenu.cs','Studio.cs','Startup.cs','Main.cs'|Where-Object {Test-Path $_}
Get-Content -Encoding utf8 $files | Set-Content -Encoding utf8 Full.cs
$tlb=(Get-ChildItem 'C:\Program Files (x86)\Microsoft SDKs\Windows\v10.0A\bin\NETFX * Tools\x64\TlbImp.exe' |Sort-Object FullName -Descending | Select-Object -First 1).FullName
if(!$tlb){throw 'Install .NET Framework SDK tools to build the media adapter.'}
& $tlb "$env:WINDIR\System32\UIAutomationCore.dll" /namespace:DeskAutomation /out:DeskAutomation.dll /silent
if($LASTEXITCODE){throw "Cannot load Windows automation type library"}
$resources = @()
if ($BrandingDirectory) {
    $icon = (Resolve-Path -LiteralPath "$BrandingDirectory\QingmuDesk.ico").Path
    $signature = (Resolve-Path -LiteralPath "$BrandingDirectory\Signature.txt").Path
    $resources = @("/win32icon:$icon", "/resource:$icon,QingmuDesk.ico", "/resource:$signature,Signature.txt")
}
& "$fx\csc.exe" /link:DeskAutomation.dll /nologo @resources /resource:Languages.txt,Languages.txt /target:winexe /win32manifest:app.manifest /platform:x64 /optimize /codepage:65001 "/out:$out\QingmuDesk.exe" /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xaml.dll /r:Microsoft.CSharp.dll /r:System.Xml.Linq.dll /nowarn:1701 "/r:$fx\WPF\WindowsBase.dll" "/r:$fx\WPF\PresentationCore.dll" "/r:$fx\WPF\PresentationFramework.dll" "/r:$fx\System.Runtime.WindowsRuntime.dll" "/r:$sdk" "/r:C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8\Facades\System.Runtime.dll" Full.cs
exit $LASTEXITCODE



