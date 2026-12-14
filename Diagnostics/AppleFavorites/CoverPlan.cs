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
    public bool VerifyAlbum {get;set;}
    public bool UseTemporaryTrack {get;set;}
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
    internal void ResolveRegistered(string path){
        using var db=Open(path);using var cmd=db.CreateCommand();cmd.CommandText="SELECT i.item_pid,i.album_pid FROM item i JOIN item_store s USING(item_pid) WHERE s.sync_id=$id";cmd.Parameters.AddWithValue("$id",Sync);using var row=cmd.ExecuteReader();if(!row.Read())throw new IOException("Coverprüfung: registrierter Titel fehlt · Sync-ID "+Sync);long item=row.GetInt64(0),album=row.GetInt64(1);if(row.Read()||item==0||album==0)throw new IOException("Coverprüfung: Titel-/Albumzuordnung nicht eindeutig · Sync-ID "+Sync);Item=item;AlbumItem=album;
    }
    internal string CurrentArtworkPath(string database,long entity,int type,int artworkType)
    {
        using var db=Open(database);using var cmd=db.CreateCommand();
        cmd.CommandText="SELECT a.relative_path FROM best_artwork_token b JOIN artwork_token t ON t.entity_pid=b.entity_pid AND t.entity_type=b.entity_type AND t.artwork_type=b.artwork_type AND t.artwork_variant_type=b.artwork_variant_type AND t.artwork_token=b.available_artwork_token JOIN artwork a ON a.artwork_token=t.artwork_token AND a.artwork_source_type=t.artwork_source_type AND a.artwork_variant_type=t.artwork_variant_type WHERE b.entity_pid=$pid AND b.entity_type=$type AND b.artwork_type=$art AND b.artwork_variant_type=0 AND t.artwork_source_type=300";
        cmd.Parameters.AddWithValue("$pid",entity);cmd.Parameters.AddWithValue("$type",type);cmd.Parameters.AddWithValue("$art",artworkType);
        using var row=cmd.ExecuteReader();
        if(!row.Read()||row.IsDBNull(0))return null;
        string path="/iTunes_Control/iTunes/Artwork/Originals/"+row.GetString(0);
        return !row.Read()&&Pl.IsArtworkReadPath(path)?path:null;
    }
    internal bool ImageMatches(string path,Func<string,byte[]> readOriginal)=>
        path!=null&&SHA256.HashData(readOriginal(path)).SequenceEqual(SHA256.HashData(Jpeg));
    internal bool VerifyAlbumArtwork(string database,Func<string,byte[]> readOriginal)=>
        AlbumItem!=0&&ImageMatches(CurrentArtworkPath(database,AlbumItem,4,6),readOriginal);
    internal bool SelectAlbumCoverTrack(string database,Func<string,byte[]> readOriginal)
    {
        if(AlbumItem==0)return false;
        using var db=Open(database);using var cmd=db.CreateCommand();
        cmd.CommandText="SELECT i.item_pid,s.sync_id FROM item i JOIN item_extra e USING(item_pid) JOIN item_state st USING(item_pid) JOIN item_store s USING(item_pid) WHERE i.album_pid=$album AND e.location LIKE '%.mp3' AND e.file_size>0 AND st.is_placeholder=0 AND st.has_non_purgeable_asset=1 AND s.sync_id<>0 AND (SELECT COUNT(*) FROM item_store x WHERE x.sync_id=s.sync_id)=1 ORDER BY i.item_pid<>$current,i.item_pid";
        cmd.Parameters.AddWithValue("$album",AlbumItem);cmd.Parameters.AddWithValue("$current",Item);
        using var row=cmd.ExecuteReader();
        while(row.Read()){
            long id=row.GetInt64(0);
            if(!ImageMatches(CurrentArtworkPath(database,id,0,1),readOriginal))continue;
            Item=id;Sync=row.GetInt64(1);return true;
        }
        return false;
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
    internal static void VerifyOtherArtwork(string before,string after,long album,long temporaryItem)
    {
        bool Protected(SortedDictionary<string,string> row) =>
            !(row.GetValueOrDefault("entity_type")=="0"&&row.GetValueOrDefault("entity_pid")==temporaryItem.ToString(CultureInfo.InvariantCulture))&&
            !(row.GetValueOrDefault("entity_type")=="4"&&row.GetValueOrDefault("artwork_type")=="6"&&row.GetValueOrDefault("entity_pid")==album.ToString(CultureInfo.InvariantCulture));
        foreach(string table in new[]{"artwork_token","best_artwork_token"})
            if(!Canonical(Rows(before,table).Where(Protected)).SequenceEqual(Canonical(Rows(after,table).Where(Protected))))
                throw new IOException("Die Nachprüfung hat eine abweichende Cover-Zuordnung außerhalb des gewählten Albums gefunden.");
        var finalObjects=new HashSet<string>(Canonical(Rows(after,"artwork")),StringComparer.Ordinal);
        if(!finalObjects.IsSupersetOf(Canonical(Rows(before,"artwork"))))
            throw new IOException("Die Nachprüfung konnte nicht alle bisherigen Coverobjekte bestätigen.");
    }
    public override string Verify(string before,string after) => VerifyBatch(before,after,null);
    internal string VerifyBatch(string before,string after,IList<CoverPlan> batch,bool sharedVerified=false)
    {
        if(!sharedVerified){
        var ignored=new HashSet<string>{"artwork","artwork_token","best_artwork_token"};
        if(batch==null&&!NewTrack&&!Fingerprint(before,new HashSet<long>(),ignored).SequenceEqual(Fingerprint(after,new HashSet<long>(),ignored)))throw new IOException("Nachkontrolle: Musikdaten, Titel oder Favoriten wurden zusätzlich verändert. Kein vollständiger Erfolg bestätigt.");
        foreach(string table in new[]{"artwork_token","best_artwork_token"})
            if(!Canonical(Rows(before,table).Where(r=>!(batch==null?Scope(r,table=="artwork_token"):batch.Any(p=>p.Scope(r,table=="artwork_token"))))).SequenceEqual(Canonical(Rows(after,table).Where(r=>!(batch==null?Scope(r,table=="artwork_token"):batch.Any(p=>p.Scope(r,table=="artwork_token")))))))throw new IOException("Nachkontrolle: Coverzuordnung eines anderen Titels wurde verändert · "+table);
        var oldArt=Canonical(Rows(before,"artwork"));var sharedArt=Rows(after,"artwork");
        if(sharedArt.Count!=oldArt.Length+(batch==null?1:batch.Count)||!new HashSet<string>(Canonical(sharedArt),StringComparer.Ordinal).IsSupersetOf(oldArt))throw new IOException("Nachkontrolle: vorhandene Coverobjekte wurden verändert oder das neue Cover fehlt.");
        }
        var newArt=Rows(after,"artwork");
        var tokens=Rows(after,"artwork_token");var best=Rows(after,"best_artwork_token");
        if(!tokens.Any(r=>r.GetValueOrDefault("entity_pid")==Item.ToString()&&r.GetValueOrDefault("entity_type")=="0"&&r.GetValueOrDefault("artwork_source_type")=="300"&&r.GetValueOrDefault("artwork_token")==Cache.ToString())||!best.Any(r=>r.GetValueOrDefault("entity_pid")==Item.ToString()&&r.GetValueOrDefault("entity_type")=="0"&&r.GetValueOrDefault("available_artwork_token")==Cache.ToString()))throw new IOException("Das neue Cover ist noch nicht als Titelcover verfügbar.");
        var objects=newArt.Where(r=>r.GetValueOrDefault("artwork_token")==Cache.ToString()&&r.GetValueOrDefault("artwork_source_type")=="300"&&r.GetValueOrDefault("artwork_variant_type")=="0").ToList();
        if(objects.Count!=1)throw new IOException("Coverobjekt nicht eindeutig zurückgelesen.");
        string path=objects[0].GetValueOrDefault("relative_path");string remote="/iTunes_Control/iTunes/Artwork/Originals/"+path;
        if(!Pl.IsArtworkReadPath(remote))throw new IOException("Nicht unterstützter Coverpfad.");
        return remote;
    }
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
