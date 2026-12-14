using System;using System.Drawing;using System.IO;using System.Collections.Generic;using System.Windows.Forms;
#if NET8_0_OR_GREATER
using Microsoft.Web.WebView2.WinForms;using Microsoft.Web.WebView2.Core;
#endif
namespace Musikbox {
 public static class YouTubePicker {
  static readonly Dictionary<Form,Form> windows=new Dictionary<Form,Form>();static readonly Dictionary<Form,Action<string>> selections=new Dictionary<Form,Action<string>>();
  public static bool IsVideoAddress(string value){Uri url;return Uri.TryCreate(value,UriKind.Absolute,out url)&&url.Scheme=="https"&&(url.Host=="youtu.be"||(url.Host=="youtube.com"||url.Host.EndsWith(".youtube.com",StringComparison.OrdinalIgnoreCase))&&(url.AbsolutePath=="/watch"||url.AbsolutePath.StartsWith("/shorts/")));}
  public static void Open(Form owner,Action<string> selected){selections[owner]=selected;Form old;if(windows.TryGetValue(owner,out old)&&!old.IsDisposed){old.Show();old.Activate();return;}var window=CreateWindow(owner,url=>{Action<string> callback;if(selections.TryGetValue(owner,out callback))callback(url);});windows[owner]=window;window.FormClosed+=(s,e)=>{windows.Remove(owner);selections.Remove(owner);};window.Show(owner);}
  public static Form CreateWindow(Form owner,Action<string> selected,bool navigate=true){
#if NET8_0_OR_GREATER
   var window=new ModernForm{Text="YouTube – Video auswählen",BackColor=ModernTheme.Background,ForeColor=ModernTheme.Ink,Size=new Size(1100,780),MinimumSize=new Size(780,480),StartPosition=FormStartPosition.CenterParent};var browser=new WebView2{Dock=DockStyle.Fill,DefaultBackgroundColor=ModernTheme.Background,Tag="StudioExact"};var bar=new StudioToolRow(window,true){Dock=DockStyle.Top,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Padding=new Padding(8),BackColor=ModernTheme.Background,Tag="StudioExact"};var address=new StudioTextBox{Width=480,ReadOnly=true,AccessibleName="YouTube-Videoadresse"};var status=new StudioLabel{Dock=DockStyle.Bottom,Height=28,BackColor=ModernTheme.Background,ForeColor=ModernTheme.Muted,Text="Video auswählen und Videolink übernehmen",Tag="StudioExact"};var take=MainView.StudioButton("Videolink übernehmen",()=>{if(!IsVideoAddress(address.Text))return;selected(address.Text);status.Text="Videolink übernommen – Import im Hauptfenster starten";owner.Activate();},true);take.Enabled=false;address.TextChanged+=(s,e)=>take.Enabled=IsVideoAddress(address.Text);bar.Controls.Add(MainView.StudioButton("Zurück",()=>{if(browser.CanGoBack)browser.GoBack();}));bar.Controls.Add(new StudioToolTextField(address));bar.Controls.Add(take);window.Controls.Add(browser);window.Controls.Add(status);window.Controls.Add(bar);browser.SourceChanged+=(s,e)=>address.Text=browser.Source==null?"":browser.Source.AbsoluteUri;
   if(navigate)window.Shown+=async(s,e)=>{try{var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(PortablePaths.Data,"YouTube-Browser"));if(window.IsDisposed)return;await browser.EnsureCoreWebView2Async(env);if(window.IsDisposed)return;browser.CoreWebView2.Profile.PreferredColorScheme=CoreWebView2PreferredColorScheme.Dark;await browser.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync("(()=>{const apply=()=>{if(!document.documentElement)return;document.documentElement.style.colorScheme='dark';if(location.hostname==='youtube.com'||location.hostname.endsWith('.youtube.com'))document.documentElement.setAttribute('dark','');};apply();document.addEventListener('DOMContentLoaded',apply,{once:true});})();");if(window.IsDisposed)return;browser.CoreWebView2.NewWindowRequested+=(a,b)=>{b.Handled=true;browser.CoreWebView2.Navigate(b.Uri);};browser.Source=new Uri("https://www.youtube.com/");}catch(Exception ex){if(!window.IsDisposed)AppMessage.Show(window,"YouTube konnte nicht geöffnet werden. Microsoft Edge WebView2 Runtime muss installiert sein.\r\n"+ex.Message);}};
   ModernTheme.Apply(window);return window;
#else
   return new ModernForm{Text="YouTube ist in der Windows-Version verfügbar."};
#endif
  }
 }
}
