using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AppleFavorites;
internal static class CoverRunner
{
    public static int Run(string input,string folder,bool allowTemporaryTrack=false)
    {
        Directory.CreateDirectory(folder);var result=new BatchResponse();
        void Log(string s)=>TransferLog.Append(Path.Combine(folder,"Protokoll.txt"),DateTime.Now.ToString("HH:mm:ss")+"  "+s);
        string work=Path.Combine(folder,"Lokale-Kopien");
        try
        {
            var request=JsonSerializer.Deserialize<CoverRequest>(File.ReadAllText(input));
            using var reader=new DeviceReader(Log);reader.Connect();
            string before=reader.Capture(Path.Combine(work,"Vorher"));var plan=CoverPlan.Build(before,request,reader.ReadSavedArtworkDb());
            byte[] ReadOriginal(string path)=>reader.ReadSmall(path,32*1024*1024);
            if(request.VerifyAlbum){
                if(plan.VerifyAlbumArtwork(before,ReadOriginal)){
                    result.Success=result.Completed=true;
                    result.Message="Albumcover auf dem iPhone bereits bytegenau bestätigt.";
                    Log(result.Message);return 0;
                }
                if(!plan.SelectAlbumCoverTrack(before,ReadOriginal)){
                    if(!allowTemporaryTrack||!request.UseTemporaryTrack)
                        throw new IOException("Albumcover nicht geändert: Auf dem iPhone hat kein zugehöriger MP3-Titel bereits genau dieses Bild. Bei diesem USB-Sync leitet Apple Music das Albumcover aus einem Titelbild ab. Alle Titelcover blieben erhalten.");
                    result.Message=AlbumCoverTrial.Run(reader,before,plan,request,folder,work,Log);
                    result.Success=result.Completed=true;
                    Log(result.Message);return 0;
                }
                Log("Albumcover: vorhandenes, identisches Titelbild wird erneut als Albumcover angeboten.");
            }
            Log("Coverziel eindeutig zugeordnet: "+request.Track.Artist+" – "+request.Track.Title+" · neues Cover "+plan.Jpeg.Length+" Bytes.");
            Log("Cover-Cachekennung="+plan.Cache+", Ziel-ID="+plan.Sync+", Album-ID="+plan.AlbumItem);
            string backup=Path.Combine(folder,"Sicherung-Vorher");Directory.CreateDirectory(backup);
            foreach(string name in new[]{"MediaLibrary.sqlitedb","MediaLibrary.sqlitedb-wal"}){string path=Path.Combine(Path.GetDirectoryName(before),name);if(File.Exists(path))File.Copy(path,Path.Combine(backup,name));}
            try{reader.SendFavorite(plan);result.Completed=true;}catch(Exception e){Log("Sitzungsabschluss nicht bestätigt: "+e.Message);}
            string after=reader.Capture(Path.Combine(work,"Nachher"));
            string original=plan.Verify(before,after);var actual=reader.ReadSmall(original,32*1024*1024);
            if(!SHA256.HashData(actual).SequenceEqual(SHA256.HashData(plan.Jpeg)))throw new IOException("Das gespeicherte iPhone-Cover stimmt nicht mit dem bestätigten Bild überein.");
            if(request.VerifyAlbum&&!plan.VerifyAlbumArtwork(after,ReadOriginal))throw new IOException("Das gewählte Bild wurde auf dem iPhone noch nicht als Albumcover zurückgelesen.");
            result.Success=true;result.Message=(request.VerifyAlbum?"Albumcover":"Titelcover")+" auf dem iPhone bytegenau bestätigt. Musikdaten und Favoriten unverändert."+(result.Completed?"":" Sitzungsabschluss nicht bestätigt; Bericht bitte zurückgeben.");
            Log(result.Message);
        }
        catch(Exception e){result.Message="Coverübernahme nicht bestätigt: "+e.Message;Log(result.Message);}
        finally
        {
            try{if(Directory.Exists(work))Directory.Delete(work,true);}catch{}
            TransferResultFile.Write(folder,result);
            File.WriteAllText(Path.Combine(folder,"Bericht.txt"),result.Message,Encoding.UTF8);
            try{Report.Package(folder);}catch(Exception e){Log("Bericht-ZIP konnte nicht erstellt werden: "+e.Message);}
        }
        return result.Success?0:1;
    }
}
