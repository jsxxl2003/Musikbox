using System.Diagnostics;
using System.Drawing;
using System.Text;
using System.Text.Json;
using System.Windows.Forms;

namespace AppleFavorites;
internal static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--capture") return Capture(args[1]);
        if (args.Length == 2 && args[0] == "--selftest") return SelfTests.Run(args[1]);
        ApplicationConfiguration.Initialize();
        Application.Run(new ProbeForm());
        return 0;
    }
    internal static int Capture(string folder)
    {
        Directory.CreateDirectory(folder);
        void Log(string s) => File.AppendAllText(Path.Combine(folder, "Protokoll.txt"), DateTime.Now.ToString("HH:mm:ss") + "  " + s + "\r\n", Encoding.UTF8);
        string work = Path.Combine(folder, "Lokale-Datenbankkopien");
        try
        {
            Log("Apple-Favoriten-Test 0.1.0. Ausschließlich lesender Zugriff auf das iPhone.");
            using var reader = new DeviceReader(Log);
            reader.Connect();
            string db = reader.Capture(work);
            Log("Stabile lokale Kopie vorhanden. Datenbankschema und Statusfelder auswerten…");
            var snapshot = Report.Analyze(db, reader.DeviceToken);
            File.WriteAllText(Path.Combine(folder, "Musikstatus.json"), JsonSerializer.Serialize(snapshot, Report.Json), Encoding.UTF8);
            var candidates = snapshot.Tables.SelectMany(t => t.Candidates.Select(c => t.Name + "." + c)).ToList();
            string baseline = Path.Combine(Path.GetDirectoryName(folder), "Letzter-Musikstatus.json");
            string comparison = "Erste erfolgreiche Messung. Für einen Vergleich bei EINEM bekannten Testtitel den Stern auf dem iPhone umschalten, kurz warten, die Musik-App schließen und erneut prüfen. Die Namen der Testtitel zusammen mit dem Ergebnis angeben.\r\n";
            if (File.Exists(baseline))
            {
                try { comparison = Report.Compare(JsonSerializer.Deserialize<Snapshot>(File.ReadAllText(baseline)), snapshot); }
                catch (Exception e) { comparison = "Voriger Vergleichsstand nicht lesbar: " + e.Message; }
            }
            File.WriteAllText(Path.Combine(folder, "Vergleich.txt"), comparison, Encoding.UTF8);
            File.WriteAllText(baseline, JsonSerializer.Serialize(snapshot, Report.Json), Encoding.UTF8);
            File.WriteAllText(Path.Combine(folder, "Bericht.txt"), "LESEZUGRIFF ERFOLGREICH\r\nApple-Favoriten-Test 0.1.0\r\n" +
                "Die USB-Musikdatenbank wurde zweimal identisch gelesen und lokal mit SQLite geprüft. Keine Musikdatei und kein Stern wurde verändert.\r\n" +
                "Mögliche Statusfelder (noch kein bestätigter Favoritenbefund):\r\n" + (candidates.Count == 0 ? "Keine anhand ihres Namens erkennbaren Felder." : string.Join("\r\n", candidates)) + "\r\n\r\n" +
                "Der ZIP-Bericht enthält Datenbankschema, ausgewählte Musiktitel-/Interpretenkennungen und mögliche Statusfelder. Keine Musikdateien und keine vollständige Datenbank. Keine automatische Übertragung.\r\n" +
                "Der Zugriff zum SCHREIBEN echter Favoriten ist mit dieser Diagnose ausdrücklich noch nicht geprüft.\r\n", Encoding.UTF8);
            Log("Leseprüfung abgeschlossen. Ergebnis-ZIP erstellt.");
            Report.Package(folder);
            return 0;
        }
        catch (Exception e)
        {
            Log("Prüfung beendet: " + e.Message);
            File.WriteAllText(Path.Combine(folder, "Bericht.txt"), "LESEPRÜFUNG NICHT ABGESCHLOSSEN\r\n" + e.GetType().Name + ": " + e.Message + "\r\nKeine Aussage über vorhandene Favoriten oder deren Schreibbarkeit möglich.\r\nKeine Musikdatei und kein Stern wurde verändert.\r\n", Encoding.UTF8);
            Report.Package(folder);
            return 1;
        }
        finally
        {
            // Raw DB copies are transient and never included in the shareable ZIP.
            try { if (Directory.Exists(work)) Directory.Delete(work, true); } catch { }
        }
    }
}
internal sealed class ProbeForm : Form
{
    readonly Button run = new() { Text = "iPhone prüfen", AutoSize = true, Padding = new Padding(14, 8, 14, 8) };
    readonly Button open = new() { Text = "Ergebnisordner öffnen", AutoSize = true, Padding = new Padding(10), Enabled = false };
    readonly Button cancel = new() { Text = "Abbrechen", AutoSize = true, Padding = new Padding(10), Enabled = false };
    readonly TextBox log = new() { Multiline = true, ReadOnly = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical };
    readonly Label status = new() { Text = "Bereit – bestehende Sterne bleiben erhalten.", AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(0, 8, 0, 8) };
    Process worker;
    string folder;
    string root;
    bool cancelled;
    public ProbeForm()
    {
        Text = "Musikbox-Werkstatt · Apple-Favoriten-Test 0.1";
        Size = new Size(820, 540); MinimumSize = new Size(650, 420); StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(24, 23, 38); ForeColor = Color.White; Font = new Font("Segoe UI", 11);
        Padding = new Padding(18);
        var hint = new Label { AutoSize = false, Height = 100, Dock = DockStyle.Top, Text = "iPhone per USB anschließen und entsperren. CopyTrans während der Prüfung schließen.\r\nFalls das iPhone fragt: ‘Diesem Computer vertrauen’ bestätigen.\r\nDie Prüfung liest ausschließlich die Musikbibliothek. Der Bericht bleibt auf diesem PC." };
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 64, WrapContents = false };
        buttons.Controls.AddRange(new Control[] { run, cancel, open });
        foreach (var b in new[] { run, cancel, open }) { b.BackColor = Color.FromArgb(125, 42, 205); b.ForeColor = Color.White; b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0; }
        log.BackColor = Color.FromArgb(34, 32, 50); log.ForeColor = Color.White; log.BorderStyle = BorderStyle.FixedSingle;
        Controls.Add(log); Controls.Add(status); Controls.Add(buttons); Controls.Add(hint);
        run.Click += async (_, _) => await Run();
        cancel.Click += (_, _) => { cancelled = true; Stop(); };
        open.Click += (_, _) => Process.Start(new ProcessStartInfo(root) { UseShellExecute = true });
        FormClosing += (_, _) => Stop();
    }
    void Stop() { try { if (worker != null && !worker.HasExited) worker.Kill(true); } catch { } }
    async Task Run()
    {
        run.Enabled = false; open.Enabled = false; cancel.Enabled = true; cancelled = false;
        try
        {
            root = Path.Combine(AppContext.BaseDirectory, "Ergebnisse");
            Directory.CreateDirectory(root);
            folder = Path.Combine(root, DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff"));
            Directory.CreateDirectory(folder);
            var info = new ProcessStartInfo(Environment.ProcessPath) { UseShellExecute = false, CreateNoWindow = true };
            info.ArgumentList.Add("--capture"); info.ArgumentList.Add(folder);
            worker = Process.Start(info);
            var watch = Stopwatch.StartNew();
            status.Text = "Prüfung läuft…";
            while (!worker.HasExited && watch.Elapsed < TimeSpan.FromMinutes(3))
            {
                await Task.Delay(300);
                string p = Path.Combine(folder, "Protokoll.txt");
                try { if (File.Exists(p)) { log.Text = File.ReadAllText(p); log.SelectionStart = log.TextLength; log.ScrollToCaret(); } } catch (IOException) { }
                status.Text = "Prüfung läuft · " + watch.Elapsed.ToString(@"mm\:ss");
            }
            if (!worker.HasExited || cancelled)
            {
                Stop(); await worker.WaitForExitAsync();
                status.Text = cancelled ? "Abgebrochen. Keine Sterne verändert." : "Zeitüberschreitung. iPhone entsperren und Verbindung prüfen.";
                File.WriteAllText(Path.Combine(folder, "Bericht.txt"), status.Text + "\r\nKein vollständiger Vergleichsstand vorhanden.");
                if (!File.Exists(folder + ".zip")) Report.Package(folder);
                try { Directory.Delete(Path.Combine(folder, "Lokale-Datenbankkopien"), true); } catch { }
            }
            else
            {
                string report = Path.Combine(folder, "Bericht.txt");
                status.Text = worker.ExitCode == 0 ? "Leseprüfung abgeschlossen. Bitte die neue Ergebnis-ZIP zurückgeben." : "Zugriff nicht abgeschlossen. Bitte die Ergebnis-ZIP zurückgeben.";
                if (File.Exists(report)) log.Text += "\r\n" + File.ReadAllText(report);
            }
            log.Text += "\r\nErgebnis: " + folder + ".zip";
            open.Enabled = true;
        }
        catch (Exception e) { status.Text = "Prüfung konnte nicht starten: " + e.Message; }
        finally { Stop(); worker?.Dispose(); worker = null; run.Enabled = true; cancel.Enabled = false; }
    }
}
