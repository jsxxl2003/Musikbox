using System.Security.Cryptography;
using System.Xml.Linq;

namespace AppleFavorites;

// The receiver derives album artwork from a member. Only this newly created
// member is written or removed. The final album association is read back.
internal sealed class AlbumCoverTrial:TrialPlan
{
    internal const string MediaFileName="Albumcover-Test.mp3";

    internal static string Run(DeviceReader reader,string before,CoverPlan album,CoverRequest request,string folder,string work,Action<string> log)
    {
        string source=Path.Combine(folder,MediaFileName);
        if(!File.Exists(source)||new FileInfo(source).Length>128*1024)
            throw new IOException("Die kurze lokale MP3 für den Albumcover-Test fehlt.");
        string title="Musikbox Albumcover-Test "+Guid.NewGuid().ToString("N");
        string artist,albumArtist,name;
        using(var db=Open(before)){
            using var cmd=db.CreateCommand();
            cmd.CommandText="SELECT a.item_artist,COALESCE(aa.album_artist,''),al.album FROM item i JOIN item_artist a USING(item_artist_pid) JOIN album al USING(album_pid) LEFT JOIN album_artist aa ON aa.album_artist_pid=al.album_artist_pid WHERE i.item_pid=$item AND i.album_pid=$album";
            cmd.Parameters.AddWithValue("$item",album.Item);cmd.Parameters.AddWithValue("$album",album.AlbumItem);
            using(var row=cmd.ExecuteReader()){
                if(!row.Read())throw new IOException("Album für den Testtitel nicht eindeutig.");
                artist=row.GetString(0);albumArtist=row.GetString(1);name=row.GetString(2);
                if(row.Read())throw new IOException("Album für den Testtitel nicht eindeutig.");
            }
            cmd.Parameters.RemoveAt("$item");
            cmd.CommandText="SELECT e.title FROM item i JOIN item_extra e USING(item_pid) WHERE i.album_pid=$album AND e.title LIKE 'Musikbox Albumcover-Test %' LIMIT 1";
            var remaining=cmd.ExecuteScalar() as string;
            if(remaining!=null)throw new IOException("Im Album ist noch ein Testtitel vorhanden: „"+remaining+"“. Es wurde kein weiterer Testtitel angelegt.");
        }
        using(var file=TagLib.File.Create(source)){
            file.Tag.Title=title;file.Tag.Performers=new[]{artist};file.Tag.Album=name;
            file.Tag.AlbumArtists=string.IsNullOrWhiteSpace(albumArtist)?Array.Empty<string>():new[]{albumArtist};
            file.Save();
        }
        var track=new FavoriteRequest{Source=source,Title=title,Artist=artist,Album=name};
        Mp3Plan audio;
        using(var stream=File.OpenRead(source))audio=Mp3Plan.Build(before,track,stream);
        if(audio.Existing||audio.AlbumId!=album.AlbumItem||audio.Seconds>5||audio.Database!=album.Database)
            throw new IOException("Testtitel lässt sich dem vorhandenen Album nicht eindeutig zuordnen.");
        audio.Cover=CoverPlan.ForNew(before,request,reader.ReadSavedArtworkDb(),audio);
        string backup=Path.Combine(folder,"Sicherung-Vorher");Directory.CreateDirectory(backup);
        foreach(string file in new[]{"MediaLibrary.sqlitedb","MediaLibrary.sqlitedb-wal"}){
            string path=Path.Combine(Path.GetDirectoryName(before),file);
            if(File.Exists(path))File.Copy(path,Path.Combine(backup,file));
        }
        string reference="„"+title+"“ · Sync-ID "+audio.Sync;
        log("Kurzzeitiger Albumcover-Testtitel: "+reference);
        Exception insertFailure=null;
        try{reader.SendFavorite(Mp3BatchPlan.Create(new[]{audio}));}
        catch(Exception ex){insertFailure=ex;log("Testtitel-Sitzung: "+ex.Message);}
        long temporaryItem=0;
        string after;
        bool albumMatched=false;
        try{
            string inserted=reader.Capture(Path.Combine(work,"Vor-Entfernen"));
            var removal=PrepareRemoval(before,inserted,audio);
            if(removal==null)
                throw new IOException("Der Testtitel war auf dem iPhone nicht registriert.",insertFailure);
            temporaryItem=removal.Item;
            try{
                albumMatched=album.VerifyAlbumArtwork(inserted,path=>reader.ReadSmall(path,32*1024*1024));
            }catch(IOException ex){log("Albumcover vor Entfernen: "+ex.Message);}
            log("Entferne ausschließlich den eindeutig identifizierten Testtitel.");
            reader.SendFavorite(removal);
            after=reader.Capture(Path.Combine(work,"Nach-Entfernen"));
            if(PrepareRemoval(before,after,audio)!=null)
                throw new IOException("Der Testtitel ist noch in der iPhone-Mediathek vorhanden.");
        }catch(Exception ex){
            throw new IOException("Testtitel konnte nicht vollständig geprüft und entfernt werden: "+reference+". "+ex.Message,ex);
        }
        VerifyFinal(before,after,album.AlbumItem,temporaryItem);
        if(!album.VerifyAlbumArtwork(after,path=>reader.ReadSmall(path,32*1024*1024)))
            throw new IOException(albumMatched
                ?"Apple Music hat das Albumcover nach Entfernen des Testtitels nicht behalten."
                :"Apple Music hat das gewünschte Albumcover beim Test nicht zugeordnet.");
        return "Albumcover nach Entfernen des Testtitels auf dem iPhone bytegenau bestätigt. Zuordnungen der vorhandenen Titelcover und Favoriten sind erhalten.";
    }

    internal static AlbumCoverTrial PrepareRemoval(string before,string current,Mp3Plan audio)
    {
        using var db=Open(current);using var cmd=db.CreateCommand();
        cmd.CommandText="SELECT s.item_pid,e.title FROM item_store s LEFT JOIN item_extra e USING(item_pid) WHERE s.sync_id=$sync";
        cmd.Parameters.AddWithValue("$sync",audio.Sync);
        long item;
        using(var row=cmd.ExecuteReader()){
            if(!row.Read())return null;
            item=row.GetInt64(0);
            if(row.IsDBNull(1)||row.GetString(1)!=audio.Request.Title||row.Read()||item==0||audio.Existing||audio.Sync<=0)
                throw new IOException("Auf dem iPhone wurde kein eindeutiger eigener Testtitel zum Entfernen gefunden.");
        }
        using(var old=Open(before))using(var check=old.CreateCommand()){
            check.CommandText="SELECT (SELECT COUNT(*) FROM item_store WHERE sync_id=$sync OR item_pid=$item)+(SELECT COUNT(*) FROM item WHERE item_pid=$item)";
            check.Parameters.AddWithValue("$sync",audio.Sync);check.Parameters.AddWithValue("$item",item);
            if(Convert.ToInt64(check.ExecuteScalar())!=0)throw new IOException("Die Kennung gehörte bereits zu einem vorhandenen Titel.");
        }
        var plan=new AlbumCoverTrial{Item=item,Sync=audio.Sync};
        cmd.Parameters.Clear();cmd.CommandText="SELECT db_pid,primary_container_pid FROM db_info";
        using(var row=cmd.ExecuteReader()){
            if(!row.Read())throw new IOException("iPhone-Mediathekkennung fehlt.");
            plan.Database=row.GetInt64(0);plan.Container=row.GetInt64(1);
            if(row.Read()||plan.Database!=audio.Database||plan.Container!=audio.Container)
                throw new IOException("Die Zielmediathek hat sich geändert.");
        }
        cmd.CommandText="SELECT value FROM _MLDatabaseProperties WHERE key='MLSyncClientSyncAnchor'";
        if(!uint.TryParse(Convert.ToString(cmd.ExecuteScalar()),out plan.Anchor)||plan.Anchor==uint.MaxValue)
            throw new IOException("Aktueller Sync-Stand fehlt.");
        cmd.CommandText="SELECT sync_id FROM item_store WHERE sync_id<>0";
        using(var rows=cmd.ExecuteReader())while(rows.Read())plan.KnownAssetIds.Add(rows.GetInt64(0).ToString());
        return plan;
    }

    internal static void VerifyFinal(string before,string after,long album,long temporaryItem)
    {
        using(var db=Open(after))using(var cmd=db.CreateCommand()){
            cmd.CommandText="SELECT COUNT(*) FROM item WHERE item_pid=$item";
            cmd.Parameters.AddWithValue("$item",temporaryItem);
            if(Convert.ToInt64(cmd.ExecuteScalar())!=0)
                throw new IOException("Der Testtitel ist weiterhin in Apple Music registriert.");
        }
        var excluded=new HashSet<long>{temporaryItem};
        foreach(string table in new[]{"item","item_extra","item_store","item_state","item_stats"})
            if(!IncompleteTrackReplacement.Survivors(before,table,excluded).SequenceEqual(IncompleteTrackReplacement.Survivors(after,table,excluded)))
                throw new IOException("Die Nachprüfung hat eine Abweichung bei vorhandenen Titeldaten gefunden: "+table);
        CoverPlan.VerifyOtherArtwork(before,after,album,temporaryItem);
    }

    public override XElement Operations()
    {
        var info=Pl.D(("operation",Pl.S("update_db_info")),("pid",Pl.N(Database)),("db_info",Pl.D(("primary_container_pid",Pl.N(Container)))));
        var delete=Pl.D(("operation",Pl.S("delete_track")),("pid",Pl.N(Sync)));
        return Pl.D(("revision",Pl.N(Anchor+1L)),("timestamp",new XElement("date",DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"))),("operations",new XElement("array",info,delete)));
    }
}
