using System.Collections.ObjectModel;
using System.Security.Cryptography;
using iMobileDevice;
using iMobileDevice.Afc;
using iMobileDevice.iDevice;
using iMobileDevice.Lockdown;

namespace AppleFavorites;

// The live music database is only read. Scratch writes are restricted to fresh GUID-named test files.
internal sealed class DeviceReader : IDisposable
{
    private iDeviceHandle device;
    private LockdownClientHandle lockdown;
    private AfcClientHandle afc;
    public string DeviceToken { get; private set; }
    private readonly Action<string> log;
    const string Remote = "/iTunes_Control/iTunes/MediaLibrary.sqlitedb";
    public DeviceReader(Action<string> log) { this.log = log; }
    public void Connect()
    {
        NativeLibraries.Load();
        var api = LibiMobileDevice.Instance;
        ReadOnlyCollection<string> devices;
        int count = 0;
        var result = api.iDevice.idevice_get_device_list(out devices, ref count);
        if ((int)result != 0 || count == 0)
            throw new IOException("Kein iPhone über USB gefunden. iPhone per Kabel anschließen und entsperren. Falls es in CopyTrans ebenfalls fehlt, zuerst dort die vorhandene Geräteverbindung prüfen. (" + result + ")");
        if (count != 1) throw new IOException("Mehrere Apple-Geräte verbunden. Bitte nur das zu prüfende iPhone angeschlossen lassen.");
        DeviceToken = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(devices[0])))[..16];
        Check((int)api.iDevice.idevice_new(out device, devices[0]), "USB-Verbindung");
        var err = api.Lockdown.lockdownd_client_new_with_handshake(device, out lockdown, "MusikboxFavoritenTest");
        if ((int)err != 0) throw new IOException("iPhone-Vertrauensverbindung fehlt oder wurde gesperrt. iPhone entsperren, gegebenenfalls ‘Diesem Computer vertrauen’ bestätigen und erneut prüfen. (" + err + ")");
        Check((int)api.Afc.afc_client_start_service(device, out afc, "MusikboxFavoritenTest"), "Lesezugriff auf den Medienbereich");
        log("USB-Verbindung und Medienzugriff hergestellt.");
    }
    static void Check(int code, string step)
    {
        if (code != 0) throw new IOException(step + " nicht möglich. Gerätefehler " + code + ".");
    }
    public string Capture(string work)
    {
        // Two complete reads must match; a live WAL must not silently yield an older DB state.
        for (int attempt = 1; attempt <= 3; attempt++)
        {
            log("Musikdatenbank lesen und Stabilität prüfen (Versuch " + attempt + "/3)…");
            var a = ReadSet(Path.Combine(work, "A" + attempt));
            var b = ReadSet(Path.Combine(work, "B" + attempt));
            if (a.SequenceEqual(b)) return Path.Combine(work, "B" + attempt, "MediaLibrary.sqlitedb");
        }
        throw new IOException("Die Musikbibliothek wurde während des Lesens verändert. Musik-App und CopyTrans schließen und erneut prüfen. Es wurde kein Vergleichsstand übernommen.");
    }
    string[] ReadSet(string folder)
    {
        Directory.CreateDirectory(folder);
        return new[] { ReadOne(folder, "", false), ReadOne(folder, "-wal", true) };
    }
    string ReadOne(string folder, string suffix, bool optional)
    {
        var api = LibiMobileDevice.Instance.Afc;
        ulong handle = 0;
        var error = api.afc_file_open(afc, Remote + suffix, AfcFileMode.FopenRdonly, ref handle);
        if (optional && (int)error == 8) return "missing"; // AFC_E_OBJECT_NOT_FOUND
        if ((int)error != 0) throw new IOException("Musikdatenbank" + suffix + " ist über USB nicht lesbar (" + error + "). Das Ergebnis belegt nur diesen Zugriffsfehler, nicht das Fehlen von Favoriten.");
        string path = Path.Combine(folder, "MediaLibrary.sqlitedb" + suffix);
        try
        {
            using var file = File.Create(path);
            byte[] buffer = new byte[256 * 1024];
            long total = 0;
            while (true)
            {
                uint n = 0;
                error = api.afc_file_read(afc, handle, buffer, (uint)buffer.Length, ref n);
                if ((int)error != 0 && (int)error != 14) Check((int)error, "Datenbank lesen"); // EOF
                if (n == 0) break;
                if (n > buffer.Length || (total += n) > 1024L * 1024 * 1024) throw new IOException("Unplausible Datenbankgröße; Lesen beendet.");
                file.Write(buffer, 0, (int)n);
            }
        }
        finally { api.afc_file_close(afc, handle); }
        using var input = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(input));
    }
    public string ProbeScratch() => ScratchProbe.Run(new ScratchTransport(afc), log);

    private sealed class ScratchTransport : IScratchTransport
    {
        readonly AfcClientHandle client;
        public ScratchTransport(AfcClientHandle client) { this.client = client; }
        static void Guard(string path)
        {
            if (!ScratchProbe.Allowed(path)) throw new InvalidOperationException("Zugriff außerhalb der separaten Testdatei gesperrt.");
        }
        public bool Exists(string path)
        {
            Guard(path);
            var code = LibiMobileDevice.Instance.Afc.afc_get_file_info(client, path, out var info);
            if ((int)code == 8) return false;
            Check((int)code, "Testdatei prüfen");
            return true;
        }
        public void WriteNew(string path, byte[] bytes)
        {
            Guard(path);
            if (Exists(path)) throw new IOException("Vorhandene Datei wird nicht überschrieben.");
            var api = LibiMobileDevice.Instance.Afc;
            ulong h = 0;
            Check((int)api.afc_file_open(client, path, AfcFileMode.FopenWronly, ref h), "Separate Testdatei öffnen");
            try
            {
                uint n = 0;
                Check((int)api.afc_file_write(client, h, bytes, (uint)bytes.Length, ref n), "Separate Testdatei schreiben");
                if (n != bytes.Length) throw new IOException("Testdatei nur teilweise geschrieben.");
            }
            finally { api.afc_file_close(client, h); }
        }
        public byte[] Read(string path)
        {
            Guard(path);
            var api = LibiMobileDevice.Instance.Afc;
            ulong h = 0;
            Check((int)api.afc_file_open(client, path, AfcFileMode.FopenRdonly, ref h), "Testdatei zurücklesen");
            try
            {
                using var result = new MemoryStream();
                byte[] data = new byte[256];
                while (true)
                {
                    uint n = 0;
                    var code = api.afc_file_read(client, h, data, (uint)data.Length, ref n);
                    if ((int)code != 0 && (int)code != 14) Check((int)code, "Testdatei lesen");
                    if (n == 0) break;
                    if (n > data.Length || result.Length + n > 4096) throw new IOException("Unplausible Testdatei.");
                    result.Write(data, 0, (int)n);
                }
                return result.ToArray();
            }
            finally { api.afc_file_close(client, h); }
        }
        public void Remove(string path)
        {
            Guard(path);
            Check((int)LibiMobileDevice.Instance.Afc.afc_remove_path(client, path), "Separate Testdatei entfernen");
        }
    }
    public void Dispose() { afc?.Dispose(); lockdown?.Dispose(); device?.Dispose(); }
}
