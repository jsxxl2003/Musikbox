using System.Security.Cryptography;using System.Text;using System.Text.Json;
namespace AppleFavorites;
internal static class Mp3BatchRunner {
 internal static int Run(string input,string folder){
  Directory.CreateDirectory(folder);var result=new BatchResponse();string work=Path.Combine(folder,"Lokale-Kopien");void Log(string text)=>TransferLog.Append(Path.Combine(folder,"Protokoll.txt"),DateTime.Now.ToString("HH:mm:ss")+"  "+text);
  try{
   var requests=JsonSerializer.Deserialize<List<FavoriteRequest>>(File.ReadAllText(input));if(requests==null||requests.Count<1||requests.Count>499||requests.Select(x=>Path.GetFullPath(x.Source)).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=requests.Count)throw new IOException("Bitte eindeutige MP3-Dateien wählen.");
   using var reader=new DeviceReader(Log);reader.Connect();string before=reader.Capture(Path.Combine(work,"Vorher"));string backup=Path.Combine(folder,"Sicherung-Vorher");Directory.CreateDirectory(backup);foreach(string name in new[]{"MediaLibrary.sqlitedb","MediaLibrary.sqlitedb-wal"}){string path=Path.Combine(Path.GetDirectoryName(before),name);if(File.Exists(path))File.Copy(path,Path.Combine(backup,name));}
   var fresh=new List<Mp3Plan>();var existingFavorites=new List<FavoriteRequest>();var artists=new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);var albums=new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);string registered=before;
   foreach(var request in requests){Log("Vorbereiten "+(fresh.Count+existingFavorites.Count+1)+" / "+requests.Count+" · "+request.Artist+" – "+request.Title);using var source=File.OpenRead(request.Source);var plan=Mp3Plan.Build(before,request,source);if(plan.Existing){Log("MP3 bereits vorhanden; fehlende Titelcover können trotzdem zugeordnet werden.");if(request.ApplyFavorite)existingFavorites.Add(request);continue;}
    string artist=request.Artist.Trim().Normalize();if(artists.TryGetValue(artist,out long artistId))plan.ArtistId=artistId;else artists[artist]=plan.ArtistId;string album=request.Album.Trim().Normalize()+"\0"+(string.IsNullOrWhiteSpace(plan.Tags.FirstAlbumArtist)?request.Artist:plan.Tags.FirstAlbumArtist).Trim().Normalize();if(albums.TryGetValue(album,out long albumId))plan.AlbumId=albumId;else albums[album]=plan.AlbumId;

    fresh.Add(plan);
   }
   result.Completed=true;
   if(fresh.Count>0){var batch=Mp3BatchPlan.Create(fresh);Log(fresh.Count+" neue Titel in einer Sitzung; gemeinsame Datenbankprüfung erst nach der Serie.");result.Completed=false;try{reader.SendFavorite(batch);result.Completed=true;}catch(Exception ex){Log("Sitzungsabschluss nicht bestätigt: "+ex.Message);}
    string after=reader.Capture(Path.Combine(work,"Nachher"));registered=after;for(int i=0;i<fresh.Count;i++){var plan=fresh[i];Log("Gemeinsam prüfen · Titel "+(i+1)+" / "+fresh.Count+" · "+plan.Request.Title);if(!plan.Sent)throw new IOException("MP3 wurde nicht angefordert: "+plan.Request.Title);plan.VerifyInstalled(before,after,i>0,requests.Any(r=>!string.IsNullOrEmpty(r.JpegPath)));if(!reader.ReadAudioHash("/"+plan.Destination,plan.Size).SequenceEqual(plan.Hash))throw new IOException("MP3 nicht bytegenau bestätigt: "+plan.Request.Title);
     if(plan.Request.ApplyFavorite){using var db=TrialPlan.Open(after);using var cmd=db.CreateCommand();cmd.CommandText="SELECT st.liked_state FROM item_stats st JOIN item_store s USING(item_pid) WHERE s.sync_id=$id";cmd.Parameters.AddWithValue("$id",plan.Sync);if(Convert.ToInt32(cmd.ExecuteScalar())!=(plan.Request.Favorite?2:1))throw new IOException("Favoritenstatus nicht bestätigt: "+plan.Request.Title);result.Items.Add(new FavoriteResult{Source=plan.Request.Source,Favorite=plan.Request.Favorite,Verified=true});}

    }
   }
   if(!result.Completed)throw new IOException("MP3-Sitzung nicht vollständig abgeschlossen; Coverzuordnung noch nicht gestartet.");
   registered=CoverBatchTransfer.Apply(reader,registered,requests,work,Log);
   if(existingFavorites.Count>0){string sub=Path.Combine(folder,"Vorhandene-Favoriten");Directory.CreateDirectory(sub);string job=Path.Combine(sub,"Auftrag.json");File.WriteAllText(job,JsonSerializer.Serialize(existingFavorites));if(BatchRunner.Run(job,sub)!=0)throw new IOException("Favoriten vorhandener Titel nicht bestätigt; siehe Unterbericht.");var response=JsonSerializer.Deserialize<BatchResponse>(File.ReadAllText(Path.Combine(sub,"Ergebnis.json")));if(!response.Success||!response.Completed||response.Items.Any(x=>!x.Verified))throw new IOException("Favoritenauftrag unvollständig bestätigt.");result.Items.AddRange(response.Items);}
   result.Success=true;result.Message=fresh.Count+" neue MP3-Titel gemeinsam übertragen und geprüft; "+(requests.Count-fresh.Count)+" vorhandene MP3s übersprungen.";Log(result.Message);
  }catch(Exception ex){result.Success=false;result.Message="MP3-Serie nicht vollständig bestätigt: "+ex.Message;Log(result.Message);}
  finally{try{if(result.Success&&Directory.Exists(work))Directory.Delete(work,true);}catch{}TransferResultFile.Write(folder,result);File.WriteAllText(Path.Combine(folder,"Bericht.txt"),result.Message,Encoding.UTF8);try{Report.Package(folder);}catch{}}
  return result.Success?0:1;
 }
}
