using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Reflection;
using Musikbox;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Core;
class Mp3Test70 {
 static void Check(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("PASS "+name);}
 [STAThread] static void Main(string[] args){
  Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);Application.EnableVisualStyles();
  var root=Directory.CreateTempSubdirectory("MW70-").FullName;
  Console.WriteLine(root);
  var source=args[0];
  Check(Mp3Source.Allowed(Mp3Source.Home)&&Mp3Source.Allowed("https://s1.myfreemp3.ink/download/ui/123"),"Site + subdomain");
  Check(!Mp3Source.Allowed("https://myfreemp3.ink.example.com/")&&!Mp3Source.Allowed("https://myfreemp3.ink@other.test/")&&!Mp3Source.Allowed("file:///sample.mp3"),"Other hosts rejected");
  string bad=Path.Combine(root,"fake.mp3"); File.WriteAllText(bad,"<html>"+new string('x',1100));
  try{Mp3Source.Inspect(bad,new SourceTags());throw new Exception("HTML accepted");}catch(IOException){Console.WriteLine("PASS HTML rejected");}
  using(var bmp=new Bitmap(256,256))using(var stream=new MemoryStream()){
   bmp.Save(stream,System.Drawing.Imaging.ImageFormat.Jpeg);
   var metadata=new SourceTags{artist="Test Band",title="Sample",album="Radio",year="2025",cover="data:image/jpeg;base64,"+Convert.ToBase64String(stream.ToArray())};
   string result=Mp3Source.Save(source,root,metadata);
   var stored=Mp3Source.Inspect(result,new SourceTags{artist="Wrong",title="Wrong"});
   Check(stored.artist=="Test Band"&&stored.title=="Sample"&&stored.album=="Radio"&&stored.year=="2025","Tags");
   using(var track=TagLib.File.Create(result))Check(track.Tag.Pictures.Length==1,"Cover");
   string copy=Mp3Source.Save(result,root,stored);
   Check(copy!=result&&File.ReadAllBytes(copy).SequenceEqual(File.ReadAllBytes(result)),"Identical duplicate with unique filename");
   var project=new Project();var song=LibraryAudioImport.Add(project,null,new[]{result},MediaMetadata.Read).Single();
   Check(new Wish{artist=song.Artist,title=song.Title}.Key==new Wish{artist="test band",title="Sample"}.Key,"Library and wishlist");
  }
  using(var w=new MyFreeMp3Window(root,null,new Wish{artist="Lauren Alaina",title="Road Less Traveled"})){
   w.Opacity=0;w.ShowInTaskbar=false;
   var web=w.Controls.OfType<WebView2>().Single();
   Exception failed=null;
   w.Shown+=async(s,e)=>{
    try{
     for(int i=0;i<200&&web.CoreWebView2==null;i++)await Task.Delay(100);
     Check(web.CoreWebView2!=null,"WebView2");
     var core=web.CoreWebView2;
     for(int i=0;i<100&&string.IsNullOrEmpty(core.DocumentTitle);i++)await Task.Delay(100);
     Console.WriteLine("Start: "+core.DocumentTitle);
     using(var image=new Bitmap(w.Width,w.Height)){w.DrawToBitmap(image,w.ClientRectangle);image.Save(Path.Combine(root,"browser.png"));}
     if(args.Length>1 && Mp3Source.Allowed(args[1])){
      await Task.Delay(1300);
      await (Task)typeof(MyFreeMp3Window).GetMethod("Search",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(w,null);
      await Task.Delay(4500);
      Console.WriteLine("Search: "+core.DocumentTitle+" / "+w.Controls.OfType<Label>().First().Text);
      using(var stream=File.Create(Path.Combine(root,"search.jpg")))await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Jpeg,stream);
      core.Navigate(args[1]);
      for(int i=0;i<80&&(!core.Source.Contains("/download/")||!core.DocumentTitle.Contains("Download"));i++)await Task.Delay(100);
      await Task.Delay(1000);
      var live=await (Task<SourceTags>)typeof(MyFreeMp3Window).GetMethod("ReadPage",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(w,null);
      Console.WriteLine("Live: "+live.artist+" | "+live.title+" | "+live.album+" | "+live.year+" cover="+live.cover.Length);
     }
     string pages=Directory.CreateDirectory(Path.Combine(root,"mock")).FullName;
     Directory.CreateDirectory(Path.Combine(pages,"download"));
     File.WriteAllText(Path.Combine(pages,"index.html"),"<form onsubmit=\"event.preventDefault();window.open('/download/song.html','_blank');\"><input name='q' type='search'></form>");
     File.WriteAllText(Path.Combine(pages,"download","song.html"),"<title>Song</title><h1>Sample</h1><p>ARTIST</p><p>Test Band</p><p>ALBUM</p><p>Demo</p><p>YEAR</p><p>2026</p>");
     File.Copy(source,Path.Combine(pages,"download","tone.mp3"));
     core.SetVirtualHostNameToFolderMapping("fixture.myfreemp3.ink",pages,CoreWebView2HostResourceAccessKind.DenyCors);
     core.Navigate("https://fixture.myfreemp3.ink/index.html");
     for(int i=0;i<50&&!core.Source.EndsWith("index.html");i++)await Task.Delay(100);
     await Task.Delay(350);
     await (Task)typeof(MyFreeMp3Window).GetMethod("Search",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(w,null);
     for(int i=0;i<50&&core.DocumentTitle!="Song";i++)await Task.Delay(100);
     Check(core.DocumentTitle=="Song","Search and second window");
     var tags=await (Task<SourceTags>)typeof(MyFreeMp3Window).GetMethod("ReadPage",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(w,null);
     Check(tags.title=="Sample"&&tags.artist=="Test Band"&&tags.year=="2026","Metadata from mock download page");
     if(core.Source!="https://fixture.myfreemp3.ink/download/song.html")throw new Exception("Test page not loaded");
     await core.ExecuteScriptAsync("const a=document.createElement('a');a.href='tone.mp3';a.download='tone.mp3';document.body.appendChild(a);a.click()");
     for(int i=0;i<80;i++){
      await Task.Delay(100);
      var dialog=Application.OpenForms.Cast<Form>().FirstOrDefault(f=>f.Owner==w && f.Text.StartsWith("MP3 prüfen"));
      if(dialog!=null){dialog.AcceptButton.PerformClick();break;}
     }
     for(int i=0;i<40 && w.SavedPath==null;i++)await Task.Delay(100);
     if(w.SavedPath==null)throw new Exception(w.Controls.OfType<Label>().First().Text);
    }catch(Exception ex){failed=ex;}finally{w.Close();}
   };
   Application.Run(w);
   if(failed!=null)throw failed;
   Check(w.SavedPath!=null && File.Exists(w.SavedPath),"Download and import");
  }
 }
}
