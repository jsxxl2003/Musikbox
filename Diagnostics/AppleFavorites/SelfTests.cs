using System.IO.Compression;
using Microsoft.Data.Sqlite;
using System.Text.Json;

namespace AppleFavorites;
internal static class SelfTests
{
    public static int Run(string output)
    {
        string root = Path.Combine(Path.GetTempPath(), "Favoriten-Test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var lines = new List<string>();
        void Assert(bool ok, string name) { if (!ok) throw new Exception(name); lines.Add("PASS " + name); }
        try
        {
            string db = Path.Combine(root, "fixture.db");
            using (var connection = new SqliteConnection("Data Source=" + db + ";Pooling=False"))
            {
                connection.Open();
                using var cmd = connection.CreateCommand();
                cmd.CommandText = "PRAGMA journal_mode=WAL; CREATE TABLE item(pid INTEGER PRIMARY KEY, title TEXT, artist TEXT, rating INTEGER); CREATE TABLE item_stats(item_pid INTEGER PRIMARY KEY, liked_state INTEGER, liked_state_changed INTEGER DEFAULT 0, liked_state_changed_date REAL DEFAULT 0); CREATE TABLE item_state(item_pid INTEGER PRIMARY KEY,liked_state INTEGER); CREATE TABLE item_extra(item_pid INTEGER PRIMARY KEY,title TEXT); INSERT INTO item_extra VALUES(1,'Titel Eins'),(2,'Titel Zwei'); CREATE TRIGGER mirror_stats AFTER UPDATE OF liked_state ON item_stats BEGIN UPDATE item_state SET liked_state=NEW.liked_state WHERE item_pid=NEW.item_pid; END; INSERT INTO item VALUES(1,'Titel Eins','Interpret Eins',100),(2,'Titel Zwei','Interpret Zwei',0); INSERT INTO item_stats(item_pid,liked_state) VALUES(1,0),(2,0); INSERT INTO item_state VALUES(1,0),(2,0);";
                cmd.ExecuteNonQuery();
                var before = Report.Analyze(db, "TEST");
                Assert(before.Tables.Single(t => t.Name == "item").Rows[0]["title"] == "Titel Eins", "Titel/Interpret werden ausgelesen");
                Assert(before.Tables.Single(t => t.Name == "item_stats").Candidates.Contains("liked_state"), "Statusfelder werden erkannt");
                cmd.CommandText = "UPDATE item_stats SET liked_state=2 WHERE item_pid=2"; cmd.ExecuteNonQuery();
                var after = Report.Analyze(db, "TEST");
                string diff = Report.Compare(before, after);
                Assert(diff.Contains("item_pid=2 | liked_state: 0 → 2"), "WAL-Änderung und genauer Datensatzvergleich");
                Assert(!diff.Contains("rating: "), "Unveränderte Sternebewertung bleibt getrennt");
                string localProbe = LocalWriteProbe.Run(db);
                Assert(localProbe.Contains("Datenbankregeln spiegeln den Wert") && localProbe.Contains("zurückgenommen"), "Lokale Schreibtransaktion mit echten Triggern und Rücknahme");
                cmd.CommandText = "SELECT liked_state FROM item_stats WHERE item_pid=1";
                Assert(Convert.ToInt64(cmd.ExecuteScalar()) == 0, "Lokaler Originalstatus bleibt erhalten");
                cmd.CommandText = "SELECT rating FROM item WHERE pid=1";
                Assert(Convert.ToInt64(cmd.ExecuteScalar()) == 100, "Lokaler Test verändert keine Sternebewertung");
                cmd.CommandText = "CREATE TRIGGER unsupported AFTER UPDATE ON item_stats BEGIN SELECT iphone_only_function(); END";
                cmd.ExecuteNonQuery();
                Assert(LocalWriteProbe.Run(db).Contains("BLOCKIERT"), "Fehlende iOS-Datenbankfunktion wird erkannt");
                Assert(Report.Analyze(db, "TEST").SchemaObjects.Any(o => o["name"] == "unsupported"), "Trigger und Datenbankmodus im Bericht enthalten");
                after.Device = "OTHER";
                Assert(Report.Compare(before, after).Contains("anderes Gerät"), "Andere Geräte nicht vermischen");
                var roundtrip = JsonSerializer.Deserialize<Snapshot>(JsonSerializer.Serialize(before, Report.Json));
                Assert(roundtrip.Tables.Count == before.Tables.Count, "Vergleichsstand ist wieder lesbar");
            }
            string share = Path.Combine(root, "Bericht"); Directory.CreateDirectory(share);
            File.WriteAllText(Path.Combine(share, "Bericht.txt"), "Test");
            File.WriteAllText(Path.Combine(share, "MediaLibrary.sqlitedb"), "must not ship");
            using (var zip = ZipFile.OpenRead(Report.Package(share)))
                Assert(zip.Entries.Count == 1 && zip.Entries[0].Name == "Bericht.txt", "Ergebnis-ZIP enthält keine Rohdatenbank");
            Assert(!ScratchProbe.Allowed("/iTunes_Control/iTunes/MediaLibrary.sqlitedb"), "Schreibprobe sperrt die Originaldatenbank");
            Assert(!ScratchProbe.Allowed(ScratchProbe.Prefix + "../MediaLibrary.sqlitedb.tmp"), "Pfadmanipulation gesperrt");
            var scratch = new FakeScratch();
            Assert(ScratchProbe.Run(scratch, _ => { }).Contains("ERFOLGREICH") && scratch.Data == null, "Testdatei schreiben, bytegenau lesen und entfernen");
            scratch = new FakeScratch { Corrupt = true };
            bool failed = false;
            try { ScratchProbe.Run(scratch, _ => { }); } catch (IOException) { failed = true; }
            Assert(failed && scratch.Data == null, "Fehlerhaftes Zurücklesen wird erkannt und aufgeräumt");
            scratch = new FakeScratch { PartialFailure = true }; failed = false;
            try { ScratchProbe.Run(scratch, _ => { }); } catch (IOException) { failed = true; }
            Assert(failed && scratch.Data == null, "Teilweise geschriebene Testdatei wird aufgeräumt");
            ProtocolTests.Run(root, Assert);
            CoverTests.Run(root, Assert);
            Mp3Tests.Run(root, Assert);
            SeriesTests.Run(root, Assert);
            // Load real delivered native DLLs in the Windows runner; no device is expected.
            iMobileDevice.NativeLibraries.Load();
            int count = 0;
            var code = iMobileDevice.LibiMobileDevice.Instance.iDevice.idevice_get_device_list(out var devices, ref count);
            lines.Add("Native USB-Abfrage ausgeführt: " + code + ", Geräte=" + count);
            Assert((int)code == 0 || (int)code == -3, "Native DLLs und USB-Aufruf ausführbar (kein echtes iPhone getestet)");
            File.WriteAllLines(output, lines);
            return 0;
        }
        catch (Exception e) { lines.Add("FAIL " + e); File.WriteAllLines(output, lines); return 1; }
        finally { try { Directory.Delete(root, true); } catch { } }
    }
    sealed class FakeScratch : IScratchTransport
    {
        public byte[] Data;
        public bool Corrupt, PartialFailure;
        public bool Exists(string path) => Data != null;
        public void WriteNew(string path, byte[] bytes)
        {
            if (!ScratchProbe.Allowed(path) || Data != null) throw new IOException("Ungültige Testdatei");
            Data = bytes.ToArray();
            if (PartialFailure) throw new IOException("Teilwrite simuliert");
        }
        public byte[] Read(string path) => Corrupt ? new byte[] { 1 } : Data.ToArray();
        public void Remove(string path) { Data = null; }
    }

}
