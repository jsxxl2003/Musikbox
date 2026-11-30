using System.Security.Cryptography;using System.Text;using System.Text.Json;
namespace AppleFavorites;
internal static class Mp3Runner {
 internal static int Run(string input,string folder){
  Directory.CreateDirectory(folder);var result=new BatchResponse();void Log(string text)=>File.AppendAllText(Path.Combine(folder,"Protokoll.txt"),DateTime.Now.ToString("HH:mm:ss")+"  "+text+"\r\n",Encoding.UTF8);string work=Path.Combine(folder,"Lokale-Kopien");
  try{
   var request=JsonSerializer.Deserialize<FavoriteRequest>(File.ReadAllText(input));using var source=new FileStream(request.Source,FileMode.Open,FileAccess.Read,FileShare.Read);
   using var reader=new DeviceReader(Log);reader.Connect();string before=reader.Capture(Path.Combine(work,"Vorher"));var plan=Mp3Plan.Build(before,request,source);
   if(plan.Existing){result.Completed=result.Success=true;result.Message=plan.VerifyInstalled(before,before);Log(result.Message);}
   else{
    string backup=Path.Combine(folder,"Sicherung-Vorher");Directory.CreateDirectory(backup);foreach(string name in new[]{"MediaLibrary.sqlitedb","MediaLibrary.sqlitedb-wal"}){string path=Path.Combine(Path.GetDirectoryName(before),name);if(File.Exists(path))File.Copy(path,Path.Combine(backup,name));}
    Log("Neue MP3: "+request.Artist+" – "+request.Title+" · "+plan.Size+" Bytes. Vorhandene Titel bleiben erhalten.");
    try{reader.SendFavorite(plan);result.Completed=true;}catch(Exception e){Log("Sitzungsabschluss nicht bestätigt: "+e.Message);}
    string after=reader.Capture(Path.Combine(work,"Nachher"));result.Message=plan.VerifyInstalled(before,after);if(!reader.ReadAudioHash("/"+plan.Destination,plan.Size).SequenceEqual(plan.Hash))throw new IOException("Gespeicherte MP3 stimmt nicht bytegenau mit der Quelle überein.");result.Success=true;result.Message+=" Audiodatei bytegenau zurückgelesen.";Log(result.Message);
   }
  }catch(Exception e){result.Success=false;result.Message="MP3-Übernahme nicht bestätigt: "+e.Message;Log(result.Message);}
  finally{try{if(Directory.Exists(work))Directory.Delete(work,true);}catch{}TransferResultFile.Write(folder,result);File.WriteAllText(Path.Combine(folder,"Bericht.txt"),result.Message,Encoding.UTF8);try{Report.Package(folder);}catch{}}
  return result.Success?0:1;
 }
}
