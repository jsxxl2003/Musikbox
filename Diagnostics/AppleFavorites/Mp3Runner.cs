using System.Security.Cryptography;using System.Text;using System.Text.Json;
namespace AppleFavorites;
internal static class Mp3Runner {
 static bool Confirmed(string folder){var response=JsonSerializer.Deserialize<BatchResponse>(File.ReadAllText(Path.Combine(folder,"Ergebnis.json")));return response!=null&&response.Success&&response.Completed&&response.Items.All(x=>x.Verified);}
 internal static int Run(string input,string folder){
  Directory.CreateDirectory(folder);var result=new BatchResponse();void Log(string text)=>TransferLog.Append(Path.Combine(folder,"Protokoll.txt"),DateTime.Now.ToString("HH:mm:ss")+"  "+text);string work=Path.Combine(folder,"Lokale-Kopien");
  try{
   var request=JsonSerializer.Deserialize<FavoriteRequest>(File.ReadAllText(input));using var source=new FileStream(request.Source,FileMode.Open,FileAccess.Read,FileShare.Read);
   using var reader=new DeviceReader(Log);reader.Connect();string before=reader.Capture(Path.Combine(work,"Vorher"));var plan=Mp3Plan.Build(before,request,source);
   if(plan.Existing){result.Completed=result.Success=true;result.Message=plan.VerifyInstalled(before,before);Log(result.Message);
    // Existing tracks retain the proven update paths, without importing duplicates.
    if(request.ApplyFavorite){string sub=Path.Combine(folder,"Favorit");Directory.CreateDirectory(sub);string job=Path.Combine(sub,"Auftrag.json");File.WriteAllText(job,JsonSerializer.Serialize(new[]{request}));if(BatchRunner.Run(job,sub)!=0||!Confirmed(sub))throw new IOException("Favoritenaktualisierung nicht vollständig bestätigt; siehe Favorit-Bericht.");result.Items.Add(new FavoriteResult{Source=request.Source,Favorite=request.Favorite,Verified=true});}
    if(!string.IsNullOrEmpty(request.JpegPath)){string sub=Path.Combine(folder,"Cover");Directory.CreateDirectory(sub);string job=Path.Combine(sub,"Auftrag.json");File.WriteAllText(job,JsonSerializer.Serialize(new CoverRequest{Track=request,JpegPath=request.JpegPath,Sha256=request.Sha256}));if(CoverRunner.Run(job,sub)!=0||!Confirmed(sub))throw new IOException("Coveraktualisierung nicht vollständig bestätigt; siehe Cover-Bericht.");}
   }
   else{
    string backup=Path.Combine(folder,"Sicherung-Vorher");Directory.CreateDirectory(backup);foreach(string name in new[]{"MediaLibrary.sqlitedb","MediaLibrary.sqlitedb-wal"}){string path=Path.Combine(Path.GetDirectoryName(before),name);if(File.Exists(path))File.Copy(path,Path.Combine(backup,name));}
    if(!string.IsNullOrEmpty(request.JpegPath))plan.Cover=CoverPlan.ForNew(before,new CoverRequest{Track=request,JpegPath=request.JpegPath,Sha256=request.Sha256},reader.ReadSavedArtworkDb(),plan);
    Log("Gebündelter Import: MP3"+(request.ApplyFavorite?" + Favoritenstatus":"")+(plan.Cover!=null?" + Cover":""));
    Log("Neue MP3: "+request.Artist+" – "+request.Title+" · "+plan.Size+" Bytes. Vorhandene Titel bleiben erhalten.");
    try{reader.SendFavorite(plan);result.Completed=true;}catch(Exception e){Log("Sitzungsabschluss nicht bestätigt: "+e.Message);}
    string after=reader.Capture(Path.Combine(work,"Nachher"));result.Message=plan.VerifyInstalled(before,after);if(!reader.ReadAudioHash("/"+plan.Destination,plan.Size).SequenceEqual(plan.Hash))throw new IOException("Gespeicherte MP3 stimmt nicht bytegenau mit der Quelle überein.");if(request.ApplyFavorite){using var db=TrialPlan.Open(after);using var cmd=db.CreateCommand();cmd.CommandText="SELECT st.liked_state FROM item_stats st JOIN item_store s USING(item_pid) WHERE s.sync_id=$id";cmd.Parameters.AddWithValue("$id",plan.Sync);if(Convert.ToInt32(cmd.ExecuteScalar())!=(request.Favorite?2:1))throw new IOException("Favoritenstatus des neuen Titels nicht bestätigt.");result.Items.Add(new FavoriteResult{Source=request.Source,Favorite=request.Favorite,Verified=true});}
    if(plan.Cover!=null){if(!plan.Cover.ImageSent)throw new IOException("iPhone hat das gebündelte Cover nicht angefordert.");string remote=plan.Cover.Verify(before,after);if(!SHA256.HashData(reader.ReadSmall(remote,32*1024*1024)).SequenceEqual(SHA256.HashData(plan.Cover.Jpeg)))throw new IOException("Gebündeltes Cover nicht bytegenau bestätigt.");}
    result.Success=true;result.Message+=" Audiodatei bytegenau zurückgelesen.";Log(result.Message);
   }
  }catch(Exception e){result.Success=false;result.Message="MP3-Übernahme nicht bestätigt: "+e.Message;Log(result.Message);}
  finally{try{if(Directory.Exists(work))Directory.Delete(work,true);}catch{}TransferResultFile.Write(folder,result);File.WriteAllText(Path.Combine(folder,"Bericht.txt"),result.Message,Encoding.UTF8);try{Report.Package(folder);}catch{}}
  return result.Success?0:1;
 }
}
