using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Forms;
using Musikbox;
using MusikboxTests;
class Layout69 {
 static IEnumerable<Control> All(Control c){yield return c; foreach(Control b in c.Controls)foreach(var x in All(b))yield return x;}
 [STAThread] static void Main(){
  Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
  Application.EnableVisualStyles();
  Application.SetCompatibleTextRenderingDefault(false);
  string root=Directory.CreateTempSubdirectory("Layout69-").FullName;
  Console.WriteLine(root);
  using(var view=new MainView(Path.Combine(root,"Layout.json"))){
   var controller=new Controller(view,Path.Combine(root,"Sicherungen"),new Playback(new PlaybackTestDevice()),new VoiceService(()=>null,(pcm,prompt,token)=>System.Threading.Tasks.Task.FromResult(""),false));
   view.ShowInTaskbar=false;view.Opacity=0;view.Show();view.WindowState=FormWindowState.Normal;
   Application.DoEvents();view.WindowState=FormWindowState.Normal;Application.DoEvents();
   foreach(int width in new[]{1920,1600,1366,1262,1100,1000}){
    view.WindowState=FormWindowState.Normal;view.ClientSize=new Size(width,900);Application.DoEvents();
    foreach(string page in new[]{"Video-Audio-Import","Tag-Editor","MP3Gain","FFmpeg","fre:ac","Wiedergabelisten","Coversuche","Export","Statistiken","Einstellungen","Bibliothek"}){
     typeof(Controller).GetMethod("OpenStudioModule",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(controller,new object[]{page});
     Application.DoEvents();
     var host=view.ModuleHost;
     var bars=All(host).Where(c=>c.Visible&&c.GetType().Name=="StudioToolRow").ToList();
     foreach(var bar in bars){
      foreach(var box in All(bar).OfType<StudioTextBox>().Where(b=>b.Visible&&!b.Multiline)){
       if(Math.Abs(2*box.Top+box.Height-box.Parent.ClientSize.Height)>2)throw new Exception("Text "+page+box.Bounds+box.Parent.Size);
       if(box.ReadOnly)box.Text=@"D:\Musik\Neue Countrymusik";
      }
      if(bar.PointToScreen(Point.Empty).Y+bar.Height>host.PointToScreen(Point.Empty).Y+host.Height+1)throw new Exception("CLIP "+width+" "+page+" "+bar.Height+"/"+host.Height);
      var items=bar.Controls.Cast<Control>().Where(c=>c.Visible).ToList();
      foreach(var c in items){
       if(c is Label && items.IndexOf(c)+1<items.Count && items[items.IndexOf(c)+1].Top>=c.Bottom)throw new Exception("Abgetrennt: "+c.Text);
       if(c.Right>bar.ClientSize.Width+1 || c.Bottom>bar.ClientSize.Height+1 || items.Any(x=>x!=c&&x.Bounds.IntersectsWith(c.Bounds)))throw new Exception("CHECK "+page+" "+c.GetType().Name+" "+c.Bounds+"/"+bar.ClientSize);
      }
      if(width==1100&&bar.Height>0&&items.Count>0){
       using(var img=new Bitmap(bar.Width,bar.Height)){bar.DrawToBitmap(img,bar.ClientRectangle);img.Save(Path.Combine(root,page.Replace(":","")+items.Count+".png"));}
      }
     }
     if(page=="Video-Audio-Import"&&!All(host).Any(c=>c.Visible&&c.Text=="Video- oder MP3-Link"))throw new Exception("Label");
    }
    Console.WriteLine("PASS width "+width+" effective "+view.ClientSize.Width+" DPI "+view.DeviceDpi);
   }
   view.Close();
  }
 }
}
