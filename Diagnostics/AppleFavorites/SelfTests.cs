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
                cmd.CommandText = "PRAGMA journal_mode=WAL; CREATE TABLE item(pid INTEGER PRIMARY KEY, title TEXT, artist TEXT, rating INTEGER); CREATE TABLE item_stats(item_pid INTEGER PRIMARY KEY, liked_state INTEGER); INSERT INTO item VALUES(1,'Titel Eins','Interpret Eins',100),(2,'Titel Zwei','Interpret Zwei',0); INSERT INTO item_stats VALUES(1,0),(2,0);";
                cmd.ExecuteNonQuery();
                var before = Report.Analyze(db, "TEST");
                Assert(before.Tables.Single(t => t.Name == "item").Rows[0]["title"] == "Titel Eins", "Titel/Interpret werden ausgelesen");
                Assert(before.Tables.Single(t => t.Name == "item_stats").Candidates.Contains("liked_state"), "Statusfelder werden erkannt");
                cmd.CommandText = "UPDATE item_stats SET liked_state=2 WHERE item_pid=2"; cmd.ExecuteNonQuery();
                var after = Report.Analyze(db, "TEST");
                string diff = Report.Compare(before, after);
                Assert(diff.Contains("item_pid=2 | liked_state: 0 → 2"), "WAL-Änderung und genauer Datensatzvergleich");
                Assert(!diff.Contains("rating: "), "Unveränderte Sternebewertung bleibt getrennt");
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
}
