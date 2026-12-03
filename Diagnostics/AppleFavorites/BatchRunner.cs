using System.Text;
using System.Text.Json;
using System.Xml.Linq;

namespace AppleFavorites;
internal sealed class FavoriteRequest
{
    public string Source {get;set;}
    public string Artist {get;set;}
    public string Title {get;set;}
    public string Album {get;set;}
    public double Duration {get;set;}
    public bool Favorite {get;set;}
    public bool ApplyFavorite {get;set;}
    public string JpegPath {get;set;}
    public string Sha256 {get;set;}
}
internal sealed class FavoriteResult
{
    public string Source {get;set;}
    public bool Favorite {get;set;}
    public bool Verified {get;set;}
}
internal sealed class BatchResponse
{
    public bool Cancelled {get;set;}
    public int TotalTitles {get;set;}
    public int AudioCompleted {get;set;}
    public int TotalCovers {get;set;}
    public int CoversCompleted {get;set;}
    public bool Success {get;set;}
    public bool Completed {get;set;}
    public string Message {get;set;}
    public List<FavoriteResult> Items {get;set;}=new();
}
internal sealed class BatchPlan:TrialPlan
{
    internal sealed class Target {public long Item,Sync;public int Desired,Before;public FavoriteRequest Request;}
    public List<Target> Targets=new();
    public List<Target> Changes=>Targets.Where(t=>t.Before!=t.Desired).ToList();
    static string Normal(string s)=>(s??"").Trim().Normalize(NormalizationForm.FormC);
    static bool Same(string a,string b)=>String.Equals(Normal(a),Normal(b),StringComparison.OrdinalIgnoreCase);
    public static BatchPlan Build(string path,List<FavoriteRequest> requests)
    {
        if(requests==null||requests.Count==0||requests.Count>499||requests.Any(x=>x==null||String.IsNullOrWhiteSpace(x.Source)||String.IsNullOrWhiteSpace(x.Title))||requests.Select(x=>x.Source).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=requests.Count)throw new IOException("Bitte 1 bis 499 eindeutig gewählte Titel mit gesetztem Favoritenwunsch übergeben.");
        using var db=Open(path);using var cmd=db.CreateCommand();
        cmd.CommandText="SELECT i.item_pid,s.sync_id,e.title,a.item_artist,COALESCE(al.album,''),e.total_time_ms,st.liked_state FROM item i JOIN item_extra e USING(item_pid) JOIN item_store s USING(item_pid) JOIN item_stats st USING(item_pid) LEFT JOIN item_artist a USING(item_artist_pid) LEFT JOIN album al USING(album_pid)";
        var phone=new List<(long Item,long Sync,string Title,string Artist,string Album,double Duration,int State)>();
        using(var r=cmd.ExecuteReader())while(r.Read())phone.Add((r.GetInt64(0),r.GetInt64(1),r.GetString(2),r.IsDBNull(3)?"":r.GetString(3),r.GetString(4),r.GetDouble(5)/1000,r.GetInt32(6)));
        var plan=new BatchPlan();foreach(var track in phone.Where(x=>x.Sync!=0))plan.KnownAssetIds.Add(track.Sync.ToString());
        foreach(var request in requests)
        {
            var matches=phone.Where(x=>Same(x.Title,request.Title)&&Same(x.Artist,request.Artist)&&(String.IsNullOrWhiteSpace(request.Album)||Same(x.Album,request.Album))&&(request.Duration<=0||x.Duration<=0||Math.Abs(x.Duration-request.Duration)<=3)).ToList();
            if(matches.Count!=1||matches[0].Sync==0)throw new IOException("Auf dem iPhone nicht eindeutig zugeordnet: "+request.Artist+" – "+request.Title+". Bitte zuerst mit CopyTrans übertragen und bei Dubletten die Metadaten prüfen.");
            var match=matches[0];if(plan.Targets.Any(t=>t.Item==match.Item))throw new IOException("Mehrere lokale Dateien würden denselben iPhone-Titel ändern: "+request.Title);
            plan.Targets.Add(new Target{Item=match.Item,Sync=match.Sync,Before=match.State,Desired=request.Favorite?2:1,Request=request});
        }
        cmd.CommandText="SELECT db_pid,primary_container_pid FROM db_info";using(var r=cmd.ExecuteReader()){if(!r.Read())throw new IOException("Bibliothekskennung fehlt.");plan.Database=r.GetInt64(0);plan.Container=r.GetInt64(1);if(r.Read()||plan.Database==0||plan.Container==0)throw new IOException("Bibliothekskennung nicht eindeutig.");}
        cmd.CommandText="SELECT value FROM _MLDatabaseProperties WHERE key='MLSyncClientSyncAnchor'";
        if(!uint.TryParse(Convert.ToString(cmd.ExecuteScalar()),out plan.Anchor)||plan.Anchor==uint.MaxValue)throw new IOException("Aktueller Sync-Stand fehlt.");
        return plan;
    }
    public override XElement Operations()
    {
        if(Changes.Count==0)throw new IOException("Keine Änderung zu übertragen.");
        var operations=new List<XElement>{Pl.D(("operation",Pl.S("update_db_info")),("pid",Pl.N(Database)),("db_info",Pl.D(("primary_container_pid",Pl.N(Container)))))};
        foreach(var t in Changes)
        {
            var stats=Pl.D(("liked_state",Pl.N(t.Desired)),("liked_state_changed",Pl.N(1)),("liked_state_changed_date",new XElement("date",DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"))));
            operations.Add(Pl.D(("operation",Pl.S("update_track")),("pid",Pl.N(t.Sync)),("item",Pl.D()),("item_stats",stats)));
        }

        return Pl.D(("revision",Pl.N(Anchor+1L)),("timestamp",new XElement("date",DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"))),("operations",new XElement("array",operations)));
    }
    public override string Verify(string before,string after)
    {
        var ids=new HashSet<long>(Changes.Select(t=>t.Item));
        if(!Fingerprint(before,ids).SequenceEqual(Fingerprint(after,ids)))throw new IOException("Zusätzliche Musikdatenänderungen erkannt. Bitte Bericht prüfen; keine automatische Wiederholung.");
        using var db=Open(after);using var cmd=db.CreateCommand();cmd.CommandText="SELECT s.item_pid,s.liked_state,st.liked_state FROM item_stats s JOIN item_state st USING(item_pid)";
        var states=new Dictionary<long,(int,int)>();using(var r=cmd.ExecuteReader())while(r.Read())states.Add(r.GetInt64(0),(r.GetInt32(1),r.GetInt32(2)));
        foreach(var t in Targets)if(!states.TryGetValue(t.Item,out var v)||v.Item1!=t.Desired||v.Item2!=t.Desired)throw new IOException("Favoritenstatus nicht bestätigt: "+t.Request.Artist+" – "+t.Request.Title);
        return Targets.Count+" Favoritenzustände vom iPhone bestätigt.";
    }
}
internal static class BatchRunner
{
    public static int Run(string input,string folder)
    {
        Directory.CreateDirectory(folder);var result=new BatchResponse();
        void Log(string s)=>TransferLog.Append(Path.Combine(folder,"Protokoll.txt"),DateTime.Now.ToString("HH:mm:ss")+"  "+s);
        string work=Path.Combine(folder,"Lokale-Kopien");
        try
        {
            var requests=JsonSerializer.Deserialize<List<FavoriteRequest>>(File.ReadAllText(input));
            using var reader=new DeviceReader(Log);reader.Connect();string before=reader.Capture(Path.Combine(work,"Vorher"));
            var plan=BatchPlan.Build(before,requests);Log(plan.Targets.Count+" Titel eindeutig zugeordnet; "+plan.Changes.Count+" Änderungen.");
            if(plan.Changes.Count>0)
            {
                string backup=Path.Combine(folder,"Sicherung-Vorher");Directory.CreateDirectory(backup);
                foreach(string name in new[]{"MediaLibrary.sqlitedb","MediaLibrary.sqlitedb-wal"}){string path=Path.Combine(Path.GetDirectoryName(before),name);if(File.Exists(path))File.Copy(path,Path.Combine(backup,name));}
                try{reader.SendFavorite(plan);result.Completed=true;}catch(Exception e){Log("Sync-Abschluss nicht bestätigt: "+e.Message);result.Message=e.Message;}
                string after=reader.Capture(Path.Combine(work,"Nachher"));string verified=plan.Verify(before,after);Log(verified);
            }
            else {result.Completed=true;Log("Alle gewünschten Zustände sind bereits auf dem iPhone vorhanden.");}
            result.Success=true;result.Items=plan.Targets.Select(t=>new FavoriteResult{Source=t.Request.Source,Favorite=t.Request.Favorite,Verified=true}).ToList();
            result.Message=result.Items.Count+" Favoritenzustände auf dem iPhone bestätigt."+(result.Completed?"":" Der Sitzungsabschluss wurde nicht bestätigt; Einzelheiten im Bericht.");
        }
        catch(Exception e){result.Message=e.Message;Log("Keine vollständige Übernahme bestätigt: "+e.Message);}
        finally
        {
            try{if(Directory.Exists(work))Directory.Delete(work,true);}catch{}
            TransferResultFile.Write(folder,result);
            File.WriteAllText(Path.Combine(folder,"Bericht.txt"),result.Message,Encoding.UTF8);
        }
        return result.Success?0:1;
    }
}
