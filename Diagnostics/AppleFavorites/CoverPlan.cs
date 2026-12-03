using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.Data.Sqlite;

namespace AppleFavorites;
internal sealed class CoverRequest
{
    public FavoriteRequest Track {get;set;}
    public string JpegPath {get;set;}
    public string Sha256 {get;set;}
}
internal sealed class CoverPlan:TrialPlan
{
    public long AlbumItem;
    public uint Cache;
    public byte[] Jpeg;
    public bool ImageSent;
    internal bool NewTrack;
    public static CoverPlan Build(string dbPath,CoverRequest request,byte[] saved)
    {
        if(request?.Track==null||!string.Equals(Path.GetExtension(request.Track.Source),".mp3",StringComparison.OrdinalIgnoreCase))throw new IOException("Für diesen ersten Cover-Versuch bitte einen MP3-Titel wählen.");
        var jpeg=File.ReadAllBytes(request.JpegPath);
        if(jpeg.Length<4||jpeg.Length>20*1024*1024||jpeg[0]!=255||jpeg[1]!=216||jpeg[^2]!=255||jpeg[^1]!=217||!string.Equals(Convert.ToHexString(SHA256.HashData(jpeg)),request.Sha256,StringComparison.OrdinalIgnoreCase))throw new IOException("Das bestätigte JPEG wurde verändert oder ist ungültig.");
        var matched=BatchPlan.Build(dbPath,new List<FavoriteRequest>{request.Track});var target=matched.Targets.Single();
        var plan=new CoverPlan{Item=target.Item,Sync=target.Sync,Database=matched.Database,Container=matched.Container,Anchor=matched.Anchor,KnownAssetIds=matched.KnownAssetIds,Jpeg=jpeg};
        using var db=Open(dbPath);using var cmd=db.CreateCommand();
        cmd.CommandText="SELECT i.album_pid,e.location,e.file_size,st.is_placeholder,st.has_non_purgeable_asset FROM item i JOIN item_extra e USING(item_pid) JOIN item_state st USING(item_pid) WHERE i.item_pid=$p";cmd.Parameters.AddWithValue("$p",plan.Item);
        using(var r=cmd.ExecuteReader())
        {
            if(!r.Read()||!r.GetString(1).EndsWith(".mp3",StringComparison.OrdinalIgnoreCase)||r.GetInt64(2)<=0||r.GetInt32(3)!=0||r.GetInt32(4)!=1)throw new IOException("Der zugeordnete iPhone-Titel ist keine verfügbare lokale MP3.");
            plan.AlbumItem=r.GetInt64(0);
        }
        Allocate(plan,cmd,saved);
        return plan;
    }
    internal static CoverPlan ForNew(string path,CoverRequest request,byte[] saved,Mp3Plan audio){
        var jpeg=File.ReadAllBytes(request.JpegPath);if(jpeg.Length<4||jpeg.Length>20*1024*1024||jpeg[0]!=255||jpeg[1]!=216||jpeg[^2]!=255||jpeg[^1]!=217||!string.Equals(Convert.ToHexString(SHA256.HashData(jpeg)),request.Sha256,StringComparison.OrdinalIgnoreCase))throw new IOException("Ungültiges oder geändertes Cover.");
        var plan=new CoverPlan{Item=audio.Item,Sync=audio.Sync,AlbumItem=audio.AlbumId,Database=audio.Database,Container=audio.Container,Anchor=audio.Anchor,KnownAssetIds=audio.KnownAssetIds,Jpeg=jpeg,NewTrack=true};
        using var db=Open(path);using var cmd=db.CreateCommand();Allocate(plan,cmd,saved);return plan;
    }
    static void Allocate(CoverPlan plan,SqliteCommand cmd,byte[] saved){
        var occupied=new HashSet<uint>();
        cmd.CommandText="SELECT artwork_token FROM artwork WHERE artwork_source_type=300 UNION SELECT artwork_token FROM artwork_token WHERE artwork_source_type=300";
        using(var r=cmd.ExecuteReader())while(r.Read())
        {string text=r.GetString(0);if(!uint.TryParse(text,NumberStyles.None,CultureInfo.InvariantCulture,out uint id)||id<100||id.ToString(CultureInfo.InvariantCulture)!=text)throw new IOException("Nicht unterstützte lokale Coverkennung.");occupied.Add(id);}
        uint highest=occupied.Count==0?99:occupied.Max();
        if(saved!=null)highest=Math.Max(highest,ArtworkInventory.Highest(saved));
        if(highest>=int.MaxValue-1)throw new IOException("Kein freier unterstützter Cover-ID-Bereich.");
        // Keep custom IDs far from the low sequential IDs a later PC sync host allocates.
        plan.Cache=Math.Max(highest+1,0x40000000u);
    }
    public override XElement Operations()
    {
        var dbInfo=Pl.D(("operation",Pl.S("update_db_info")),("pid",Pl.N(Database)),("db_info",Pl.D(("primary_container_pid",Pl.N(Container)))));
        var item=Pl.D(("artwork_cache_id",Pl.N(Cache)),("artwork_checksum",Pl.N(Jpeg.LongLength+1)));
        var update=Pl.D(("operation",Pl.S("update_track")),("pid",Pl.N(Sync)),("item",item));
        return Pl.D(("revision",Pl.N(Anchor+1L)),("timestamp",new XElement("date",DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"))),("operations",new XElement("array",dbInfo,update)));
    }
    public XElement[] ManifestResponses(XElement frame)
    {
        if(ImageSent)throw new IOException("Doppelte Coveranforderung; keine erneute Übertragung.");
        var manifest=Pl.Get(Pl.Get(frame,"Params"),"AssetManifest");var children=manifest.Elements().ToArray();
        if(children.Length!=2||children[0].Name!="key"||children[0].Value!="Media"||children[1].Name!="array")throw new IOException("Unbekannte Cover-Dateianforderung.");
        var foreign=new List<XElement>();bool own=false;int count=0;
        foreach(var entry in children[1].Elements())
        {
            if(++count>1024)throw new IOException("Zu viele Coveranforderungen.");
            string id=Pl.Get(entry,"AssetID").Value;
            if(id==Sync.ToString(CultureInfo.InvariantCulture))
            {
                string parts=Pl.Get(Pl.Get(entry,"Variant"),"AssetParts").Value;
                if(own||Pl.Get(entry,"AssetType").Value!="Music"||Pl.Get(entry,"IsDownload").Name!="true"||(parts!="2"&&parts!="6"))throw new IOException("Für den gewählten Titel wurde nicht ausschließlich das Cover angefordert.");own=true;
            }
            else foreign.Add(new XElement(entry));
        }
        if(!own)throw new IOException("Das iPhone hat das neue Cover noch nicht angefordert.");
        var foreignManifest=Pl.D(("Media",new XElement("array",foreign)));
        var foreignFrame=Pl.D(("Params",Pl.D(("AssetManifest",foreignManifest))));
        var refused=Pl.DeclineAncillary(foreignFrame,KnownAssetIds,_=>{});
        var parameters=Pl.D(("AssetID",Pl.S(Sync.ToString(CultureInfo.InvariantCulture))),("Dataclass",Pl.S("Media")),("AssetPath",Pl.S("")));
        var complete=Pl.D(("Session",Pl.N(2)),("Command",Pl.S("FileComplete")),("Params",parameters));
        return new[]{complete}.Concat(refused).ToArray();
    }
    static List<SortedDictionary<string,string>> Rows(string path,string table)
    {
        using var db=Open(path);using var cmd=db.CreateCommand();cmd.CommandText="SELECT * FROM \""+table+"\"";using var r=cmd.ExecuteReader();var result=new List<SortedDictionary<string,string>>();
        while(r.Read()){var row=new SortedDictionary<string,string>();for(int i=0;i<r.FieldCount;i++)row[r.GetName(i)]=r.IsDBNull(i)?null:r.GetValue(i) is byte[] bytes?"blob:"+Convert.ToBase64String(bytes):Convert.ToString(r.GetValue(i),CultureInfo.InvariantCulture);result.Add(row);}return result;
    }
    bool Scope(SortedDictionary<string,string> row,bool source) => (!source||row.GetValueOrDefault("artwork_source_type")=="300")&&((row.GetValueOrDefault("entity_pid")==Item.ToString()&&row.GetValueOrDefault("entity_type")=="0"&&row.GetValueOrDefault("artwork_type")=="1")||(row.GetValueOrDefault("entity_pid")==AlbumItem.ToString()&&row.GetValueOrDefault("entity_type")=="4"&&row.GetValueOrDefault("artwork_type")=="6"));
    static string[] Canonical(IEnumerable<SortedDictionary<string,string>> rows)=>rows.Select(x=>JsonSerializer.Serialize(x)).OrderBy(x=>x,StringComparer.Ordinal).ToArray();
    public override string Verify(string before,string after) => VerifyBatch(before,after,null);
    internal string VerifyBatch(string before,string after,IList<CoverPlan> batch,CoverVerificationCache cache=null)
    {
        List<SortedDictionary<string,string>> Read(string path,string table){if(cache==null)return Rows(path,table);string key=path+"\0"+table;if(!cache.Rows.TryGetValue(key,out var rows)){rows=Rows(path,table);cache.Rows[key]=rows;}return rows;}

        var plans=batch??new[]{this};
        if(cache==null||!cache.SharedValidated){
        var ignored=new HashSet<string>{"artwork","artwork_token","best_artwork_token"};
        if(batch==null&&!NewTrack&&!Fingerprint(before,new HashSet<long>(),ignored).SequenceEqual(Fingerprint(after,new HashSet<long>(),ignored)))throw new IOException("Nachkontrolle: Musikdaten, Titel oder Favoriten wurden zusätzlich verändert. Kein vollständiger Erfolg bestätigt.");
        var albums=plans.Select(p=>p.AlbumItem.ToString(CultureInfo.InvariantCulture)).ToHashSet();
        var beforeItems=Read(before,"item").Select(r=>r.GetValueOrDefault("item_pid")).ToHashSet();
        var membership=Read(after,"item").Where(r=>albums.Contains(r.GetValueOrDefault("album_pid"))).ToDictionary(r=>r.GetValueOrDefault("item_pid"),r=>r.GetValueOrDefault("album_pid"));
        var albumTokens=new Dictionary<string,HashSet<string>>();foreach(string album in albums){var allowed=plans.Where(p=>p.AlbumItem.ToString(CultureInfo.InvariantCulture)==album).Select(p=>p.Cache.ToString(CultureInfo.InvariantCulture)).ToHashSet();foreach(var token in Read(before,"artwork_token").Where(r=>r.GetValueOrDefault("entity_pid")==album&&r.GetValueOrDefault("entity_type")=="4"&&r.GetValueOrDefault("artwork_type")=="6"&&r.GetValueOrDefault("artwork_source_type")=="300"))allowed.Add(token.GetValueOrDefault("artwork_token"));albumTokens[album]=allowed;}
        bool Expected(SortedDictionary<string,string> row,string table){
            if(AutonomousArtwork.Independent(table,row)||plans.Any(p=>p.Scope(row,table=="artwork_token")))return true;
            string pid=row.GetValueOrDefault("entity_pid");if(row.GetValueOrDefault("entity_type")!="0"||row.GetValueOrDefault("artwork_type")!="1"||pid==null||!membership.TryGetValue(pid,out string album))return false;
            // iOS derives per-track display rows from a shared album cover. Old
            // explicit track-cover source rows remain outside this allowance.
            if(table=="artwork_token"&&(beforeItems.Contains(pid)||row.GetValueOrDefault("artwork_source_type")!="300"))return false;
            string token=row.GetValueOrDefault(table=="artwork_token"?"artwork_token":"available_artwork_token");return token!=null&&albumTokens[album].Contains(token);
        }
        foreach(string table in new[]{"artwork_token","best_artwork_token"}){
            var oldRows=Canonical(Read(before,table).Where(r=>!Expected(r,table)));var newRows=Canonical(Read(after,table).Where(r=>!Expected(r,table)));
            if(!oldRows.SequenceEqual(newRows)){string delta=newRows.Except(oldRows).FirstOrDefault()??oldRows.Except(newRows).FirstOrDefault();throw new IOException("Nachkontrolle: Coverzuordnung außerhalb der bestätigten Titel/Alben verändert · "+table+" · "+delta);}
        }
        var oldArt=Canonical(Read(before,"artwork").Where(r=>!AutonomousArtwork.Independent("artwork",r)));var sharedNewArt=Read(after,"artwork").Where(r=>!AutonomousArtwork.Independent("artwork",r)).ToList();
        if(sharedNewArt.Count!=oldArt.Length+(batch==null?1:batch.Count)||!new HashSet<string>(Canonical(sharedNewArt),StringComparer.Ordinal).IsSupersetOf(oldArt))throw new IOException("Nachkontrolle: vorhandene Coverobjekte wurden verändert oder das neue Cover fehlt.");
        if(cache!=null)cache.SharedValidated=true;
        }
        var newArt=Read(after,"artwork").Where(r=>!AutonomousArtwork.Independent("artwork",r)).ToList();
        var tokens=Read(after,"artwork_token");var best=Read(after,"best_artwork_token");
        if(!tokens.Any(r=>r.GetValueOrDefault("entity_pid")==Item.ToString()&&r.GetValueOrDefault("entity_type")=="0"&&r.GetValueOrDefault("artwork_source_type")=="300"&&r.GetValueOrDefault("artwork_token")==Cache.ToString())||!best.Any(r=>r.GetValueOrDefault("entity_pid")==Item.ToString()&&r.GetValueOrDefault("entity_type")=="0"&&r.GetValueOrDefault("available_artwork_token")==Cache.ToString()))throw new IOException("Titelcover nicht verfügbar · Titel-ID "+Item+" · Sync-ID "+Sync+" · Album-ID "+AlbumItem+" · erwartete Coverkennung "+Cache+" · Titelzuordnungen "+JsonSerializer.Serialize(tokens.Where(r=>r.GetValueOrDefault("entity_pid")==Item.ToString()&&r.GetValueOrDefault("entity_type")=="0"))+" · Titelanzeige "+JsonSerializer.Serialize(best.Where(r=>r.GetValueOrDefault("entity_pid")==Item.ToString()&&r.GetValueOrDefault("entity_type")=="0"))+" · Albumzuordnungen "+JsonSerializer.Serialize(tokens.Where(r=>r.GetValueOrDefault("entity_pid")==AlbumItem.ToString()&&r.GetValueOrDefault("entity_type")=="4")));
        var objects=newArt.Where(r=>r.GetValueOrDefault("artwork_token")==Cache.ToString()&&r.GetValueOrDefault("artwork_source_type")=="300"&&r.GetValueOrDefault("artwork_variant_type")=="0").ToList();
        if(objects.Count!=1)throw new IOException("Coverobjekt nicht eindeutig zurückgelesen.");
        string path=objects[0].GetValueOrDefault("relative_path");string remote="/iTunes_Control/iTunes/Artwork/Originals/"+path;
        if(!Pl.IsArtworkReadPath(remote))throw new IOException("Nicht unterstützter Coverpfad.");
        return remote;
    }
}
internal sealed class CoverVerificationCache
{
 internal readonly Dictionary<string,List<SortedDictionary<string,string>>> Rows=new();
 internal bool SharedValidated;
}
internal static class ArtworkInventory
{
    public static uint Highest(byte[] data)
    {
        if(data.Length<132||data.Length>32*1024*1024)throw new IOException("ArtworkDB-Größe ungültig.");
        bool big=Encoding.ASCII.GetString(data,0,4)=="dfhm";
        uint U32(int p){if(p<0||p+4>data.Length)throw new IOException("ArtworkDB unvollständig.");return big?System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(p,4)):System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(p,4));}
        string Magic(int p){if(p<0||p+4>data.Length)throw new IOException("ArtworkDB unvollständig.");var s=Encoding.ASCII.GetString(data,p,4);return big?new string(s.Reverse().ToArray()):s;}
        (int Head,int End) Record(int p,string expected,int minimum,int limit){if(Magic(p)!=expected)throw new IOException("ArtworkDB-Struktur unbekannt.");uint head=U32(p+4),size=U32(p+8);if(head<minimum||size<head||size>limit-p)throw new IOException("ArtworkDB-Längen ungültig.");return ((int)head,p+(int)size);}
        var root=Record(0,"mhfd",132,data.Length);if(root.End!=data.Length||U32(12)!=0)throw new IOException("ArtworkDB-Version unbekannt.");uint highest=U32(28);int sections=checked((int)U32(20));if(sections<1||sections>3)throw new IOException("ArtworkDB-Abschnitte unbekannt.");int at=root.Head;bool found=false;
        for(int s=0;s<sections;s++)
        {
            var section=Record(at,"mhsd",96,root.End);ushort kind=big?System.Buffers.Binary.BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(at+12,2)):System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(at+12,2));
            if(kind==1){if(found)throw new IOException("Doppelte ArtworkDB-Bildliste.");found=true;int list=at+section.Head;if(Magic(list)!="mhli")throw new IOException("ArtworkDB-Bildliste fehlt.");uint header=U32(list+4),count=U32(list+8);if(header<92||header>section.End-list||count>100000)throw new IOException("ArtworkDB-Bildliste ungültig.");int pos=list+(int)header;for(uint i=0;i<count;i++){var image=Record(pos,"mhii",152,section.End);highest=Math.Max(highest,U32(pos+16));pos=image.End;}if(pos!=section.End)throw new IOException("ArtworkDB-Bildanzahl stimmt nicht.");}at=section.End;
        }
        if(!found||at!=data.Length)throw new IOException("ArtworkDB-Abschluss ungültig.");return highest;
    }
}
