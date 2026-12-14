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
            byte[] ReadMatchingOriginal(string path)=>path.Contains("/aa/")?plan.Jpeg:new byte[]{1,2,3};
            Check(plan.VerifyAlbumArtwork(dbPath,ReadMatchingOriginal),"Bereits richtiges iPhone-Albumcover wird separat am Album verifiziert");
            Check(!plan.SelectAlbumCoverTrack(dbPath,path=>new byte[]{1,2,3}),"Ein anders bebilderter Titel wird für die Albumzuordnung nicht überschrieben");
            Check(plan.SelectAlbumCoverTrack(dbPath,ReadMatchingOriginal)&&plan.Item==2&&plan.Sync==12,"Nur ein Titel desselben Albums mit identischen Coverbytes dient der Albumzuordnung");
            Check(!plan.VerifyAlbumArtwork(after,ReadMatchingOriginal)&&plan.VerifyAlbumArtwork(after,path=>plan.Jpeg),"Album-Erfolg verlangt das richtige gespeicherte Bild in der Albumzuordnung");
            plan.Item=1;plan.Sync=11;
            string trialDb=Path.Combine(root,"album-trial.db");
            using(var target=new SqliteConnection("Data Source="+trialDb+";Pooling=False")){
                target.Open();db.BackupDatabase(target);
                using var change=target.CreateCommand();
                change.CommandText="INSERT INTO item VALUES(73,1,1);INSERT INTO item_store VALUES(73,83);INSERT INTO item_extra VALUES(73,'Musikbox Albumcover-Test Prüftitel',1000,'Test.mp3',400);UPDATE _MLDatabaseProperties SET value='4';";
                change.ExecuteNonQuery();
            }
            var trialAudio=new Mp3Plan{Sync=83,Database=42,Container=99,Request=new FavoriteRequest{Title="Musikbox Albumcover-Test Prüftitel"}};
            var cleanup=AlbumCoverTrial.PrepareRemoval(dbPath,trialDb,trialAudio);
            var removalOps=Pl.Get(cleanup.Operations(),"operations").Elements().ToArray();
            Check(cleanup.Item==73&&cleanup.Anchor==4&&removalOps.Length==2&&Pl.Get(removalOps[1],"operation").Value=="delete_track"&&Pl.Get(removalOps[1],"pid").Value=="83",
                "Albumcover-Test entfernt ausschließlich den neu erzeugten Titel über die bestätigte Sync-Kennung");
            bool refused=false;
            try{AlbumCoverTrial.PrepareRemoval(dbPath,trialDb,new Mp3Plan{Sync=11,Database=42,Container=99,Request=request.Track});}catch(IOException){refused=true;}
            Check(refused,"Auch bei passendem Titel wird eine bereits zuvor vorhandene Kennung nie gelöscht");
            trialAudio.Request.Title="Falscher Titel";
            refused=false;try{AlbumCoverTrial.PrepareRemoval(dbPath,trialDb,trialAudio);}catch(IOException){refused=true;}
            Check(refused,"Abweichende Titelidentität verhindert die Entfernung");
            trialAudio.Request.Title="Musikbox Albumcover-Test Prüftitel";
            using(var target=TrialPlan.Open(trialDb)){
                using var change=target.CreateCommand();
                change.CommandText="DELETE FROM item WHERE item_pid=73;DELETE FROM item_store WHERE item_pid=73;DELETE FROM item_extra WHERE item_pid=73;INSERT INTO artwork VALUES('400',300,'bb/11111111111111111111111111111111111111',6,0);UPDATE artwork_token SET artwork_token='400' WHERE entity_type=4;UPDATE best_artwork_token SET available_artwork_token='400' WHERE entity_type=4;";
                change.ExecuteNonQuery();
            }
            Check(AlbumCoverTrial.PrepareRemoval(dbPath,trialDb,trialAudio)==null&&plan.VerifyAlbumArtwork(trialDb,path=>path.Contains("/bb/")?plan.Jpeg:new byte[]{1,2,3}),
                "Testtitel ist entfernt und das neue Bild lässt sich am Album getrennt zurücklesen");
            AlbumCoverTrial.VerifyFinal(dbPath,trialDb,1,73);
            using(var target=TrialPlan.Open(trialDb)){
                using var change=target.CreateCommand();change.CommandText="INSERT INTO item VALUES(73,1,1)";change.ExecuteNonQuery();
                refused=false;try{AlbumCoverTrial.VerifyFinal(dbPath,trialDb,1,73);}catch(IOException){refused=true;}
                Check(refused,"Auch ohne Sync-Kennung darf der Testtitel nicht in der Titelliste verbleiben");
                change.CommandText="DELETE FROM item WHERE item_pid=73";change.ExecuteNonQuery();
            }
            using(var target=TrialPlan.Open(trialDb)){using var change=target.CreateCommand();change.CommandText="UPDATE best_artwork_token SET available_artwork_token='400' WHERE entity_type=0";change.ExecuteNonQuery();}
            refused=false;try{AlbumCoverTrial.VerifyFinal(dbPath,trialDb,1,73);}catch(IOException){refused=true;}
            Check(refused,"Nachprüfung lehnt ein zusätzlich geändertes Titelcover ab");

            using(var dest=TrialPlan.Open(after)){using var change=dest.CreateCommand();change.CommandText="UPDATE item_stats SET liked_state=1 WHERE item_pid=1";change.ExecuteNonQuery();}
            blocked=false;try{plan.Verify(dbPath,after);}catch(IOException){blocked=true;}Check(blocked,"Coverprüfung lehnt zusätzliche Favoritenänderung ab");
        }
    }
}
