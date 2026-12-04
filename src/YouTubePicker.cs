using System;using System.Drawing;using System.IO;using System.Windows.Forms;
#if NET8_0_OR_GREATER
using Microsoft.Web.WebView2.WinForms;using Microsoft.Web.WebView2.Core;
#endif
namespace Musikbox {
 public static class YouTubePicker {
  public static bool IsVideoAddress(string value){Uri url;return Uri.TryCreate(value,UriKind.Absolute,out url)&&url.Scheme=="https"&&(url.Host=="youtu.be"||(url.Host=="youtube.com"||url.Host.EndsWith(".youtube.com",StringComparison.OrdinalIgnoreCase))&&(url.AbsolutePath=="/watch"||url.AbsolutePath.StartsWith("/shorts/")));}
  public static void Open(Form owner,Action<string> selected){
#if NET8_0_OR_GREATER
   var window=new Form{Text="YouTube – Video auswählen",BackColor=ModernTheme.Background,ForeColor=ModernTheme.Ink,Size=new Size(1100,780),StartPosition=FormStartPosition.CenterParent};var browser=new WebView2{Dock=DockStyle.Fill,DefaultBackgroundColor=ModernTheme.Background};var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=48,BackColor=ModernTheme.Background};var address=new StudioTextBox{Width=620,ReadOnly=true};var take=MainView.StudioButton("Videolink übernehmen",()=>{if(!IsVideoAddress(address.Text))return;selected(address.Text);window.Close();},true);take.Enabled=false;bar.Controls.Add(MainView.StudioButton("Zurück",()=>{if(browser.CanGoBack)browser.GoBack();}));bar.Controls.Add(address);bar.Controls.Add(take);window.Controls.Add(browser);window.Controls.Add(bar);browser.SourceChanged+=(s,e)=>{address.Text=browser.Source==null?"":browser.Source.AbsoluteUri;take.Enabled=IsVideoAddress(address.Text);};window.Shown+=async(s,e)=>{try{var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(PortablePaths.Data,"YouTube-Browser"));if(window.IsDisposed)return;await browser.EnsureCoreWebView2Async(env);if(window.IsDisposed)return;browser.CoreWebView2.NewWindowRequested+=(a,b)=>{b.Handled=true;browser.CoreWebView2.Navigate(b.Uri);};browser.Source=new Uri("https://www.youtube.com/");}catch(Exception ex){if(!window.IsDisposed)AppMessage.Show(window,"YouTube konnte nicht geöffnet werden. Microsoft Edge WebView2 Runtime muss installiert sein.\r\n"+ex.Message);}};using(window)window.ShowDialog(owner);
#else
   AppMessage.Show(owner,"YouTube ist in der Windows-Version verfügbar.");
#endif
  }
 }
}
