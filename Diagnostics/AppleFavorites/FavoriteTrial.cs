using Microsoft.Data.Sqlite;
using System.Text.Json;
using System.Xml.Linq;

namespace AppleFavorites;
internal class TrialPlan
{
    public long Item, Sync, Database, Container;
    public uint Anchor;
    public int Before, Desired;
    public long RecentRows;
    public HashSet<string> KnownAssetIds = new();
    public HashSet<string> ChangedAssetIds => new HashSet<string>(new[]{Sync.ToString()},StringComparer.Ordinal);
    public static TrialPlan Read(string path, int desired, bool allowRecentReset=false)
    {
        if(desired!=1 && desired!=2)throw new IOException("Teststatus unzulässig.");
        using var db=Open(path);
        using var cmd=db.CreateCommand();
        cmd.CommandText="SELECT count(*) FROM item_stats WHERE play_count_recent<>0 OR skip_count_recent<>0";
        long recent=Convert.ToInt64(cmd.ExecuteScalar());
        if(recent!=0 && !allowRecentReset) throw new IOException("Noch nicht synchronisierte Wiedergabe-/Überspringzähler vorhanden. Der Test wurde vor dem Sync gestoppt, damit diese erhalten bleiben.");
        cmd.CommandText="SELECT i.item_pid,s.sync_id,st.liked_state FROM item i JOIN item_extra e USING(item_pid) JOIN item_artist a USING(item_artist_pid) JOIN item_store s USING(item_pid) JOIN item_stats st USING(item_pid) WHERE e.title='Wildfire Heart' AND a.item_artist='Amber Phoenix'";
        var p=new TrialPlan{Desired=desired,RecentRows=recent};
        using(var r=cmd.ExecuteReader())
        {
            if(!r.Read())throw new IOException("Testtitel Amber Phoenix – Wildfire Heart nicht gefunden.");
            p.Item=r.GetInt64(0);p.Sync=r.GetInt64(1);p.Before=r.GetInt32(2);
            if(r.Read()||p.Sync==0||p.Before<0||p.Before>2)throw new IOException("Testtitel oder Synchronisationskennung nicht eindeutig.");
        }
        cmd.CommandText="SELECT db_pid,primary_container_pid FROM db_info";
        using(var r=cmd.ExecuteReader())
        { if(!r.Read())throw new IOException("Bibliothekskennung fehlt.");p.Database=r.GetInt64(0);p.Container=r.GetInt64(1);if(r.Read()||p.Database==0||p.Container==0)throw new IOException("Bibliothekskennung nicht eindeutig."); }
        cmd.CommandText="SELECT value FROM _MLDatabaseProperties WHERE key='MLSyncClientSyncAnchor'";
        if(!uint.TryParse(Convert.ToString(cmd.ExecuteScalar()),out p.Anchor)||p.Anchor==uint.MaxValue)throw new IOException("Aktueller Sync-Stand fehlt.");
        cmd.CommandText="SELECT sync_id FROM item_store WHERE sync_id<>0";using(var r=cmd.ExecuteReader())while(r.Read())p.KnownAssetIds.Add(r.GetInt64(0).ToString());
        return p;
    }
    internal static SqliteConnection Open(string path)
    {var db=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=path,Mode=SqliteOpenMode.ReadWrite,Pooling=false}.ToString());db.Open();return db;}
    public virtual XElement Operations()
    {
        var dbInfo = Pl.D(("operation",Pl.S("update_db_info")), ("pid",Pl.N(Database)), ("db_info",Pl.D(("primary_container_pid",Pl.N(Container)))));
        var stats = Pl.D(("liked_state",Pl.N(Desired)), ("liked_state_changed",Pl.N(1)), ("liked_state_changed_date",new XElement("date",DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"))));
        var track = Pl.D(("operation",Pl.S("update_track")), ("pid",Pl.N(Sync)), ("item",Pl.D()), ("item_stats",stats));
        return Pl.D(("revision",Pl.N(Anchor+1L)), ("timestamp",new XElement("date",DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"))), ("operations",new XElement("array",dbInfo,track)));
    }
    public static string[] Fingerprint(string path,long target) => Fingerprint(path,new HashSet<long>{target});
    public static string[] Fingerprint(string path,HashSet<long> targets,HashSet<string> ignoredTables=null,HashSet<long> reusedOrphans=null)
    {
        using var db=Open(path);var tables=new List<string>();
        using(var cmd=db.CreateCommand()){cmd.CommandText="SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' ORDER BY name";using var r=cmd.ExecuteReader();while(r.Read())tables.Add(r.GetString(0));}
        var result=new List<string>();
        foreach(var table in tables)
        {
            if(table=="entity_revision"||(ignoredTables!=null&&ignoredTables.Contains(table)))continue;
            using var cmd=db.CreateCommand();cmd.CommandText="SELECT * FROM \""+table.Replace("\"","\"\"")+"\"";using var r=cmd.ExecuteReader();
            while(r.Read())
            {
                var row=new SortedDictionary<string,string>();for(int i=0;i<r.FieldCount;i++)row[r.GetName(i)]=r.IsDBNull(i)?"NULL":r.GetValue(i) is byte[] b?"B:"+Convert.ToBase64String(b):r.GetFieldType(i).Name+":"+Convert.ToString(r.GetValue(i),System.Globalization.CultureInfo.InvariantCulture);
                if(table=="_MLDatabaseProperties" && new[]{"MLSyncClientSyncAnchor","MLSyncClientLastSyncedRevision","MLArtistHeroImageImportDatabaseRevision","MLSyncClientGenerationID"}.Any(k=>row.GetValueOrDefault("key")=="String:"+k))continue;
                if(reusedOrphans!=null&&(table=="item_extra"||table=="item_state")&&row.TryGetValue("item_pid",out var orphan)&&orphan.StartsWith("Int64:")&&long.TryParse(orphan.Substring(6),out long orphanId)&&reusedOrphans.Contains(orphanId))continue;
                if(table=="item_stats"){row.Remove("play_count_recent");row.Remove("skip_count_recent");}
                if(row.TryGetValue("item_pid",out var pidText) && pidText.StartsWith("Int64:") && long.TryParse(pidText.Substring(6),out var parsedId) && targets.Contains(parsedId))
                {
                    if(table=="item_stats")foreach(var k in new[]{"liked_state","liked_state_changed","liked_state_changed_date"})row.Remove(k);
                    if(table=="item_state")row.Remove("liked_state");
                }
                result.Add(table+":"+JsonSerializer.Serialize(row));
            }
        }
        result.Sort(StringComparer.Ordinal);return result.ToArray();
    }
    static Dictionary<long,(long Plays,long Skips)> Recent(string path)
    {
        using var db=Open(path);using var cmd=db.CreateCommand();cmd.CommandText="SELECT item_pid,play_count_recent,skip_count_recent FROM item_stats";using var r=cmd.ExecuteReader();var result=new Dictionary<long,(long,long)>();while(r.Read())result.Add(r.GetInt64(0),(r.GetInt64(1),r.GetInt64(2)));return result;
    }
    public virtual string Verify(string before,string after)
    {
        var oldRecent=Recent(before);var newRecent=Recent(after);
        bool same=oldRecent.Count==newRecent.Count && oldRecent.All(p=>newRecent.TryGetValue(p.Key,out var v)&&v==p.Value);
        bool reset=oldRecent.Count==newRecent.Count && oldRecent.Keys.All(newRecent.ContainsKey) && newRecent.Values.All(v=>v.Plays==0&&v.Skips==0);
        if(!same&&!reset)throw new IOException("Nachkontrolle: unerwartete teilweise Änderung der kurzfristigen PC-Sync-Zähler. Kein weiterer automatischer Versuch.");
        if(!Fingerprint(before,Item).SequenceEqual(Fingerprint(after,Item)))throw new IOException("Nachkontrolle: zusätzliche Datenbankänderungen erkannt. Kein weiterer automatischer Schreibversuch. Vorher-/Nachher-Sicherung bleibt lokal erhalten.");
        using var db=Open(after);using var cmd=db.CreateCommand();cmd.CommandText="SELECT s.liked_state,st.liked_state FROM item_stats s JOIN item_state st USING(item_pid) WHERE s.item_pid=$p";cmd.Parameters.AddWithValue("$p",Item);using var r=cmd.ExecuteReader();
        if(!r.Read())throw new IOException("Testtitel bei Nachkontrolle nicht gefunden.");
        int a=r.GetInt32(0),b=r.GetInt32(1);
        return a==Desired && b==Desired ? "BESTÄTIGT ZURÜCKGELESEN: Wildfire Heart – Amber Phoenix hat jetzt Status "+Desired+". Bitte zusätzlich die Sternanzeige in Apple Music nach erneutem Öffnen prüfen." : "NICHT ÜBERNOMMEN: Synchronisationsdienst hat den Test beendet, aber der zurückgelesene Favoritenstatus ist "+a+"/"+b+" statt "+Desired+". Kein weiterer automatischer Versuch.";
    }
}
