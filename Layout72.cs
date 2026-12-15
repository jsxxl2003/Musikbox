using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Drawing;
using Musikbox;
class Layout72 {
 sealed class Dummy:IIphoneTransferWorker {
  public static string Calls="";
  public bool Available=>true;
  public System.Threading.Tasks.Task<FavoriteTransferResult> RunAsync(IphoneTransferJob job){
   using var doc=System.Text.Json.JsonDocument.Parse(File.ReadAllText(job.Input));
   if(job.Command=="--mp3-batch")Calls+=doc.RootElement.GetArrayLength()+",";
   else if(job.Command=="--album-cover-test"&&doc.RootElement.GetProperty("UseTemporaryTrack").GetBoolean()&&File.Exists(Path.Combine(job.Root,"Albumcover-Test.mp3")))Calls+="cover";
   return System.Threading.Tasks.Task.FromResult(new FavoriteTransferResult{Success=true,Completed=true,Items=new System.Collections.Generic.List<FavoriteTransferStatus>()});
  }
 }
 [STAThread] static void Main(string[] args){
  Application.EnableVisualStyles();
  var root=Directory.CreateTempSubdirectory("MW72-").FullName;
  using var v=new MainView(Path.Combine(root,"layout.json"));
  var c=new Controller(v,root,new Playback(new MusikboxTests.PlaybackTestDevice()),null,new Dummy());
  void Page(string name){typeof(Controller).GetMethod("OpenStudioModule",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(c,new object[]{name});Application.DoEvents();}
  var p=new Project();
  var folder=new BoxFolder{Name="Test",SourceDirectory=root,Cover=Path.Combine(root,"folder.jpg")};
  using(var image=new Bitmap(300,300))image.Save(folder.Cover,System.Drawing.Imaging.ImageFormat.Jpeg);
  for(int i=0;i<60;i++)folder.Songs.Add(new Song{Source=Path.Combine(root,i+".mp3"),Title="Track "+i,Artist="Example",Album="Test",Favorite=true,Artwork=folder.Cover});
  p.Folders.Add(folder);
  typeof(Controller).GetMethod("ReplaceProject",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(c,new object[]{p,null,true});v.ShowInTaskbar=false;v.Opacity=0;v.Show();Application.DoEvents();v.WindowState=FormWindowState.Normal;
  foreach(int width in new[]{1920,1450,1200}){
   v.ClientSize=new Size(width,900);Page("MP3Gain");
   var panel=v.ModuleHost.Controls[0].Controls[0];Console.WriteLine(panel.AccessibleName+" "+String.Join(",",panel.Controls.Cast<Control>().Select(x=>x.GetType().Name)));var g=panel.Controls.OfType<GainProgressView>().Single();
   g.Height=g.RequiredHeight;g.Visible=true;
   var log=g.Parent.Controls.Cast<Control>().Single(x=>x.Dock==DockStyle.Bottom);
   log.Height=48;v.RefreshStudioLibrary();Application.DoEvents();
   Console.WriteLine(width+" progress bottom "+g.Bottom+" log top "+log.Top);
   if(g.Bottom>log.Top||g.Top<g.Parent.Controls.OfType<FlowLayoutPanel>().First().Bottom)throw new Exception("Overlap");
   Page("Video-Audio-Import");
   var b=v.ModuleHost.Controls[0].Controls[0].Controls.OfType<FlowLayoutPanel>().SelectMany(x=>x.Controls.OfType<Button>()).Single(x=>x.Text=="Wunschliste");
   if(!b.Visible||b.Right>b.Parent.ClientSize.Width||b.Bottom>b.Parent.ClientSize.Height)throw new Exception("Button");
   Console.WriteLine("Wunschliste OK");
  }

  Page("Bibliothek");v.Songs.SelectAll();
  typeof(Controller).GetMethod("SendToIphone",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(c,null);
  var d=Application.OpenForms.OfType<IphoneTransferView>().Single();
  d.Files.Checked=true;
  if(!d.AlbumCoverTrial.Checked||!d.AlbumCovers.Checked)throw new Exception("Album automation");
  d.Files.Checked=false;
  if(d.AlbumCoverTrial.Checked||d.AlbumCovers.Checked||!d.Favorites.Checked)throw new Exception("Reset");
  d.Files.Checked=true;
  d.AlbumCovers.Checked=false;
  if(d.AlbumCoverTrial.Checked)throw new Exception("Opt out");
  d.AlbumCovers.Checked=true;
  if(!d.AlbumCoverTrial.Checked)throw new Exception("Opt in");
  Console.WriteLine($"{d.Files.Text} {d.Files.Checked} {d.Favorites.Text} {d.Favorites.Checked} {d.AlbumCovers.Text} {d.AlbumCoverTrial.Enabled}");if(!d.AlbumCoverTrial.Enabled||!d.Files.Checked||!d.Favorites.Checked||!d.Files.Text.Contains("60"))throw new Exception("Options");
  Console.WriteLine("60 MP3 + favorites + album trial OK");
  if(args.Length>0){
   ((Project)typeof(Controller).GetField("p",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(c)).FfmpegExecutable=Path.GetFullPath(args[0]);
   d.StartTransfer.PerformClick();
   var clock=System.Diagnostics.Stopwatch.StartNew();
   while(!d.IsDisposed&&clock.ElapsedMilliseconds<12000){Application.DoEvents();System.Threading.Thread.Sleep(10);}
   Console.WriteLine(Dummy.Calls);
   if(Dummy.Calls!="32,28,cover"||!d.IsDisposed)throw new Exception("Sequence "+d.Status.Text);
  }else d.Close();
 }
}
