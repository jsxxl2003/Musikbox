using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Diagnostics;using System.Runtime.Serialization.Json;using System.Threading.Tasks;using System.Windows.Forms;
namespace Musikbox {
 public sealed class IphoneTransferJob {
  public string Root,Input,Command,Label;public byte[] Preview;
 }
 public static class IphoneTransferCompletion {
  public static bool Verified(FavoriteTransferResult result){return result!=null&&result.Success&&result.Completed&&(result.Items==null||result.Items.All(x=>x.Verified));}
 }
 public partial class Controller {
  void SendToIphone(){
   if(busy)return;v.Songs.EndEdit();var songs=SelectedSongs();if(songs.Count==0){AppMessage.Show(v,"Bitte zuerst die gewünschten MP3-Titel markieren.");return;}
   if(songs.Any(s=>!String.Equals(Path.GetExtension(s.Source),".mp3",StringComparison.OrdinalIgnoreCase))){AppMessage.Show(v,"Bitte eigene MP3-Titel auswählen.");return;}
   if(songs.Count>499){AppMessage.Show(v,"Bitte höchstens 499 Titel pro Übernahme auswählen.");return;}
   string exe=PortablePaths.Tool(Path.Combine("Apple-Favoriten","Apple-Favoriten-Test.exe"));if(!File.Exists(exe)){AppMessage.Show(v,"Das iPhone-Werkzeug fehlt. Bitte das vollständige Paket entpacken.");return;}
   string root=Path.Combine(PortablePaths.Data,"iPhone-Senden",DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff"));Directory.CreateDirectory(root);
   var jobs=new List<IphoneTransferJob>();var items=songs.Select(song=>new{Song=song,Value=favoriteChoices.Get(song.Source)??song.Favorite}).Where(x=>x.Value.HasValue).GroupBy(x=>Path.GetFullPath(x.Song.Source),StringComparer.OrdinalIgnoreCase).Select(g=>g.First()).Select(x=>new FavoriteTransferItem{Source=x.Song.Source,Artist=x.Song.Artist,Title=x.Song.Title,Album=x.Song.Album,Duration=x.Song.Duration,Favorite=x.Value.Value}).ToList();
   if(items.Count>0){string folder=Path.Combine(root,"Favoriten");Directory.CreateDirectory(folder);string input=Path.Combine(folder,"Auftrag.json");using(var f=File.Create(input))new DataContractJsonSerializer(typeof(List<FavoriteTransferItem>)).WriteObject(f,items);jobs.Add(new IphoneTransferJob{Root=folder,Input=input,Command="--batch",Label=items.Count+" Favoriten"});}
   int coverIndex=0;foreach(var song in songs.GroupBy(s=>Path.GetFullPath(s.Source),StringComparer.OrdinalIgnoreCase).Select(g=>g.First())){byte[] image=null;if(!String.IsNullOrEmpty(song.Artwork)&&File.Exists(song.Artwork))image=File.ReadAllBytes(song.Artwork);else if(File.Exists(song.Source))image=MediaMetadata.Artwork(song.Source);if(image!=null)jobs.Add(PrepareIphoneCover(song,image,Path.Combine(root,"Cover-"+(++coverIndex).ToString("D3"))));}
   var coverJobs=jobs.Where(j=>j.Command=="--cover").ToList();
   using(var dialog=new IphoneTransferView("an iPhone senden",songs.Count+" ausgewählte Titel · iPhone per USB anschließen und entsperren.\r\nMusik-App und CopyTrans während der Übertragung schließen.\r\nFavoriten und Cover werden den jeweiligen Titeln zugeordnet. Albumcover können ebenfalls aktualisiert werden.",songs.Count==1?coverJobs.FirstOrDefault()?.Preview:null)){
    var status=dialog.Status;var start=dialog.StartTransfer;var close=dialog.CloseTransfer;var reportOpen=dialog.OpenReport;start.Text="an iPhone senden";
    dialog.Favorites.Text="Favoriten ("+items.Count+")";dialog.Favorites.Enabled=dialog.Favorites.Checked=items.Count>0;
    dialog.Covers.Text="Cover ("+coverJobs.Count+" / "+songs.Count+")";dialog.Covers.Enabled=dialog.Covers.Checked=coverJobs.Count>0;
    dialog.ChooseCover.Visible=songs.Count==1;
    Action updateStart=()=>start.Enabled=(dialog.Favorites.Checked&&dialog.Favorites.Enabled)||(dialog.Covers.Checked&&dialog.Covers.Enabled);
    dialog.Favorites.CheckedChanged+=(s,e)=>updateStart();dialog.Covers.CheckedChanged+=(s,e)=>updateStart();updateStart();
    status.Text=coverJobs.Count<songs.Count?"Für "+(songs.Count-coverJobs.Count)+" Titel ist kein lokales Cover vorhanden. "+(songs.Count==1?"Bei Bedarf „Cover auswählen“ verwenden.":"Diese Titel werden bei der Coverübernahme ausgelassen."):"Vorhandene lokale Cover werden übertragen.";
    dialog.ChooseCover.Click+=(s,e)=>{try{using(var picker=new AppOpenFileDialog{Filter="Coverbilder|*.jpg;*.jpeg;*.png",Title="Cover für "+songs[0].Artist+" – "+songs[0].Title+" auswählen"}){if(picker.ShowDialog(dialog)!=DialogResult.OK)return;var job=PrepareIphoneCover(songs[0],File.ReadAllBytes(picker.FileName),Path.Combine(root,"Cover-"+(++coverIndex).ToString("D3")));jobs.RemoveAll(j=>j.Command=="--cover");jobs.Add(job);dialog.SetPreview(job.Preview);dialog.Covers.Text="Cover (1 / 1)";dialog.Covers.Enabled=dialog.Covers.Checked=true;status.Text="Ausgewähltes Cover wird übertragen.";updateStart();}}catch(Exception ex){AppMessage.Show(dialog,ex.Message);}};
    close.Click+=(s,e)=>dialog.Close();reportOpen.Click+=(s,e)=>Process.Start(new ProcessStartInfo(root){UseShellExecute=true});
    string activeRoot=null,activeLabel="";var progressTimer=new System.Windows.Forms.Timer{Interval=500};progressTimer.Tick+=(s,e)=>{try{if(activeRoot==null)return;string log=Path.Combine(activeRoot,"Protokoll.txt");if(File.Exists(log)){status.Text=activeLabel+Environment.NewLine+String.Join(Environment.NewLine,File.ReadAllLines(log).Reverse().Take(12).Reverse());status.SelectionStart=status.TextLength;status.ScrollToCaret();}}catch(IOException){}};
    bool running=false;dialog.FormClosing+=(s,e)=>{if(running)e.Cancel=true;};
    start.Click+=async(s,e)=>{
     if(running)return;var selected=jobs.Where(j=>j.Command=="--batch"?dialog.Favorites.Checked:dialog.Covers.Checked).ToList();if(selected.Count==0)return;
     running=true;bool success=false;int verified=0;start.Enabled=close.Enabled=dialog.Favorites.Enabled=dialog.Covers.Enabled=dialog.ChooseCover.Enabled=false;SetBusy(true);progressTimer.Start();
     try{
      foreach(var job in selected){activeRoot=job.Root;activeLabel=(verified+1)+" / "+selected.Count+" · "+job.Label;status.Text=activeLabel;
       await Task.Run(()=>{var info=new ProcessStartInfo(exe){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Path.GetDirectoryName(exe)};info.ArgumentList.Add(job.Command);info.ArgumentList.Add(job.Input);info.ArgumentList.Add(job.Root);using(var process=Process.Start(info)){if(!process.WaitForExit(180000)){process.Kill(true);throw new TimeoutException("Zeitlimit erreicht. Bitte das Ergebnis auf dem iPhone prüfen; keine automatische Wiederholung.");}}});
       FavoriteTransferResult result;using(var f=File.OpenRead(Path.Combine(job.Root,"Ergebnis.json")))result=(FavoriteTransferResult)new DataContractJsonSerializer(typeof(FavoriteTransferResult)).ReadObject(f);
       if(!IphoneTransferCompletion.Verified(result))throw new InvalidOperationException(result?.Message??"Übertragung nicht bestätigt.");
       if(job.Command=="--batch"&&result.Items!=null)foreach(var entry in result.Items)favoriteChoices.Set(entry.Source,entry.Favorite);verified++;
      }
      success=true;v.Status.Text="An iPhone gesendet · alle ausgewählten Favoriten und Cover überprüft.";v.Songs.Invalidate();
     }catch(Exception ex){status.Text=verified+" / "+selected.Count+" Übertragungsschritte bestätigt.\r\n"+ex.Message+"\r\nBericht: "+root;v.Status.Text="iPhone-Übertragung unvollständig: "+ex.Message;}
     finally{progressTimer.Stop();activeRoot=null;running=false;SetBusy(false);close.Enabled=reportOpen.Enabled=true;}
     if(success)dialog.Close();
    };
    try{dialog.ShowDialog(v);}finally{progressTimer.Dispose();}
   }
  }
 }
}
