using System.Security.Cryptography;
using Microsoft.Data.Sqlite;

namespace AppleFavorites;

internal interface IScratchTransport
{
    bool Exists(string path);
    void WriteNew(string path, byte[] bytes);
    byte[] Read(string path);
    void Remove(string path);
}

internal static class ScratchProbe
{
    internal const string Prefix = "/iTunes_Control/iTunes/Musikbox-Favoriten-Test-";
    internal static bool Allowed(string path) => path != null && path.StartsWith(Prefix, StringComparison.Ordinal) && path.EndsWith(".tmp", StringComparison.Ordinal) && Guid.TryParseExact(path.Substring(Prefix.Length, path.Length - Prefix.Length - 4), "N", out _);
    public static string Run(IScratchTransport transport, Action<string> log)
    {
        string path = Prefix + Guid.NewGuid().ToString("N") + ".tmp";
        byte[] data = new byte[128];
        "Musikbox-Favoriten-Schreibprobe-02"u8.CopyTo(data);
        RandomNumberGenerator.Fill(data.AsSpan(40));
        if (!Allowed(path)) throw new InvalidOperationException("Ungültiger Testpfad.");
        if (transport.Exists(path)) throw new IOException("Testdatei existiert bereits; kein Schreibversuch.");
        log("Separate Testdatei: " + path);
        bool attempted = false;
        try
        {
            attempted = true;
            transport.WriteNew(path, data);
            if (!transport.Read(path).SequenceEqual(data)) throw new IOException("Zurückgelesene Testdaten stimmen nicht überein.");
            log("Separate Testdatei geschrieben und bytegenau zurückgelesen.");
        }
        finally
        {
            // Also clean up a partially written file, never a pre-existing file.
            if (attempted && transport.Exists(path)) transport.Remove(path);
        }
        if (transport.Exists(path)) throw new IOException("Testdatei konnte nicht vollständig entfernt werden: " + path);
        log("Separate Testdatei wieder entfernt.");
        return "DATEISCHREIBTEST ERFOLGREICH: separate Testdatei geschrieben, bytegenau gelesen und entfernt. Dies beweist keine sichere Aktualisierung der aktiven Musikdatenbank.";
    }
}

internal static class LocalWriteProbe
{
    public static string Run(string path)
    {
        using var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Mode = SqliteOpenMode.ReadWrite, Pooling = false }.ToString());
        db.Open();
        string id;
        string title;
        string oldStats;
        string oldState;
        using (var cmd = db.CreateCommand())
        {
            cmd.CommandText = "SELECT s.item_pid,e.title,s.liked_state,st.liked_state FROM item_stats s JOIN item_extra e USING(item_pid) JOIN item_state st USING(item_pid) WHERE s.liked_state IN (0,1) ORDER BY CASE WHEN e.title='Wildfire Heart' THEN 0 ELSE 1 END,s.item_pid LIMIT 1";
            using var r = cmd.ExecuteReader();
            if (!r.Read()) return "LOKALER SCHREIBTEST AUSGELASSEN: kein geeigneter neutraler Titel in der Kopie.";
            id = Convert.ToString(r.GetValue(0)); title = r.GetString(1); oldStats = Convert.ToString(r.GetValue(2)); oldState = Convert.ToString(r.GetValue(3));
        }
        string outcome;
        using (var tx = db.BeginTransaction())
        {
            try
            {
                using var cmd = db.CreateCommand(); cmd.Transaction = tx;
                cmd.CommandText = "UPDATE item_stats SET liked_state=2,liked_state_changed=1,liked_state_changed_date=$date WHERE item_pid=$pid AND liked_state=$before";
                cmd.Parameters.AddWithValue("$pid", long.Parse(id));
                cmd.Parameters.AddWithValue("$before", int.Parse(oldStats));
                cmd.Parameters.AddWithValue("$date", (DateTime.UtcNow - new DateTime(2001, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds);
                if (cmd.ExecuteNonQuery() != 1) throw new IOException("Lokaler Testdatensatz nicht eindeutig.");
                cmd.CommandText = "SELECT liked_state FROM item_state WHERE item_pid=$pid";
                string mirrored = Convert.ToString(cmd.ExecuteScalar());
                outcome = "LOKALER SCHREIBTEST: " + title + " (item_pid=" + id + ") in der PC-Kopie von " + oldStats + " auf 2 gesetzt; abgeleiteter item_state=" + mirrored + "." +
                    (mirrored == "2" ? " Datenbankregeln spiegeln den Wert." : " Keine automatische Spiegelung; zusätzlicher Aktualisierungsweg erforderlich.");
            }
            catch (Exception e) { outcome = "LOKALER SCHREIBTEST BLOCKIERT: " + title + " (item_pid=" + id + "): " + e.GetType().Name + ": " + e.Message; }
            finally { tx.Rollback(); }
        }
        using (var verify = db.CreateCommand())
        {
            verify.CommandText = "SELECT s.liked_state || ':' || st.liked_state FROM item_stats s JOIN item_state st USING(item_pid) WHERE s.item_pid=$pid";
            verify.Parameters.AddWithValue("$pid", long.Parse(id));
            if (Convert.ToString(verify.ExecuteScalar()) != oldStats + ":" + oldState) throw new IOException("Rücknahme der lokalen Testtransaktion konnte nicht bestätigt werden.");
        }
        return outcome + "\r\nLokale Testtransaktion zurückgenommen. Auf dem iPhone wurde kein Favorit verändert.";
    }
}
