using Microsoft.Data.Sqlite;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.IO.Compression;

namespace AppleFavorites;
internal sealed class Snapshot
{
    public string Version { get; set; } = "0.6.0";
    public string Device { get; set; }
    public DateTime Utc { get; set; } = DateTime.UtcNow;
    public Dictionary<string, string> DatabaseInfo { get; set; } = new();
    public List<Dictionary<string, string>> SchemaObjects { get; set; } = new();
    public List<TableData> Tables { get; set; } = new();
}
internal sealed class TableData
{
    public string Name { get; set; }
    public string Schema { get; set; }
    public bool Truncated { get; set; }
    public List<string> Candidates { get; set; } = new();
    public List<Dictionary<string, string>> Rows { get; set; } = new();
}
internal static class Report
{
    internal static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    static bool Candidate(string c) => Regex.IsMatch(c, "favorit|liked|love|rating", RegexOptions.IgnoreCase);
    static bool Identity(string c) => Regex.IsMatch(c, "(^|_)(pid|persistent_id|item_id|title|artist|name|album|id)$", RegexOptions.IgnoreCase);
    static string Q(string name) => "\"" + name.Replace("\"", "\"\"") + "\"";
    public static Snapshot Analyze(string path, string device)
    {
        var snapshot = new Snapshot { Device = device };
        // Only a local copied database is opened. ReadWrite permits SQLite's local WAL/shm handling.
        using var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Mode = SqliteOpenMode.ReadWrite, Pooling = false }.ToString());
        db.Open();
        using (var check = db.CreateCommand())
        {
            check.CommandText = "PRAGMA quick_check";
            if (!string.Equals(Convert.ToString(check.ExecuteScalar()), "ok", StringComparison.OrdinalIgnoreCase))
                throw new IOException("Die ausgelesene Datenbank ist nicht konsistent. Kein Favoritenbefund möglich; bitte erneut prüfen.");
        }
        foreach (string pragma in new[] { "journal_mode", "user_version", "schema_version", "page_size" })
        {
            using var info = db.CreateCommand(); info.CommandText = "PRAGMA " + pragma;
            snapshot.DatabaseInfo[pragma] = Convert.ToString(info.ExecuteScalar());
        }
        using (var schema = db.CreateCommand())
        {
            schema.CommandText = "SELECT type,name,tbl_name,sql FROM sqlite_master WHERE sql IS NOT NULL ORDER BY type,name";
            using var r = schema.ExecuteReader();
            while (r.Read()) snapshot.SchemaObjects.Add(new Dictionary<string, string> { ["type"] = r.GetString(0), ["name"] = r.GetString(1), ["table"] = r.GetString(2), ["sql"] = r.GetString(3) });
        }
        var tables = new List<(string Name, string Sql)>();
        using (var cmd = db.CreateCommand())
        {
            cmd.CommandText = "SELECT name, sql FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' ORDER BY name";
            using var reader = cmd.ExecuteReader();
            while (reader.Read()) tables.Add((reader.GetString(0), reader.IsDBNull(1) ? "" : reader.GetString(1)));
        }
        foreach (var (name, sql) in tables)
        {
            var cols = new List<string>();
            using (var cmd = db.CreateCommand())
            {
                cmd.CommandText = "PRAGMA table_info(" + Q(name) + ")";
                using var r = cmd.ExecuteReader();
                while (r.Read()) cols.Add(r.GetString(1));
            }
            var table = new TableData { Name = name, Schema = sql, Candidates = cols.Where(Candidate).ToList() };
            snapshot.Tables.Add(table);
            var selected = cols.Where(c => Candidate(c) || Identity(c)).ToList();
            // Include relevant title/artist identity tables to resolve IDs, never arbitrary table contents.
            if (selected.Count == 0 || (table.Candidates.Count == 0 && !Regex.IsMatch(name, "item|track|song|artist|title", RegexOptions.IgnoreCase))) continue;
            using var cmdRows = db.CreateCommand();
            cmdRows.CommandText = "SELECT " + string.Join(",", selected.Select(Q)) + " FROM " + Q(name) + " LIMIT 20001";
            using var rows = cmdRows.ExecuteReader();
            while (rows.Read())
            {
                if (table.Rows.Count == 20000) { table.Truncated = true; break; }
                var row = new Dictionary<string, string>();
                for (int i = 0; i < selected.Count; i++) row[selected[i]] = rows.IsDBNull(i) ? null : rows.GetValue(i) is byte[] bytes ? "[BLOB " + bytes.Length + "]" : Convert.ToString(rows.GetValue(i), System.Globalization.CultureInfo.InvariantCulture);
                table.Rows.Add(row);
            }
        }
        return snapshot;
    }
    public static string Compare(Snapshot before, Snapshot after)
    {
        if (before.Device != after.Device) return "Kein Vergleich: anderes Gerät.\r\n";
        var lines = new List<string> { "Vergleich mit " + before.Utc.ToString("O"), "Kandidaten sind KEIN Nachweis für einen Apple-Favoriten. 1–5-Sterne-Wertungen bleiben getrennt zu beurteilen." };
        foreach (var t in after.Tables.Where(t => t.Candidates.Count > 0))
        {
            var old = before.Tables.FirstOrDefault(x => x.Name == t.Name);
            if (old == null) { lines.Add(t.Name + ": neue Tabelle"); continue; }
            string key = new[] { "item_pid", "pid", "item_id", "persistent_id", "id" }.FirstOrDefault(k => t.Rows.Any(r => r.ContainsKey(k)));
            if (key == null) { lines.Add(t.Name + ": keine eindeutige Datensatzkennung; manueller Vergleich erforderlich"); continue; }
            var oldRows = old.Rows.Where(r => r.ContainsKey(key) && r[key] != null).GroupBy(r => r[key]).ToDictionary(g => g.Key, g => g.ToList());
            foreach (var row in t.Rows)
            {
                if (!row.TryGetValue(key, out var id) || id == null || !oldRows.TryGetValue(id, out var matches) || matches.Count != 1) continue;
                foreach (var c in t.Candidates)
                    if (row.TryGetValue(c, out var value) && matches[0].TryGetValue(c, out var prev) && value != prev)
                        lines.Add(t.Name + " | " + key + "=" + id + " | " + c + ": " + prev + " → " + value);
            }
            if (t.Truncated || old.Truncated) lines.Add(t.Name + ": Zeilenbegrenzung erreicht, Vergleich unvollständig");
        }
        if (lines.Count == 2) lines.Add("Keine auswertbaren Änderungen in den erfassten Kandidatenfeldern. Dies bestätigt weder das Fehlen noch die Schreibbarkeit eines Favoritenstatus.");
        return string.Join("\r\n", lines);
    }
    public static string Package(string folder)
    {
        var zip = folder + ".zip";
        using var archive = ZipFile.Open(zip, ZipArchiveMode.Create);
        foreach (var name in new[] { "Bericht.txt", "Musikstatus.json", "Vergleich.txt", "Protokoll.txt", "Schreibpruefung.txt", "Vorher-Musikstatus.json", "Nachher-Musikstatus.json", "Ergebnis.json" })
            if (File.Exists(Path.Combine(folder, name))) archive.CreateEntryFromFile(Path.Combine(folder, name), name);
        return zip;
    }
}
