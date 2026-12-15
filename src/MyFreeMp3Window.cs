using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Core;

namespace Musikbox {
 public sealed class MyFreeMp3Window:ModernForm {
  readonly WebView2 web=new WebView2{Dock=DockStyle.Fill,Tag="StudioExact",DefaultBackgroundColor=ModernTheme.Background};
  readonly StudioTextBox term=new StudioTextBox{Width=320,PlaceholderText="Interpret und Titel",AccessibleName="Musiksuche"};
  readonly StudioTextBox folder=new StudioTextBox{Width=395,ReadOnly=true,AccessibleName="Speicherort"};
  readonly Label status=new Label{Dock=DockStyle.Bottom,Height=46,Padding=new Padding(8,3,8,2),AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,Text="MyFreeMP3 wird geöffnet …"};
  readonly string start;
  readonly Wish wish;
  CoreWebView2DownloadOperation transfer;
  string pending;
  bool processing;
  public string SavedPath {get;private set;}
  public string Destination=>folder.Text;
  public MyFreeMp3Window(string destination,string address,Wish selected=null){
   Text="MyFreeMP3 · Suche und MP3-Import";Size=new Size(1190,810);MinimumSize=new Size(850,560);StartPosition=FormStartPosition.CenterParent;
   start=Mp3Source.Allowed(address)?address:Mp3Source.Home;
   wish=selected;folder.Text=destination??"";
   if(wish!=null)term.Text=wish.artist+" "+wish.title;
   var bar=new StudioToolRow(this,true){Dock=DockStyle.Top,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=true,Padding=new Padding(10,8,10,3)};
   void Add(string name,Action action,bool primary=false)=>bar.Controls.Add(MainView.StudioButton(name,action,primary));
   Add("Zurück",()=>{if(web.CoreWebView2!=null&&web.CanGoBack)web.GoBack();});
   Add("Startseite",()=>web.CoreWebView2?.Navigate(Mp3Source.Home));
   bar.Controls.Add(new StudioToolTextField(term));
   Add("Suchen",async()=>await Search(),true);
   term.KeyDown+=async(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;await Search();}};
   Add("In Edge öffnen",()=>{
    string url=web.Source?.AbsoluteUri;
    try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("msedge.exe",Mp3Source.Allowed(url)?url:start){UseShellExecute=true});}
    catch(Exception ex){status.Text=ex.Message;}
   });
   bar.Controls.Add(new Label{Text="Suche öffentlich sichtbar",ForeColor=ModernTheme.Muted,AutoSize=true});
   bar.SetFlowBreak(bar.Controls[bar.Controls.Count-1],true);
   bar.Controls.Add(new StudioToolTextField(folder));
   Add("Speicherort wählen",ChooseFolder);
   Add("Lokale MP3 übernehmen",PickFile);
   Add("Abbrechen",()=>{if(transfer!=null)transfer.Cancel();else if(!processing)Close();});
   Controls.Add(web);Controls.Add(status);Controls.Add(bar);
   Shown+=async(s,e)=>await Init();
   FormClosing+=(s,e)=>{if(processing){e.Cancel=true;return;}if(transfer!=null){e.Cancel=true;transfer.Cancel();}};
   FormClosed+=(s,e)=>Clean();
  }
  void ChooseFolder(){
   using(var picker=new AppFolderDialog{SelectedPath=folder.Text})if(picker.ShowDialog(this)==DialogResult.OK)folder.Text=picker.SelectedPath;
  }
  async Task Init(){
   try{
    var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(PortablePaths.Data,"MyFreeMP3-Browser"));
    if(IsDisposed)return;
    await web.EnsureCoreWebView2Async(env);
    if(IsDisposed)return;
    var core=web.CoreWebView2;
    core.Settings.AreHostObjectsAllowed=false;core.Settings.IsWebMessageEnabled=false;
    core.Settings.AreDefaultContextMenusEnabled=false;
    core.PermissionRequested+=(s,e)=>e.State=CoreWebView2PermissionState.Deny;
    core.NavigationStarting+=(s,e)=>{if(!Mp3Source.Allowed(e.Uri)){e.Cancel=true;status.Text="Externe Weiterleitung blockiert. Die Suche auf MyFreeMP3 bleibt verfügbar.";}};
    core.NewWindowRequested+=(s,e)=>{
     e.Handled=true;
     string address=e.Uri;
     if(Mp3Source.Allowed(address))BeginInvoke((Action)(()=>{if(!IsDisposed)core.Navigate(address);}));
     else status.Text="Fremdes Fenster blockiert. Die Suche bleibt geöffnet.";
    };
    core.NavigationCompleted+=async(s,e)=>{
     if(IsDisposed||transfer!=null)return;
     if(!e.IsSuccess && e.WebErrorStatus==CoreWebView2WebErrorStatus.OperationCanceled)return;
     status.Text=!e.IsSuccess||e.HttpStatusCode>=400
      ?"Seite nicht erreichbar ("+e.HttpStatusCode+"). Alternativ in Edge öffnen und „Lokale MP3 übernehmen“ verwenden."
      :"Nur öffentliche Suchbegriffe verwenden. Wähle einen Titel mit Download-Erlaubnis und klicke auf „Download MP3“.";
     if(e.IsSuccess&&term.Text.Trim().Length>0&&queued!=null&&new Uri(core.Source).AbsolutePath=="/")await Search();
    };
    core.DownloadStarting+=Download;
    core.Navigate(start);
   }catch(Exception ex){if(!IsDisposed)status.Text="Browser nicht verfügbar. Lokale MP3-Übernahme bleibt möglich. "+ex.Message;}
  }
  string queued;
  async Task Search(){
   string query=term.Text.Trim();
   if(query.Length==0){term.Focus();return;}
   if(web.CoreWebView2==null||!Mp3Source.Allowed(web.Source?.AbsoluteUri)){status.Text="Bitte die Startseite öffnen.";return;}
   if(web.Source.AbsolutePath.StartsWith("/download/")){
    queued=query;web.CoreWebView2.Navigate(Mp3Source.Home);return;
   }
   queued=null;
   try{
    var result=await web.ExecuteScriptAsync(@"(()=>{
     const input=Array.from(document.querySelectorAll('input[type=search],input[name=q],input[name=query],input[placeholder],input[type=text],input:not([type])')).find(n=>n.getBoundingClientRect().width>0 && ['text','search'].includes(n.type));
     if(!input)return false;
     input.focus();Object.getOwnPropertyDescriptor(HTMLInputElement.prototype,'value').set.call(input,"+JsonSerializer.Serialize(query)+@");
     input.dispatchEvent(new Event('input',{bubbles:true}));input.dispatchEvent(new Event('change',{bubbles:true}));
     const search=Array.from(document.querySelectorAll('button,input[type=submit]')).find(el=>/^(search|suchen)$/i.test((el.innerText||el.value||'').trim())&&el.getBoundingClientRect().width>0);
     if(search){search.click();return true;}
     if(input.form){input.form.requestSubmit();return true;}
     const btn=input.parentElement.querySelector('button[type=submit],button[aria-label*=Search i],button.search');
     if(btn){btn.click();return true;}
     input.dispatchEvent(new KeyboardEvent('keydown',{key:'Enter',code:'Enter',keyCode:13,bubbles:true}));return false;
    })()");
    if(!IsDisposed)status.Text=result=="true"?"Suchanfrage übergeben. Wähle den passenden Titel.":"Falls nötig die Suche direkt auf der Seite bestätigen.";
   }catch(Exception ex){if(!IsDisposed)status.Text=ex.Message;}
  }
  async Task<SourceTags> ReadPage(){
   if(web.CoreWebView2==null||!Mp3Source.Allowed(web.Source?.AbsoluteUri)||!web.Source.AbsolutePath.StartsWith("/download/"))return new SourceTags();
   try{
    string json=await web.ExecuteScriptAsync(@"(()=>{
     const lines=document.body.innerText.split(/\n+/).map(x=>x.trim()).filter(Boolean);
     function get(k){const i=lines.findIndex(l=>l.toUpperCase()===k);if(i>=0)return lines[i+1]||'';
      const row=lines.find(l=>l.toUpperCase().startsWith(k+' ')||l.toUpperCase().startsWith(k+'\t')||l.toUpperCase().startsWith(k+':'));
      return row?row.slice(k.length).replace(/^[\s:]+/,''):'';}
     let cover='';try{
      const img=Array.from(document.images).filter(x=>x.complete&&x.naturalWidth>=150&&Math.abs(x.naturalHeight/x.naturalWidth-1)<0.12).sort((a,b)=>b.width-a.width)[0];
      if(img){const c=document.createElement('canvas');c.width=c.height=Math.min(900,img.naturalWidth);c.getContext('2d').drawImage(img,0,0,c.width,c.height);cover=c.toDataURL('image/jpeg',.92);}
     }catch{}
     const title=Array.from(document.querySelectorAll('h1,h2')).map(x=>x.innerText.trim()).find(t=>t&&!/^(my free mp3|free mp3 download)$/i.test(t))||'';
     return {artist:get('ARTIST'),title,album:get('ALBUM'),year:get('YEAR'),cover};
    })()");
    var tags=JsonSerializer.Deserialize<SourceTags>(json)??new SourceTags();
    if(string.IsNullOrEmpty(tags.cover))tags.cover=await VisibleArtwork();
    return tags;
   }catch{return new SourceTags();}
  }
  // Offer only the visible cover rectangle. No separate requests to artwork hosts.
  async Task<string> VisibleArtwork(){
   try{
    string url=web.Source.AbsoluteUri;
    string rect=await web.ExecuteScriptAsync(@"(()=>{
     const candidates=[...document.images,...document.querySelectorAll('[class*=cover i],[class*=artwork i]')];
     for(const el of candidates){
      if(el.tagName!=='IMG' && !getComputedStyle(el).backgroundImage.startsWith('url('))continue;
      const r=el.getBoundingClientRect();
      if(r.width<145||Math.abs(r.width-r.height)>8||r.top<0||r.left<0||r.bottom>innerHeight||r.right>innerWidth)continue;
      if(!el.contains(document.elementFromPoint(r.left+r.width/2,r.top+r.height/2)))continue;
      return [r.left/innerWidth,r.top/innerHeight,r.width/innerWidth,r.height/innerHeight];
     }return null;
    })()");
    var r=JsonSerializer.Deserialize<double[]>(rect);
    if(r==null||r.Length!=4||url!=web.Source.AbsoluteUri)return "";
    using(var buffer=new MemoryStream()){
     await web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,buffer);
     if(url!=web.Source.AbsoluteUri)return "";
     buffer.Position=0;
     using(var bmp=new Bitmap(buffer)){
      var area=new Rectangle((int)Math.Round(r[0]*bmp.Width),(int)Math.Round(r[1]*bmp.Height),(int)(r[2]*bmp.Width),(int)(r[3]*bmp.Height));
      if(area.Width<120||area.Width>1200||area.Height>1200)return "";
      using(var crop=bmp.Clone(area,System.Drawing.Imaging.PixelFormat.Format24bppRgb))
      using(var jpg=new MemoryStream()){
       crop.Save(jpg,System.Drawing.Imaging.ImageFormat.Jpeg);
       return "data:image/jpeg;base64,"+Convert.ToBase64String(jpg.ToArray());
      }
     }
    }
   }catch{return "";}
  }
  void Download(object sender,CoreWebView2DownloadStartingEventArgs e){
   e.Handled=true;
   var op=e.DownloadOperation;
   if(transfer!=null||processing||!Mp3Source.Allowed(web.Source?.AbsoluteUri)||!Mp3Source.Allowed(op.Uri.StartsWith("blob:",StringComparison.Ordinal)?op.Uri.Substring(5):op.Uri)||
      op.TotalBytesToReceive>Mp3Source.MaxBytes||(!e.ResultFilePath.EndsWith(".mp3",StringComparison.OrdinalIgnoreCase)&&op.MimeType!="audio/mpeg")){
    e.Cancel=true;status.Text="Download nicht übernommen. Bitte eine MP3 von MyFreeMP3 auswählen oder eine lokale Datei öffnen.";return;
   }
   Clean();
   pending=Path.Combine(Path.GetTempPath(),"MW-"+Guid.NewGuid().ToString("N")+".mp3");
   e.ResultFilePath=pending;transfer=op;
   Task<SourceTags> hints=ReadPage();
   op.BytesReceivedChanged+=(s,args)=>{
    if(transfer!=op)return;
    if(op.BytesReceived>Mp3Source.MaxBytes)op.Cancel();
    else status.Text="MP3 wird geladen · "+(op.BytesReceived/1048576d).ToString("0.0")+" MB";
   };
   op.StateChanged+=async(s,args)=>{
    if(transfer!=op||op.State==CoreWebView2DownloadState.InProgress)return;
    transfer=null;
    if(op.State!=CoreWebView2DownloadState.Completed){status.Text="Download abgebrochen oder unterbrochen.";Clean();return;}
    processing=true;
    try{var meta=await hints;await Task.Yield();if(!IsDisposed)await Accept(pending,meta);}
    catch(Exception ex){status.Text=ex.Message;}
    finally{processing=false;Clean();if(SavedPath!=null)Close();}
   };
  }
  async void PickFile(){
   if(transfer!=null||processing)return;
   processing=true;
   try{
    using(var picker=new AppFileDialog{Title="MP3 auswählen",Filter="MP3-Audio|*.mp3"}){
     if(picker.ShowDialog(this)!=DialogResult.OK)return;
     await Accept(picker.FileName,new SourceTags());
    }
   }catch(Exception ex){status.Text=ex.Message;}
   finally{processing=false;if(SavedPath!=null)Close();}
  }
  async Task Accept(string path,SourceTags hints){
   status.Text="MP3 wird geprüft …";
   var tags=await Task.Run(()=>Mp3Source.Inspect(path,hints));
   if(!Directory.Exists(folder.Text))ChooseFolder();
   if(!Directory.Exists(folder.Text)){status.Text="Kein Speicherort gewählt.";return;}
   using(var dialog=new ModernForm{Text="MP3 prüfen und übernehmen",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(570,367),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
    var a=new StudioTextBox{Text=tags.artist.Length==0?wish?.artist:tags.artist,Width=395,Left=135,Top=22};
    var t=new StudioTextBox{Text=tags.title.Length==0?wish?.title:tags.title,Width=395,Left=135,Top=66};
    var ok=MainView.StudioButton("MP3 übernehmen",()=>dialog.DialogResult=DialogResult.OK,true);ok.Location=new Point(135,307);ok.Width=185;
    var cancel=MainView.StudioButton("Abbrechen",()=>dialog.DialogResult=DialogResult.Cancel);cancel.Location=new Point(335,307);cancel.Width=145;
    dialog.Controls.AddRange(new Control[]{new Label{Text="Interpret",Left=20,Top=25},a,new Label{Text="Titel",Left=20,Top=69},t,
     new Label{Text=string.Join(" · ",new[]{tags.album,tags.year}.Where(x=>!string.IsNullOrEmpty(x)))+"\r\n"+folder.Text+"\r\nVorhandene Dateien bleiben erhalten.",Left=20,Top=108,Width=520,Height=94,AutoEllipsis=true},ok,cancel});
    var art=new PictureBox{Location=new Point(22,202),Size=new Size(92,92),SizeMode=PictureBoxSizeMode.Zoom};
    var useArt=new CheckBox{Left=135,Top=227,Width=400,Height=46,Text="Dieses Cover von der Webseite übernehmen",Visible=false};
    if(tags.cover?.StartsWith("data:image/jpeg;base64,")==true){
     try{
      using(var buffer=new MemoryStream(Convert.FromBase64String(tags.cover.Substring(23))))
      using(var img=Image.FromStream(buffer))art.Image=new Bitmap(img);
      useArt.Visible=true;
     }catch{tags.cover="";}
    }
    dialog.Controls.Add(art);dialog.Controls.Add(useArt);
    dialog.Disposed+=(s,e)=>art.Image?.Dispose();
    dialog.AcceptButton=ok;dialog.CancelButton=cancel;
    void Check()=>ok.Enabled=!string.IsNullOrWhiteSpace(a.Text)&&!string.IsNullOrWhiteSpace(t.Text);
    a.TextChanged+=(s,e)=>Check();t.TextChanged+=(s,e)=>Check();Check();
    if(dialog.ShowDialog(this)!=DialogResult.OK){status.Text="Übernahme abgebrochen.";return;}
    tags.artist=a.Text;tags.title=t.Text;if(!useArt.Checked)tags.cover="";
   }
   string target=folder.Text;
   status.Text="MP3 wird ohne Neukodierung gespeichert …";
   SavedPath=await Task.Run(()=>Mp3Source.Save(path,target,tags));
  }
  void Clean(){
   if(pending==null)return;
   try{File.Delete(pending);pending=null;}catch(IOException){}catch(UnauthorizedAccessException){}
  }
 }
}
