using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Diagnostics;using System.Runtime.Serialization.Json;using System.Threading.Tasks;using System.Windows.Forms;
namespace Musikbox {
 public sealed class IphoneTransferJob {
  public string Root,Input,Command,Label;public byte[] Preview;public bool AlbumCover;
 }
 public static class IphoneTransferCompletion {
  public static bool Verified(FavoriteTransferResult result){return result!=null&&result.Success&&result.Completed&&(result.Items==null||result.Items.All(x=>x.Verified));}
 }
 public partial class Controller {
  // Once a block is registered by the device, let that sync finish and verify it.
  const int IphoneMp3BlockSize=32;
  IphoneTransferView iphoneDialog;readonly IIphoneTransferWorker iphoneWorker;bool iphoneSending;
  IEnumerable<IphoneTransferJob> PrepareIphoneAlbumCovers(List<Song> songs,string root){
   int index=0;
   foreach(var album in songs.Where(song=>!String.IsNullOrWhiteSpace(song.Album)).GroupBy(song=>song.Album.Trim()+"\0"+(String.IsNullOrWhiteSpace(song.AlbumArtist)?song.Artist:song.AlbumArtist)?.Trim(),StringComparer.OrdinalIgnoreCase)){
    var members=new HashSet<Song>(album);
    IphoneTransferJob job=null;
    try{
     var paths=p.Folders.Where(folder=>folder.Songs.Any(members.Contains)).Select(FolderArtwork.Resolve).Where(File.Exists).Distinct(StringComparer.OrdinalIgnoreCase).Take(2).ToArray();
     if(paths.Length==1)job=PrepareIphoneCover(album.First(),File.ReadAllBytes(paths[0]),Path.Combine(root,"Albumcover-"+(++index).ToString("D3")),true);
    }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
    if(job!=null)yield return job;
   }
  }
  void SendToIphone(){
   if(iphoneDialog!=null&&!iphoneDialog.IsDisposed){iphoneDialog.Show(v);iphoneDialog.Activate();return;}if(busy||iphoneSending)return;v.Songs.EndEdit();var songs=SelectedSongs();if(v.LibraryMode=="Alben"){
    var group=SelectedGroupRow()?.Tag as Tuple<string,string>;
    songs=group==null?new List<Song>():AlbumFolders(group.Item2).SelectMany(folder=>folder.Songs).Where(song=>String.Equals(song.Album??"",group.Item2,StringComparison.Ordinal)).ToList();
   }if(songs.Count==0){AppMessage.Show(v,"Bitte zuerst die gewünschten MP3-Titel markieren.");return;}
   if(songs.Any(s=>!String.Equals(Path.GetExtension(s.Source),".mp3",StringComparison.OrdinalIgnoreCase))){AppMessage.Show(v,"Bitte eigene MP3-Titel auswählen.");return;}
   if(songs.Count>499){AppMessage.Show(v,"Bitte höchstens 499 Titel pro Übernahme auswählen.");return;}
   if(!iphoneWorker.Available){AppMessage.Show(v,"Das iPhone-Werkzeug fehlt. Bitte das vollständige Paket entpacken.");return;}
   string reportPath=null;string root=Path.Combine(PortablePaths.Data,"iPhone-Senden",DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff"));Directory.CreateDirectory(root);
   var jobs=new List<IphoneTransferJob>();var items=songs.Select(song=>new{Song=song,Value=favoriteChoices.Get(song.Source)??song.Favorite}).Where(x=>x.Value.HasValue).GroupBy(x=>Path.GetFullPath(x.Song.Source),StringComparer.OrdinalIgnoreCase).Select(g=>g.First()).Select(x=>new FavoriteTransferItem{Source=x.Song.Source,Artist=x.Song.Artist,Title=x.Song.Title,Album=x.Song.Album,Duration=x.Song.Duration,Favorite=x.Value.Value}).ToList();
   int audioIndex=0;foreach(var song in songs.GroupBy(x=>Path.GetFullPath(x.Source),StringComparer.OrdinalIgnoreCase).Select(g=>g.First())){string folder=Path.Combine(root,"MP3-"+(++audioIndex).ToString("D3"));Directory.CreateDirectory(folder);string input=Path.Combine(folder,"Auftrag.json");using(var f=File.Create(input))new DataContractJsonSerializer(typeof(FavoriteTransferItem)).WriteObject(f,new FavoriteTransferItem{Source=song.Source,Artist=song.Artist,Title=song.Title,Album=song.Album,Duration=song.Duration});jobs.Add(new IphoneTransferJob{Root=folder,Input=input,Command="--mp3",Label="MP3: "+song.Artist+" – "+song.Title});}
   if(items.Count>0){string folder=Path.Combine(root,"Favoriten");Directory.CreateDirectory(folder);string input=Path.Combine(folder,"Auftrag.json");using(var f=File.Create(input))new DataContractJsonSerializer(typeof(List<FavoriteTransferItem>)).WriteObject(f,items);jobs.Add(new IphoneTransferJob{Root=folder,Input=input,Command="--batch",Label=items.Count+" Favoriten"});}
   int coverIndex=0;foreach(var song in songs.GroupBy(s=>Path.GetFullPath(s.Source),StringComparer.OrdinalIgnoreCase).Select(g=>g.First())){byte[] image=null;if(!String.IsNullOrEmpty(song.Artwork)&&File.Exists(song.Artwork))image=File.ReadAllBytes(song.Artwork);else if(File.Exists(song.Source))image=MediaMetadata.Artwork(song.Source);if(image!=null)jobs.Add(PrepareIphoneCover(song,image,Path.Combine(root,"Cover-"+(++coverIndex).ToString("D3"))));}
   var coverJobs=jobs.Where(j=>j.Command=="--cover").ToList();
   var albumJobs=PrepareIphoneAlbumCovers(songs,root).ToList();
   jobs.AddRange(albumJobs);
   var dialog=new IphoneTransferView("an iPhone senden",songs.Count+" ausgewählte Titel · iPhone per USB anschließen und entsperren.\r\nVorhandene MP3s werden übersprungen. Beim Versand eines vollständigen Ordners mit einem Album wird das Ordnerbild automatisch geprüft. Bei Bedarf wird kurz ein Testtitel angelegt und wieder entfernt.",songs.Count==1?coverJobs.FirstOrDefault()?.Preview:null);iphoneDialog=dialog;{
    var status=dialog.Status;var start=dialog.StartTransfer;var close=dialog.CloseTransfer;var reportOpen=dialog.OpenReport;start.Text="An iPhone senden";
    dialog.Files.Text="MP3-Dateien ("+audioIndex+")";dialog.Files.Checked=false;
    dialog.Favorites.Text="Favoriten ("+items.Count+")";dialog.Favorites.Enabled=dialog.Favorites.Checked=items.Count>0;
    dialog.Covers.Text="Titelcover ("+coverJobs.Count+" / "+songs.Count+")";dialog.Covers.Enabled=dialog.Covers.Checked=coverJobs.Count>0;
    dialog.AlbumCovers.Visible=true;dialog.AlbumCovers.Text="Albumcover ("+albumJobs.Count+")";dialog.AlbumCovers.Enabled=albumJobs.Count>0;
    dialog.ChooseCover.Visible=songs.Count==1;
    dialog.AlbumCoverTrial.Visible=albumJobs.Count==1;
    Action updateStart=()=>start.Enabled=dialog.Files.Checked||(dialog.Favorites.Checked&&dialog.Favorites.Enabled)||(dialog.Covers.Checked&&dialog.Covers.Enabled)||(dialog.AlbumCovers.Checked&&dialog.AlbumCovers.Enabled);
    Action updateOptions=()=>{
     bool test=dialog.AlbumCoverTrial.Checked&&!dialog.Files.Checked;
     dialog.AlbumCoverTrial.Enabled=albumJobs.Count==1;
     dialog.Files.Enabled=true;dialog.Favorites.Enabled=!test&&items.Count>0;
     dialog.Covers.Enabled=!test&&!dialog.Files.Checked&&jobs.Any(j=>j.Command=="--cover"&&!j.AlbumCover);
     dialog.AlbumCovers.Enabled=albumJobs.Count>0;dialog.ChooseCover.Enabled=!test&&songs.Count==1;
     updateStart();
    };
    var chosen=new HashSet<Song>(songs);
    bool fullFolder=albumJobs.Count==1 && p.Folders.Any(f=>f.Songs.Count==chosen.Count && chosen.SetEquals(f.Songs));
    bool automatic=false,changing=false;
    dialog.Files.CheckedChanged+=(s,e)=>{
     changing=true;
     try{
      if(dialog.Files.Checked && albumJobs.Count==1 && (fullFolder || dialog.AlbumCovers.Checked)){
       automatic=!dialog.AlbumCoverTrial.Checked;
       dialog.AlbumCoverTrial.Checked=true;
      }else if(!dialog.Files.Checked && automatic){
       dialog.AlbumCoverTrial.Checked=false;
       dialog.AlbumCovers.Checked=false;
       automatic=false;
      }
     }finally{changing=false;}
     if(!dialog.Files.Checked&&dialog.AlbumCoverTrial.Checked)dialog.Favorites.Checked=dialog.Covers.Checked=false;
     dialog.Covers.Text=dialog.Files.Checked?"Cover neuer MP3s automatisch":"Titelcover ("+jobs.Count(j=>j.Command=="--cover"&&!j.AlbumCover)+")";updateOptions();};
    dialog.Favorites.CheckedChanged+=(s,e)=>updateStart();dialog.Covers.CheckedChanged+=(s,e)=>updateStart();
    dialog.AlbumCovers.CheckedChanged+=(s,e)=>{if(!dialog.AlbumCovers.Checked)dialog.AlbumCoverTrial.Checked=false;else if(dialog.Files.Checked&&albumJobs.Count==1)dialog.AlbumCoverTrial.Checked=true;updateOptions();};
    dialog.AlbumCoverTrial.CheckedChanged+=(s,e)=>{
     if(!changing)automatic=false;
     if(dialog.AlbumCoverTrial.Checked){
      dialog.AlbumCovers.Checked=true;
      if(!dialog.Files.Checked)dialog.Favorites.Checked=dialog.Covers.Checked=false;
      status.Text="Für das Albumcover wird bei Bedarf ein kurzer Testtitel hinzugefügt, anschließend entfernt und das Ergebnis geprüft.";
     }else status.Text="Testtitel deaktiviert.";
     updateOptions();
    };
    updateOptions();
    status.Text=coverJobs.Count<songs.Count?"Für "+(songs.Count-coverJobs.Count)+" Titel ist kein lokales Cover vorhanden. "+(songs.Count==1?"Bei Bedarf „Cover auswählen“ verwenden.":"Diese Titel werden bei der Coverübernahme ausgelassen."):"Vorhandene lokale Cover werden übertragen.";
    dialog.ChooseCover.Click+=(s,e)=>{try{using(var picker=new AppOpenFileDialog{Filter="Coverbilder|*.jpg;*.jpeg;*.png",Title="Cover für "+songs[0].Artist+" – "+songs[0].Title+" auswählen"}){if(picker.ShowDialog(dialog)!=DialogResult.OK)return;var job=PrepareIphoneCover(songs[0],File.ReadAllBytes(picker.FileName),Path.Combine(root,"Cover-"+(++coverIndex).ToString("D3")));jobs.RemoveAll(j=>j.Command=="--cover"&&!j.AlbumCover);int index=jobs.FindIndex(j=>j.AlbumCover);jobs.Insert(index>=0?index:jobs.Count,job);dialog.SetPreview(job.Preview);dialog.Covers.Text="Cover (1 / 1)";dialog.Covers.Enabled=dialog.Covers.Checked=true;status.Text="Ausgewähltes Cover wird übertragen.";updateStart();}}catch(Exception ex){AppMessage.Show(dialog,ex.Message);}};
    close.Click+=(s,e)=>dialog.Close();reportOpen.Text="Bericht öffnen";reportOpen.Click+=(s,e)=>Process.Start(new ProcessStartInfo(reportPath==null?root:Path.GetDirectoryName(reportPath)){UseShellExecute=true});
    bool running=false,cancelRequested=false;var transferWatch=new Stopwatch();int activeStep=0,totalSteps=0,attempt=0;string activeRoot=null,activeLabel="";var progressTimer=new System.Windows.Forms.Timer{Interval=500};progressTimer.Tick+=(s,e)=>{try{if(activeRoot==null||cancelRequested)return;string log=Path.Combine(activeRoot,"Protokoll.txt");if(File.Exists(log)){var lines=IphoneProgressLog.ReadLines(log);var fileProgress=lines.LastOrDefault(line=>line.Contains("Dateifortschritt:"));if(fileProgress!=null){var match=System.Text.RegularExpressions.Regex.Match(fileProgress,@"Dateifortschritt: (\d+) / (\d+)");if(match.Success)dialog.SetFileProgress(Int32.Parse(match.Groups[1].Value),Int32.Parse(match.Groups[2].Value));}bool checking=lines.Any(line=>line.Contains("Synchronisationsdienst meldet Abschluss."));v.Status.Text=(checking?"iPhone-Nachprüfung läuft":"iPhone-Übertragung läuft")+" · "+activeStep+" / "+totalSteps+" · "+transferWatch.Elapsed.ToString(@"mm\:ss")+" · Anwendung bleibt bedienbar.";if(activeStep==totalSteps&&lines.Any(line=>line.Contains("Synchronisationsdienst meldet Abschluss."))&&dialog.Visible){dialog.BackgroundVerification();v.Status.Text="iPhone-Nachprüfung läuft im Hintergrund · "+transferWatch.Elapsed.ToString(@"mm\:ss")+" · Anwendung bleibt bedienbar.";}status.Text=activeLabel+Environment.NewLine+String.Join(Environment.NewLine,lines.Reverse().Take(12).Reverse());status.SelectionStart=status.TextLength;status.ScrollToCaret();}}catch(IOException){}};
    dialog.CancelTransfer.Click+=(s,e)=>{
     if(!running||cancelRequested)return;
     cancelRequested=true;dialog.CancelTransfer.Enabled=false;
     v.Status.Text="Abbruch angefordert · laufender Block wird abgeschlossen.";
     status.AppendText(Environment.NewLine+v.Status.Text);
    };
    dialog.FormClosing+=(s,e)=>{if(running){e.Cancel=true;dialog.Hide();v.Status.Text="iPhone-Übertragung läuft im Hintergrund …";}};dialog.FormClosed+=(s,e)=>{
     progressTimer.Dispose();iphoneDialog=null;
     if((attempt==0||reportPath!=null)&&Directory.Exists(root))try{Directory.Delete(root,true);}catch(IOException){}catch(UnauthorizedAccessException){}
    };
    start.Click+=async(s,e)=>{
     if(running)return;bool albumTrial=dialog.AlbumCoverTrial.Checked&&dialog.AlbumCovers.Checked;string ffmpeg=p.FfmpegExecutable;var selected=jobs.Where(j=>j.Command=="--mp3"?dialog.Files.Checked:j.Command=="--batch"?dialog.Favorites.Checked:j.AlbumCover?dialog.AlbumCovers.Checked:dialog.Covers.Checked).ToList();if(selected.Count==0)return;
     if(dialog.Files.Checked){
      var grouped=new List<IphoneTransferJob>();var requests=new List<FavoriteTransferItem>();foreach(var audio in selected.Where(j=>j.Command=="--mp3")){
       FavoriteTransferItem request;using(var f=File.OpenRead(audio.Input))request=(FavoriteTransferItem)new DataContractJsonSerializer(typeof(FavoriteTransferItem)).ReadObject(f);
       var favorite=dialog.Favorites.Checked?items.FirstOrDefault(x=>String.Equals(x.Source,request.Source,StringComparison.OrdinalIgnoreCase)):null;
       request.ApplyFavorite=favorite!=null;if(favorite!=null)request.Favorite=favorite.Favorite;
       foreach(var cover in jobs.Where(j=>j.Command=="--cover"&&!j.AlbumCover)){IphoneCoverRequest picture;using(var f=File.OpenRead(cover.Input))picture=(IphoneCoverRequest)new DataContractJsonSerializer(typeof(IphoneCoverRequest)).ReadObject(f);if(String.Equals(picture.Track.Source,request.Source,StringComparison.OrdinalIgnoreCase)){request.JpegPath=picture.JpegPath;request.Sha256=picture.Sha256;break;}}
       using(var f=File.Create(audio.Input))new DataContractJsonSerializer(typeof(FavoriteTransferItem)).WriteObject(f,request);
       requests.Add(request);
      }
      for(int offset=0;offset<requests.Count;offset+=IphoneMp3BlockSize){
       var block=requests.GetRange(offset,Math.Min(IphoneMp3BlockSize,requests.Count-offset));
       string folder=Path.Combine(root,"MP3-Serie-"+(grouped.Count+1).ToString("D3"));
       Directory.CreateDirectory(folder);string input=Path.Combine(folder,"Auftrag.json");
       using(var f=File.Create(input))new DataContractJsonSerializer(typeof(List<FavoriteTransferItem>)).WriteObject(f,block);
       grouped.Add(new IphoneTransferJob{Root=folder,Input=input,Command="--mp3-batch",Label="MP3-Titel "+(offset+1)+"–"+(offset+block.Count)+" / "+requests.Count});
      }
      selected=grouped.Concat(selected.Where(j=>j.AlbumCover)).ToList();
     }
     attempt++;reportPath=null;reportOpen.Enabled=false;dialog.TransferProgress.Value=0;
     totalSteps=selected.Count;dialog.TransferCount.Text="Übernahme wird vorbereitet …";running=true;cancelRequested=false;dialog.CancelTransfer.Enabled=true;bool success=false;int verified=0;start.Enabled=close.Enabled=dialog.Files.Enabled=dialog.Favorites.Enabled=dialog.Covers.Enabled=dialog.AlbumCovers.Enabled=dialog.AlbumCoverTrial.Enabled=dialog.ChooseCover.Enabled=false;iphoneSending=true;transferWatch.Restart();progressTimer.Start();
     try{
      await IphoneTransferSequence.RunAsync(selected,async job=>{
       activeStep=verified+1;activeRoot=Path.Combine(job.Root,"Versuch-"+attempt.ToString("D3"));
       Directory.CreateDirectory(activeRoot);
       activeLabel=(verified+1)+" / "+selected.Count+" · "+job.Label;status.Text=activeLabel;
       string input=job.Input,command=job.Command;
       if(albumTrial&&job.AlbumCover){
        string audio=Path.Combine(activeRoot,"Albumcover-Test.mp3");
        await Task.Run(()=>Ffmpeg.Run(ffmpeg,"-hide_banner -loglevel error -nostdin -f lavfi -i anullsrc=r=44100:cl=stereo -t 1 -c:a libmp3lame -b:a 128k "+Ffmpeg.Quote(audio),()=>{},out _));
        if(cancelRequested)throw new OperationCanceledException();
        var serializer=new DataContractJsonSerializer(typeof(IphoneCoverRequest));
        IphoneCoverRequest request;
        using(var file=File.OpenRead(input))request=(IphoneCoverRequest)serializer.ReadObject(file);
        request.UseTemporaryTrack=true;input=Path.Combine(activeRoot,"Testauftrag.json");
        using(var file=File.Create(input))serializer.WriteObject(file,request);
        command="--album-cover-test";
       }
       return await iphoneWorker.RunAsync(new IphoneTransferJob{Root=activeRoot,Input=input,Command=command,Label=job.Label,AlbumCover=job.AlbumCover});
      },(job,result)=>{if((job.Command=="--batch"||job.Command=="--mp3"||job.Command=="--mp3-batch")&&result.Items!=null)foreach(var entry in result.Items){var current=favoriteChoices.Get(entry.Source);if(!current.HasValue||current.Value==entry.Favorite)favoriteChoices.Set(entry.Source,entry.Favorite);}verified++;},()=>cancelRequested);
      success=true;v.Status.Text="An iPhone gesendet · alle ausgewählten Dateien, Favoriten und Cover überprüft.";v.Songs.Invalidate();
     }catch(OperationCanceledException) when(cancelRequested){
      v.Status.Text="Übertragung abgebrochen · "+verified+" / "+selected.Count+" Blöcke geprüft.";
      status.Text=v.Status.Text+"\r\nBereits übertragene Dateien bleiben auf dem iPhone.\r\nBericht: "+root;
      if(!dialog.Visible)dialog.Show(v);dialog.Activate();
     }catch(Exception ex){
      if(!albumTrial && verified==selected.Count-1 && selected.Last().AlbumCover && ex.Message.Contains("kein zugehöriger MP3-Titel")){
       status.Text=(verified>0?"Alle übrigen Schritte bestätigt. ":"")+"Albumcover unverändert.\r\n\r\nKein Titel auf dem iPhone trägt dieses Bild. Die Titelcover bleiben erhalten.\r\n\r\nFür einen separaten Versuch nur „Albumcover“ und „Albumcover mit Testtitel prüfen“ wählen und erneut senden. Dabei wird kurz ein Testtitel angelegt.\r\n\r\nBericht: "+root;
       v.Status.Text="Albumcover unverändert · Titelcover bleiben erhalten";
      }else{status.Text=verified+" / "+selected.Count+" Übertragungsschritte bestätigt.\r\n"+ex.Message+"\r\nBericht: "+root;v.Status.Text="iPhone-Übertragung unvollständig: "+ex.Message;}if(!dialog.Visible)dialog.Show(v);dialog.Activate();}
     finally{
      dialog.CancelTransfer.Enabled=false;progressTimer.Stop();transferWatch.Stop();activeRoot=null;
      dialog.TransferCount.Text=verified+" / "+selected.Count+" Schritte bestätigt";
      try{
       reportPath=await Task.Run(()=>IphoneReportArchive.Complete(root,!success));
       if(!success&&!dialog.IsDisposed)status.Text=status.Text.Replace("Bericht: "+root,"Bericht: "+reportPath);
      }catch(Exception archiveError){
       v.Status.Text="Bericht konnte nicht gepackt werden: "+archiveError.Message;
       if(!dialog.IsDisposed)status.AppendText("\r\n"+v.Status.Text);
      }
      running=false;iphoneSending=false;
      if(!dialog.IsDisposed&&!success){
       close.Enabled=true;reportOpen.Enabled=reportPath!=null||Directory.Exists(root);
       updateOptions();
      }
     }
     if(success&&!dialog.IsDisposed)dialog.Close();
    };
    dialog.Show(v);
   }
  }
 }
}
