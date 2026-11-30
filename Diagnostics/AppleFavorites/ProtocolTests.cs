using Microsoft.Data.Sqlite;
using System.Security.Cryptography;
using System.Xml.Linq;
namespace AppleFavorites;
internal static class ProtocolTests
{
    public static void Run(string root, Action<bool,string> Assert)
    {
        iMobileDevice.NativeLibraries.Load();
        Assert(FixedHostSign.Request.Length==84 && Convert.ToHexString(SHA256.HashData(FixedHostSign.Request)).ToLowerInvariant()=="6c3f39f3efbf1d2a29a983f58a974c43f1f5b05b529f8ba0c116f9d51842d348", "Fester ATC-Request exakt reproduziert");
        Assert(FixedHostSign.Sign(Convert.FromHexString("010101b2d925e367650bd13c1f7a9dc3b19c402d54656bdba01a4e9280b2d19642a34a0664c516d7f638f037b40a0d5b2e18b68a556e619be9e1b384234a02df4076bffa4c46300ff8478a1160ec4169e3cc48"),Convert.FromHexString("13")).SequenceEqual(Convert.FromHexString("01907d3304fd17e06380cd1d8e06fbc0d6876042c4")), "Signaturvektor 1");
        Assert(FixedHostSign.Sign(Convert.FromHexString("0101d5ebbc740fc24a36de7645b5d2e0719340fb549801d9bed9cf8d74d81b4e62d11f1373bfb7114e415040b44812a0e01e07fc610b678755f7f2943b2550aab24a93c91642aef03f49016f08743eae71aa9b"),Convert.FromHexString("317d82")).SequenceEqual(Convert.FromHexString("01646b912e7b3e713c7ca47de8dc21360b7a7437e9")), "Signaturvektor 2");
        Assert(FixedHostSign.Sign(Convert.FromHexString("0101807fe896552b2849a7f28660438ba50a40e8406604c4b8e955726e81d18555595ebe1a217972f557fc9ee822bd3cd88d5fa5daf4a89cc0a47cacd158a518b0b823fb9263d86571a13f7ce51d4a78b225fd"),Convert.FromHexString("20c37bae43d5298293e260cb7134e4eaffb59116f58a05acd281a8dba0e303275762be0e19e99f51d8798448cec21ba7577b6588a9d90c")).SequenceEqual(Convert.FromHexString("010a89d838660feb3448629a4a2717e7c015914bba")), "Signaturvektor 3");
        Assert(FixedHostSign.Sign(Convert.FromHexString("0101df5a295c0f6d281b486d5c07a6eb7c9a405d97b31b076ee0e9f6d2b3d1acaaaa89cd65000c0341e62937657fc1c76d09aeceef47898088677b95fdfceea6673531cf9636eb5128779a5c0b2e9e9075c2fb"),Convert.FromHexString("d0980acdf15a514373fc9e974706531351d172f9e088a6aa9507b14db12cd8c7d2441914349db04c3d4e2d66c2d885a3d0964ef9e16eb732")).SequenceEqual(Convert.FromHexString("014d99d203a10244e2cfe2b630f1859d5d49011b2a")), "Signaturvektor 4");
        Assert(Pl.FreeSyncName(new[]{".","..","Sync_00000000.plist.cig"})=="Sync_00000001.plist", "Verwaiste Signatur bleibt erhalten; freier Dateiname wird gewählt");
        bool staleBlocked=false;try{Pl.FreeSyncName(new[]{"Sync_00000000.plist"});}catch(IOException){staleBlocked=true;}
        Assert(staleBlocked,"Vorhandene aktive Metadatendatei wird nicht übergangen");
        Assert(Pl.IsSyncPath("/iTunes_Control/Sync/Media/Sync_00000001.plist.cig")&&!Pl.IsSyncPath("/iTunes_Control/iTunes/MediaLibrary.sqlitedb")&&!Pl.IsSyncPath("/iTunes_Control/Sync/Media/../MediaLibrary.sqlitedb"),"Sync-Pfad bleibt auf Übergabedateien begrenzt");
        var asset=Pl.D(("AssetID",Pl.S("123")),("AssetType",Pl.S("Music")),("IsDownload",new System.Xml.Linq.XElement("true")),("Variant",Pl.D(("AssetParts",Pl.N(2)))));
        var manifest=Pl.D(("Media",new System.Xml.Linq.XElement("array",asset)));
        var ancillary=Pl.D(("Session",Pl.N(2)),("Command",Pl.S("AssetManifest")),("Params",Pl.D(("AssetManifest",manifest))));
        var replies=Pl.DeclineAncillary(ancillary,new HashSet<string>{"123"},_=>{});
        Assert(replies.Length==1&&Pl.Get(replies[0],"Command").Value=="FileError"&&Pl.Get(Pl.Get(replies[0],"Params"),"ErrorCode").Value=="16","Bekannte Cover-Zusatzanforderung wird ohne Dateitransfer beantwortet");
        bool unsafeManifest=false;try{Pl.DeclineAncillary(ancillary,new HashSet<string>(),_=>{});}catch(IOException){unsafeManifest=true;}
        Assert(unsafeManifest,"Unbekannte Dateianforderung bleibt gesperrt");
        var raw=new byte[1232];"frpd"u8.CopyTo(raw);raw[4]=1;raw[6]=25;raw[8]=1;BitConverter.GetBytes(0x1234UL).CopyTo(raw,12);BitConverter.GetBytes(0xABUL).CopyTo(raw,20);
        Assert(FixedHostSign.LibraryId(raw)=="000000000000129F", "Vorhandene Bibliotheksidentität wird übernommen");
        var encoded=Pl.Encode(Pl.D(("iPodPrefs",Pl.B(raw)),("test",Pl.S("ÄÖÜ 日本 🎵")),("id",Pl.N(-42))));
        var decoded=Pl.Decode(encoded);
        Assert(FixedHostSign.LibraryId(encoded)=="000000000000129F" && Pl.Get(decoded,"test").Value=="ÄÖÜ 日本 🎵" && Pl.Get(decoded,"id").Value=="-42", "Binär-Plist erhält Bytes, Unicode und signierte IDs");
        bool rejected=false;try{FixedHostSign.Sign(new byte[83],new byte[]{1});}catch(IOException){rejected=true;}
        Assert(rejected,"Unbekannte Signatursitzung wird abgewiesen");
        string path=Path.Combine(root,"trial.db");
        using(var db=new SqliteConnection("Data Source="+path+";Pooling=False"))
        {
            db.Open();using var cmd=db.CreateCommand();cmd.CommandText="CREATE TABLE item(item_pid INTEGER PRIMARY KEY,item_artist_pid INTEGER); CREATE TABLE item_extra(item_pid INTEGER PRIMARY KEY,title TEXT); CREATE TABLE item_artist(item_artist_pid INTEGER PRIMARY KEY,item_artist TEXT); CREATE TABLE item_store(item_pid INTEGER PRIMARY KEY,sync_id INTEGER); CREATE TABLE item_stats(item_pid INTEGER PRIMARY KEY,liked_state INTEGER,liked_state_changed INTEGER,liked_state_changed_date REAL,user_rating INTEGER,play_count_recent INTEGER,skip_count_recent INTEGER); CREATE TABLE item_state(item_pid INTEGER PRIMARY KEY,liked_state INTEGER); CREATE TABLE db_info(db_pid INTEGER,primary_container_pid INTEGER); CREATE TABLE _MLDatabaseProperties(key TEXT,value TEXT); INSERT INTO item VALUES(480,1),(481,1); INSERT INTO item_extra VALUES(480,'Wildfire Heart'),(481,'Anderer Titel'); INSERT INTO item_artist VALUES(1,'Amber Phoenix'); INSERT INTO item_store VALUES(480,795),(481,796); INSERT INTO item_stats VALUES(480,1,1,1,80,0,0),(481,2,1,1,100,0,0); INSERT INTO item_state VALUES(480,1),(481,2); INSERT INTO db_info VALUES(42,99); INSERT INTO _MLDatabaseProperties VALUES('MLSyncClientSyncAnchor','7'); ALTER TABLE item_stats ADD COLUMN play_count_user INTEGER DEFAULT 0; ALTER TABLE item_stats ADD COLUMN skip_count_user INTEGER DEFAULT 0;";cmd.ExecuteNonQuery();
            var plan=TrialPlan.Read(path,2);var ops=Pl.Get(plan.Operations(),"operations").Elements().ToArray();
            Assert(ops.Length==2 && Pl.Get(ops[0],"operation").Value=="update_db_info" && Pl.Get(ops[1],"operation").Value=="update_track" && Pl.Get(ops[1],"pid").Value=="795", "Exakt eine Track-Aktualisierung; keine Löschung/kein Import");
            string after=Path.Combine(root,"trial-after.db");using(var dest=new SqliteConnection("Data Source="+after+";Pooling=False")){dest.Open();db.BackupDatabase(dest);using var change=dest.CreateCommand();change.CommandText="UPDATE item_stats SET liked_state=2,liked_state_changed_date=2 WHERE item_pid=480;UPDATE item_state SET liked_state=2 WHERE item_pid=480";change.ExecuteNonQuery();}
            Assert(plan.Verify(path,after).StartsWith("BESTÄTIGT"),"Erfolg erfordert zurückgelesenen Status und erhaltene Daten");
            using(var dest=new SqliteConnection("Data Source="+after+";Pooling=False")){dest.Open();using var change=dest.CreateCommand();change.CommandText="UPDATE item_stats SET user_rating=0 WHERE item_pid=481";change.ExecuteNonQuery();}
            rejected=false;try{plan.Verify(path,after);}catch(IOException){rejected=true;}
            Assert(rejected,"Änderung an fremdem Titel wird als Fehler erkannt");
            cmd.CommandText="UPDATE item_stats SET play_count_recent=1 WHERE item_pid=481";cmd.ExecuteNonQuery();
            rejected=false;try{TrialPlan.Read(path,2);}catch(IOException){rejected=true;}
            Assert(rejected,"Ohne Freigabe sperren kurzfristige PC-Sync-Zähler den Versuch");
            Assert(TrialPlan.Read(path,2,true).RecentRows==1,"Ausdrückliche Freigabe erlaubt den normalen Sync");
            using(var dest=new SqliteConnection("Data Source="+after+";Pooling=False")){dest.Open();using var change=dest.CreateCommand();change.CommandText="UPDATE item_stats SET user_rating=100 WHERE item_pid=481;UPDATE item_stats SET play_count_recent=0,skip_count_recent=0";change.ExecuteNonQuery();}
            Assert(plan.Verify(path,after).StartsWith("BESTÄTIGT"),"Vollständiger regulärer Sync-Zählerreset wird akzeptiert");
            cmd.CommandText="UPDATE item_stats SET play_count_recent=2 WHERE item_pid=480";cmd.ExecuteNonQuery();
            using(var dest=new SqliteConnection("Data Source="+after+";Pooling=False")){dest.Open();using var change=dest.CreateCommand();change.CommandText="UPDATE item_stats SET play_count_recent=1 WHERE item_pid=481";change.ExecuteNonQuery();}
            rejected=false;try{plan.Verify(path,after);}catch(IOException){rejected=true;}
            Assert(rejected,"Teilweiser oder unerwarteter Zählerreset wird abgewiesen");
            using(var dest=new SqliteConnection("Data Source="+after+";Pooling=False")){dest.Open();using var change=dest.CreateCommand();change.CommandText="UPDATE item_stats SET play_count_recent=0,skip_count_recent=0;UPDATE item_stats SET play_count_user=5 WHERE item_pid=480";change.ExecuteNonQuery();}
            rejected=false;try{plan.Verify(path,after);}catch(IOException){rejected=true;}
            Assert(rejected,"Gesamte Abspielzahlen bleiben auch mit Freigabe geschützt");
            cmd.CommandText="ALTER TABLE item ADD COLUMN album_pid INTEGER DEFAULT 1; ALTER TABLE item_extra ADD COLUMN total_time_ms REAL DEFAULT 120000; CREATE TABLE album(album_pid INTEGER PRIMARY KEY,album TEXT); INSERT INTO album VALUES(1,'Testalbum');";cmd.ExecuteNonQuery();
            var requests=new List<FavoriteRequest>{new FavoriteRequest{Source="A.mp3",Artist="Amber Phoenix",Title="Wildfire Heart",Album="Testalbum",Duration=120,Favorite=true},new FavoriteRequest{Source="B.mp3",Artist="Amber Phoenix",Title="Anderer Titel",Album="Testalbum",Duration=120,Favorite=false}};
            var batch=BatchPlan.Build(path,requests);var batchOps=Pl.Get(batch.Operations(),"operations").Elements().Skip(1).ToArray();
            Assert(batch.Targets.Count==2&&batchOps.Length==2&&Pl.Get(Pl.Get(batchOps[0],"item_stats"),"liked_state").Value=="2"&&Pl.Get(Pl.Get(batchOps[1],"item_stats"),"liked_state").Value=="1","Mehrfachauswahl überträgt für jeden Titel den eigenen Favoritenwunsch");
            requests[1].Title="Nicht vorhanden";rejected=false;try{BatchPlan.Build(path,requests);}catch(IOException){rejected=true;}
            Assert(rejected,"Fehlende Titel stoppen Planung vor jeder Übertragung");

        }
    }
}
