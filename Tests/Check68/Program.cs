using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
using Musikbox;
class Verify {
 [STAThread] static void Main(string[] args){
  string dir=Directory.CreateTempSubdirectory("Check68-").FullName;
  string tool=Path.GetFullPath(args[0]);
  string exe=Path.Combine(tool,"mp3gain","mp3gain.exe");
  string copy(string name){string file=Path.Combine(dir,name+".mp3");File.Copy(args[1],file);return file;}
  Song song(string name)=>new Song{Artist="Test",Album="Demo",Title=name,Source=copy(name)};
  Song one=song("Can't stop - 曲"),two=song("Error"),bad=song("Bad");
  File.WriteAllText(bad.Source,"not an mp3");
  foreach(string mode in new[]{"Analyse","Track","Undo","Albumanalyse","Album"}){
   string log=BatchGain.ApplyOriginals(new[]{one,two},exe,mode,89,()=>{});
   Console.WriteLine(mode+" "+log.Split('\n')[0]);
  }
  try{BatchGain.ApplyOriginals(new[]{bad,two},exe,"Track",90,()=>{});throw new Exception("Invalid file accepted");}
  catch(IOException e) when(e.Message.Contains("1 / 2 Dateien")){Console.WriteLine("Mixed batch OK");}
  if(File.ReadAllText(bad.Source)!="not an mp3")throw new Exception();
  try{BatchGain.ApplyOriginals(new[]{one},exe,"Track",89,()=>throw new OperationCanceledException());throw new Exception();}
  catch(OperationCanceledException){}
  var wish=new Wish{artist="Stella Lefty",title="Boston"};
  string file=Path.Combine(dir,"wish.json");
  File.WriteAllText(file,"{\"format\":\"mw.wishes.v1\",\"tracks\":[{\"artist\":\"Stella Lefty\",\"title\":\"Boston\"}]}");
  var data=WishList.Read(file).Merge(new[]{wish,new Wish{artist="Test Band",title="Song",note="Radio"}});
  data.Save(file);
  if(WishList.Read(file).tracks.Count!=2)throw new Exception();
  using(var w=new WishesWindow(new List<Wish>{wish},file)){
   w.StartPosition=FormStartPosition.Manual;w.Location=new Point(-4000,-4000);w.Show();Application.DoEvents();
   using(var img=new Bitmap(w.Width,w.Height)){w.DrawToBitmap(img,w.ClientRectangle);img.Save(Path.Combine(dir,"check.png"));}
   w.Close();
  }
  Console.WriteLine(dir);
  if(args.Length>2){
   var files=VideoAudioImport.Download(args[2],"mp3",2,dir,Path.Combine(tool,"yt-dlp","yt-dlp.exe"),Path.Combine(tool,"ffmpeg","ffmpeg.exe"),null,()=>{},null);
   Console.WriteLine("Link OK: "+MediaMetadata.Read(files[0]).Duration);
  }
 }
}
