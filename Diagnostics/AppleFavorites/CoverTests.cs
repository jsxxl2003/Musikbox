using System.Drawing;
using System.Drawing.Imaging;
using System.Security.Cryptography;
using System.Xml.Linq;
using Microsoft.Data.Sqlite;

namespace AppleFavorites;
internal static class CoverTests
{
    static XElement Manifest(long sync,int parts,bool foreign=false)
    {
        XElement Entry(long id,int mask)=>Pl.D(("AssetID",Pl.S(id.ToString())),("AssetType",Pl.S("Music")),("IsDownload",new XElement("true")),("Variant",Pl.D(("AssetParts",Pl.N(mask)))));
        var array=new XElement("array",Entry(sync,parts));if(foreign)array.Add(Entry(12,4));
        var media=Pl.D(("Media",array));return Pl.D(("Params",Pl.D(("AssetManifest",media))));
    }
    static byte[] Inventory(bool big)
    {
        const int size=132+96+92+152;var bytes=new byte[size];
        void U(int p,uint n){if(big)System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(p,4),n);else System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(p,4),n);}
        void Magic(int p,string s){System.Text.Encoding.ASCII.GetBytes(big?new string(s.Reverse().ToArray()):s).CopyTo(bytes,p);}
        Magic(0,"mhfd");U(4,132);U(8,size);U(20,1);U(28,250);
        Magic(132,"mhsd");U(136,96);U(140,size-132);if(big)bytes[145]=1;else bytes[144]=1;
        int list=132+96;Magic(list,"mhli");U(list+4,92);U(list+8,1);
        int image=list+92;Magic(image,"mhii");U(image+4,152);U(image+8,152);U(image+16,400);return bytes;
    }
    public static void Run(string root,Action<bool,string> Check)
    {
        Check(ArtworkInventory.Highest(Inventory(false))==400&&ArtworkInventory.Highest(Inventory(true))==400,"Cover-ID-Inventar berücksichtigt Bildrecords und gespeicherten Zähler in beiden Bytefolgen");
        Check(Pl.IsArtworkStagingPath("/Airlock/Media/Artwork/-42")&&!Pl.IsArtworkStagingPath("/iTunes_Control/Music/F00/A.mp3")&&!Pl.IsArtworkStagingPath("/Airlock/Media/Artwork/../A"),"Cover-Schreibpfad ist vom Musikdateipfad getrennt");
        string dbPath=Path.Combine(root,"covers.db"),imagePath=Path.Combine(root,"image.jpg");
        using(var image=new Bitmap(64,32)){using(var g=Graphics.FromImage(image))g.Clear(Color.MediumPurple);image.Save(imagePath,ImageFormat.Jpeg);}
        using(var db=new SqliteConnection("Data Source="+dbPath+";Pooling=False"))
        {
            db.Open();using var cmd=db.CreateCommand();cmd.CommandText="CREATE TABLE item(item_pid INTEGER PRIMARY KEY,item_artist_pid INTEGER,album_pid INTEGER);CREATE TABLE item_extra(item_pid INTEGER PRIMARY KEY,title TEXT,total_time_ms REAL,location TEXT,file_size INTEGER);CREATE TABLE item_artist(item_artist_pid INTEGER PRIMARY KEY,item_artist TEXT);CREATE TABLE album(album_pid INTEGER PRIMARY KEY,album TEXT);CREATE TABLE item_store(item_pid INTEGER PRIMARY KEY,sync_id INTEGER);CREATE TABLE item_stats(item_pid INTEGER PRIMARY KEY,liked_state INTEGER,user_rating INTEGER,play_count_recent INTEGER,skip_count_recent INTEGER);CREATE TABLE item_state(item_pid INTEGER PRIMARY KEY,liked_state INTEGER,is_placeholder INTEGER,has_non_purgeable_asset INTEGER);CREATE TABLE db_info(db_pid INTEGER,primary_container_pid INTEGER);CREATE TABLE _MLDatabaseProperties(key TEXT,value TEXT);CREATE TABLE artwork(artwork_token TEXT,artwork_source_type INTEGER,relative_path TEXT,artwork_type INTEGER,artwork_variant_type INTEGER);CREATE TABLE artwork_token(entity_pid INTEGER,entity_type INTEGER,artwork_type INTEGER,artwork_source_type INTEGER,artwork_token TEXT,artwork_variant_type INTEGER);CREATE TABLE best_artwork_token(entity_pid INTEGER,entity_type INTEGER,artwork_type INTEGER,available_artwork_token TEXT,artwork_variant_type INTEGER);INSERT INTO item VALUES(1,1,1),(2,1,1);INSERT INTO item_extra VALUES(1,'Ohne Cover',120000,'A.mp3',10000),(2,'Anderer Titel',120000,'B.mp3',10000);INSERT INTO item_artist VALUES(1,'Testinterpret');INSERT INTO album VALUES(1,'Testalbum');INSERT INTO item_store VALUES(1,11),(2,12);INSERT INTO item_stats VALUES(1,2,100,0,0),(2,0,80,0,0);INSERT INTO item_state VALUES(1,2,0,1),(2,0,0,1);INSERT INTO db_info VALUES(42,99);INSERT INTO _MLDatabaseProperties VALUES('MLSyncClientSyncAnchor','3');INSERT INTO artwork VALUES('100',300,'aa/00000000000000000000000000000000000000',6,0);INSERT INTO artwork_token VALUES(2,0,1,300,'100',0),(1,4,6,300,'100',0);INSERT INTO best_artwork_token VALUES(2,0,1,'100',0),(1,4,6,'100',0);";cmd.ExecuteNonQuery();
            var request=new CoverRequest{Track=new FavoriteRequest{Source="A.mp3",Artist="Testinterpret",Title="Ohne Cover",Album="Testalbum",Duration=120},JpegPath=imagePath,Sha256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(imagePath)))};
            var plan=CoverPlan.Build(dbPath,request,Inventory(false));
            var operations=Pl.Get(plan.Operations(),"operations").Elements().ToArray();var item=Pl.Get(operations[1],"item");
            Check(operations.Length==2&&Pl.Get(item,"artwork_checksum").Value==(File.ReadAllBytes(imagePath).Length+1).ToString()&&item.Elements().Where(e=>e.Name=="key").Select(e=>e.Value).Order().SequenceEqual(new[]{"artwork_cache_id","artwork_checksum"}),"Coverpaket enthält nur Cover-ID/MP3-Prüfsumme, keine Titel-/Favoriten-/Audioänderung");
            Check(plan.Cache>=0x40000000,"Neuer Cover-Cache belegt einen freien hohen ID-Bereich");
            var responses=plan.ManifestResponses(Manifest(11,2,true));Check(responses.Length==2&&Pl.Get(responses[0],"Command").Value=="FileComplete"&&Pl.Get(Pl.Get(responses[0],"Params"),"AssetPath").Value=="","Coverabschluss verwendet leeren Audiopfad und beantwortet Zusatzanforderung");
            Check(plan.ManifestResponses(Manifest(11,6)).Length==1,"Coveranforderung mit zusätzlichem Genius-Bit wird unterstützt");
            bool blocked=false;try{plan.ManifestResponses(Manifest(11,3));}catch(IOException){blocked=true;}Check(blocked,"Audioanforderung stoppt Coverübernahme vor Dateiversand");
            string after=Path.Combine(root,"covers-after.db");using(var dest=new SqliteConnection("Data Source="+after+";Pooling=False")){dest.Open();db.BackupDatabase(dest);using var apply=dest.CreateCommand();apply.CommandText="INSERT INTO artwork VALUES($c,300,'bb/11111111111111111111111111111111111111',6,0);INSERT INTO artwork_token VALUES(1,0,1,300,$c,0);UPDATE artwork_token SET artwork_token=$c WHERE entity_type=4;INSERT INTO best_artwork_token VALUES(1,0,1,$c,0);UPDATE best_artwork_token SET available_artwork_token=$c WHERE entity_type=4;";apply.Parameters.AddWithValue("$c",plan.Cache.ToString());apply.ExecuteNonQuery();}
            Check(plan.Verify(dbPath,after).EndsWith("bb/11111111111111111111111111111111111111"),"Neues Coverobjekt und Zuordnung werden getrennt von unveränderten Musikdaten bestätigt");
            const string artistUrl="https://is1-ssl.mzstatic.com/image/thumb/AMCArtistImages211/v4/96/99/e4/9699e465-2644-9608-5a17-239f20d5b399/ami-identity-71320895afed0fbb40ffd50d1fc325a3-2026-06-26T16-32-35.138Z_cropped.png/828x828bb-P3.jpg";
            using(var dest=TrialPlan.Open(after)){using var change=dest.CreateCommand();change.CommandText="INSERT INTO artwork_token VALUES(33554587,2,4,500,$url,0);INSERT INTO best_artwork_token VALUES(33554587,2,4,$url,0);INSERT INTO artwork VALUES($url,500,'',4,0);";change.Parameters.AddWithValue("$url",artistUrl);change.ExecuteNonQuery();}
            Check(plan.Verify(dbPath,after).EndsWith("11111111111111111111111111111111111111"),"Originaler source-500-Künstlerbildfall aus Nutzerbericht blockiert lokale Coverprüfung nicht");
            Check(plan.VerifyBatch(dbPath,after,new[]{plan}).EndsWith("11111111111111111111111111111111111111"),"Apple-Künstlerbild erlaubt Fortsetzung nach erstem Serienblock");
            Check(TrialPlan.Fingerprint(dbPath,new HashSet<long>(),new HashSet<string>{"artwork","artwork_token","best_artwork_token"}).SequenceEqual(TrialPlan.Fingerprint(after,new HashSet<long>(),new HashSet<string>{"artwork","artwork_token","best_artwork_token"})),"Titel- und Favoritendaten bleiben bei Apple-Künstlerbildänderung unverändert");
            foreach(string portrait in new[]{"https://is1-ssl.mzstatic.com/image/thumb/Features115/v4/2a/cf/44/2acf445d-7735-5c19-dd62-47772b5e3689/pr_source.png/563x563bb.jpg","https://is2-ssl.mzstatic.com/other-artist-image-format/portrait.jpg"}){
                using(var dest=TrialPlan.Open(after)){using var change=dest.CreateCommand();change.CommandText="UPDATE artwork_token SET artwork_token=$url WHERE entity_type=2;UPDATE best_artwork_token SET available_artwork_token=$url WHERE entity_type=2;UPDATE artwork SET artwork_token=$url WHERE artwork_source_type=500;";change.Parameters.AddWithValue("$url",portrait);change.ExecuteNonQuery();}
                Check(plan.Verify(dbPath,after).EndsWith("11111111111111111111111111111111111111")&&plan.VerifyBatch(dbPath,after,new[]{plan}).EndsWith("11111111111111111111111111111111111111"),"Apple-Künstlerbildquelle wird anhand ihrer Datenklasse statt des wechselnden URL-Unterordners erkannt: "+portrait);
            }
            using(var dest=TrialPlan.Open(after)){using var change=dest.CreateCommand();change.CommandText="UPDATE artwork_token SET artwork_source_type=300 WHERE entity_type=2";change.ExecuteNonQuery();}
            blocked=false;try{plan.VerifyBatch(dbPath,after,new[]{plan});}catch(IOException){blocked=true;}Check(blocked,"Lokale source-300-Zuordnung wird nicht pauschal als Apple-Künstlerbild übergangen");
            using(var dest=TrialPlan.Open(after)){using var change=dest.CreateCommand();change.CommandText="UPDATE artwork_token SET artwork_source_type=500,artwork_token='https://example.com/image.jpg' WHERE entity_type=2";change.ExecuteNonQuery();}
            blocked=false;try{plan.VerifyBatch(dbPath,after,new[]{plan});}catch(IOException){blocked=true;}Check(blocked,"Beliebige fremde Bildadressen bleiben außerhalb der eng begrenzten Künstlerbildregel");
            using(var dest=TrialPlan.Open(after)){using var change=dest.CreateCommand();change.CommandText="UPDATE artwork_token SET artwork_token=$url WHERE entity_type=2";change.Parameters.AddWithValue("$url",artistUrl);change.ExecuteNonQuery();}
            using(var dest=TrialPlan.Open(after)){using var change=dest.CreateCommand();change.CommandText="UPDATE best_artwork_token SET available_artwork_token=$c WHERE entity_pid=2 AND entity_type=0;INSERT INTO item VALUES(3,1,1);INSERT INTO artwork_token VALUES(3,0,1,300,$c,0);INSERT INTO best_artwork_token VALUES(3,0,1,$c,0);";change.Parameters.AddWithValue("$c",plan.Cache.ToString());change.ExecuteNonQuery();}
            Check(plan.VerifyBatch(dbPath,after,new[]{plan}).EndsWith("11111111111111111111111111111111111111"),"Serienprüfung erlaubt abgeleitete Albumcover für vorhandene Geschwistertitel und neue Titel ohne eigenes Cover");
            using(var dest=TrialPlan.Open(after)){using var change=dest.CreateCommand();change.CommandText="UPDATE artwork_token SET artwork_token=$c WHERE entity_pid=2 AND entity_type=0";change.Parameters.AddWithValue("$c",plan.Cache.ToString());change.ExecuteNonQuery();}
            blocked=false;try{plan.VerifyBatch(dbPath,after,new[]{plan});}catch(IOException){blocked=true;}Check(blocked,"Auch im selben Album bleibt das explizite Cover eines nicht gewählten Titels geschützt");
            using(var dest=TrialPlan.Open(after)){using var change=dest.CreateCommand();change.CommandText="UPDATE artwork_token SET artwork_token='100' WHERE entity_pid=2 AND entity_type=0;INSERT INTO item VALUES(4,1,2);INSERT INTO best_artwork_token VALUES(4,0,1,$c,0);";change.Parameters.AddWithValue("$c",plan.Cache.ToString());change.ExecuteNonQuery();}
            blocked=false;try{plan.VerifyBatch(dbPath,after,new[]{plan});}catch(IOException){blocked=true;}Check(blocked,"Coverzuordnung zu einem unbeteiligten Album wird weiterhin abgewiesen");
            using(var dest=TrialPlan.Open(after)){using var change=dest.CreateCommand();change.CommandText="DELETE FROM best_artwork_token WHERE entity_pid IN(3,4) AND entity_type=0;DELETE FROM artwork_token WHERE entity_pid=3 AND entity_type=0;DELETE FROM item WHERE item_pid IN(3,4);UPDATE best_artwork_token SET available_artwork_token='100' WHERE entity_pid=2 AND entity_type=0;";change.ExecuteNonQuery();}
            using(var dest=TrialPlan.Open(after)){using var change=dest.CreateCommand();change.CommandText="UPDATE item_stats SET liked_state=1 WHERE item_pid=1";change.ExecuteNonQuery();}
            blocked=false;try{plan.Verify(dbPath,after);}catch(IOException){blocked=true;}Check(blocked,"Coverprüfung lehnt zusätzliche Favoritenänderung ab");
        }
    }
}
