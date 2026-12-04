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
    internal byte[] ReadSmall(string path, int max = 1024*1024)
    {
        if(path!="/iTunes_Control/iTunes/iTunesPrefs" && path!="/iTunes_Control/iTunes/iTunesPrefs.plist" && path!="/iTunes_Control/Artwork/ArtworkDB" && !Pl.IsArtworkReadPath(path) && !Pl.IsSyncPath(path))throw new IOException("Test-Lesepfad unzulässig.");
        var api=LibiMobileDevice.Instance.Afc;ulong h=0;Check((int)api.afc_file_open(afc,path,AfcFileMode.FopenRdonly,ref h),"Sync-Datei lesen");
        try
        {
            using var result=new MemoryStream();var bytes=new byte[65536];
            while(true){uint n=0;var code=api.afc_file_read(afc,h,bytes,(uint)bytes.Length,ref n);if((int)code!=0&&(int)code!=14)Check((int)code,"Sync-Datei lesen");if(n==0)break;if(n>bytes.Length||result.Length+n>max)throw new IOException("Sync-Datei zu groß.");result.Write(bytes,0,(int)n);}return result.ToArray();
        }
        finally{api.afc_file_close(afc,h);}
    }
    void Stage(string path,byte[] bytes)
    {
        if(!Pl.IsSyncPath(path)&&!Pl.IsArtworkStagingPath(path))throw new IOException("Sync-Schreibpfad gesperrt.");
        var api=LibiMobileDevice.Instance.Afc;
        var exists=api.afc_get_file_info(afc,path,out _);if((int)exists!=8)throw new IOException("Sync-Datei bereits vorhanden oder Status unklar. Kein Überschreiben.");
        ulong h=0;Check((int)api.afc_file_open(afc,path,AfcFileMode.FopenWronly,ref h),"Sync-Testdatei anlegen");
        try{uint n=0;Check((int)api.afc_file_write(afc,h,bytes,(uint)bytes.Length,ref n),"Sync-Testdatei schreiben");if(n!=bytes.Length)throw new IOException("Sync-Datei unvollständig.");}
        finally{api.afc_file_close(afc,h);}
        if(!ReadSmall(path,32*1024*1024).SequenceEqual(bytes))throw new IOException("Sync-Datei nicht bytegenau übertragen.");
    }
    static System.Xml.Linq.XElement Frame(string command, System.Xml.Linq.XElement parameters=null,int session=2) => parameters==null ? Pl.D(("Session",Pl.N(session)),("Command",Pl.S(command))) : Pl.D(("Session",Pl.N(session)),("Command",Pl.S(command)),("Params",parameters));
    public void SendFavorite(TrialPlan plan)
    {
        if(plan is Mp3Plan mp3&&!mp3.Existing){EnsureAbsent("/"+mp3.Destination);EnsureAbsent("/Airlock/Media/"+mp3.Sync);EnsureAbsent("/Airlock/Media/"+mp3.Sync+".mp3");}
        if(plan is Mp3BatchPlan batch)foreach(var audio in batch.Tracks){EnsureAbsent("/"+audio.Destination);EnsureAbsent("/Airlock/Media/"+audio.Sync);EnsureAbsent("/Airlock/Media/"+audio.Sync+".mp3");}
        byte[] raw=ReadSmall("/iTunes_Control/iTunes/iTunesPrefs");
        if(!ReadSmall("/iTunes_Control/iTunes/iTunesPrefs").SequenceEqual(raw))throw new IOException("Bibliothekseinstellungen ändern sich. Test gestoppt.");
        string library=FixedHostSign.LibraryId(raw);
        var api=LibiMobileDevice.Instance.Afc;
        using var wire=new AtcWire(device,lockdown,log);
        wire.Send(Frame("Ping",session:1));bool pong=false,capable=false,allowed=false;
        for(int i=0;i<64 && !(pong&&capable&&allowed);i++)
        {
            var frame=wire.Receive();string name=Pl.Get(frame,"Command").Value;
            if(name=="Pong")pong=true;
            else if(name=="Capabilities")
            {
                var info=Pl.Get(Pl.Get(frame,"Params"),"GrappaSupportInfo");
                if(Pl.Get(info,"version").Value!="1" || Pl.Get(info,"protocolVersion").Value!="1" || Pl.Get(info,"deviceType").Value!="0")throw new IOException("Unbekannte ATC-Protokollversion.");capable=true;
            }
            else if(name=="SyncAllowed")
            {
                var p=Pl.Get(frame,"Params");
                if(Pl.Get(p,"ManualSync").Name!="true" || Pl.Get(p,"DataProtected").Name!="false" || Pl.Get(p,"DisabledAssetTypes").Elements().Any(v=>v.Value=="Music"))throw new IOException("iPhone erlaubt derzeit keinen manuellen Musik-Sync.");allowed=true;
            }
            else if(name!="InstalledAssets" && name!="AssetMetrics")throw new IOException("Unerwartete ATC-Antwort vor dem Test: "+name);
        }
        if(!(pong&&capable&&allowed))throw new IOException("ATC-Handshake unvollständig.");
        var host=Pl.D(("Type",Pl.S("iTunes")),("Version",Pl.S("13.2.4.123")),("WindowsOSVersion",Pl.S("10.0")),("SyncHostName",Pl.S("Musikbox-Werkstatt Favoritentest")),("LibraryID",Pl.S(library)),("SyncedDataclasses",Pl.A("Media")),("SyncedAssetTypes",Pl.A("Music")),("Wakeable",Pl.N(0)),("Grappa",Pl.B(FixedHostSign.Request)));
        // Only the Media dataclass is requested: no book, keybag, voice memo or Reset sync.
        wire.Send(Frame("RequestingSync",Pl.D(("Dataclasses",Pl.A("Media")),("DataclassAnchors",Pl.D(("Media",Pl.S(plan.Anchor.ToString())))),("HostInfo",host))));
        byte[] reply=null;
        for(int i=0;i<64;i++)
        {
            var f=wire.Receive();string name=Pl.Get(f,"Command").Value;
            if(name=="ReadyForSync")
            {
                if(Pl.Get(f,"Session").Value!="2")throw new IOException("Falsche ATC-Sitzung.");var p=Pl.Get(f,"Params");
                if(Pl.Get(Pl.Get(p,"DataclassAnchors"),"Media").Value!=plan.Anchor.ToString())throw new IOException("iPhone-Sync-Stand hat sich geändert. Kein Test übertragen.");
                reply=Convert.FromBase64String(Pl.Get(Pl.Get(p,"DeviceInfo"),"Grappa").Value);break;
            }
            if(name=="SyncFailed")throw new IOException("iPhone hat den Sync abgelehnt: "+Pl.Get(f,"Params").ToString());
            if(name!="SyncAllowed" && name!="InstalledAssets" && name!="AssetMetrics")throw new IOException("Unerwartete ATC-Antwort: "+name);
        }
        if(reply==null)throw new IOException("Keine aktuelle ReadyForSync-Antwort.");
        foreach(string dir in new[]{"/iTunes_Control/Sync","/iTunes_Control/Sync/Media"})
        {var code=api.afc_get_file_info(afc,dir,out _);if((int)code==8)Check((int)api.afc_make_directory(afc,dir),"Sync-Ordner anlegen");else Check((int)code,"Sync-Ordner prüfen");}
        Check((int)api.afc_read_directory(afc,"/iTunes_Control/Sync/Media",out var entries),"Sync-Staging prüfen");
        log("Sync-Staging: "+string.Join(", ",entries.Where(n=>n.StartsWith("Sync_",StringComparison.Ordinal)).Take(20)));
        string stagePath="/iTunes_Control/Sync/Media/"+Pl.FreeSyncName(entries);
        byte[] operation=Pl.Encode(plan.Operations());byte[] signature=FixedHostSign.Sign(reply,operation);
        Stage(stagePath,operation);Stage(stagePath+".cig",signature);
        log(plan is Mp3Plan?"MP3-Import bereitgestellt.":plan is CoverPlan?"Coveraktualisierung bereitgestellt.":"Favoritenänderungen bereitgestellt.");
        wire.Send(Frame("FinishedSyncingMetadata",Pl.D(("DataclassAnchors",Pl.D(("Media",Pl.S((plan.Anchor+1).ToString())))),("SyncTypes",Pl.D(("Media",Pl.N(1)))))));
        var completedMp3s=new HashSet<long>();
        for(int i=0;i<(plan is Mp3BatchPlan?8192:128);i++)
        {
            var f=wire.Receive();string name=Pl.Get(f,"Command").Value;
            if(name=="Ping"){wire.Send(Frame("Pong"));continue;}
            if(name=="SyncFinished"){if(Pl.Get(f,"Session").Value!="2")throw new IOException("Falsche Sync-Abschlusssitzung.");log("Synchronisationsdienst meldet Abschluss. Ergebnis wird jetzt zurückgelesen.");return;}
            if(name=="SyncFailed")throw new IOException("iPhone meldet Sync-Fehler: "+Pl.Get(f,"Params").ToString());
            if(name=="AssetManifest"){if(plan is Mp3BatchPlan group){foreach(var response in group.Respond(f,audio=>{log("Titel "+(group.Tracks.IndexOf(audio)+1)+" / "+group.Tracks.Count+" · "+audio.Request.Artist+" – "+audio.Request.Title);if(audio.WantsAudio){SendAudioFile(audio);audio.Sent=true;}if(audio.WantsCover){SendCoverFile(audio.Sync,audio.Cover.Jpeg);audio.Cover.ImageSent=true;}})){wire.Send(response);if(Pl.Get(response,"Command").Value=="FileComplete"&&long.TryParse(Pl.Get(Pl.Get(response,"Params"),"AssetID").Value,out long id)){var done=group.Tracks.SingleOrDefault(t=>t.Sync==id);if(done!=null&&done.Sent&&(done.Cover==null||done.Cover.ImageSent)&&completedMp3s.Add(id))log("Dateifortschritt: "+completedMp3s.Count+" / "+group.Tracks.Count);}}}else if(plan is Mp3Plan audio){var responses=audio.ManifestResponses(f);if(audio.WantsAudio){SendAudioFile(audio);audio.Sent=true;}if(audio.WantsCover){SendCoverFile(audio.Sync,audio.Cover.Jpeg);audio.Cover.ImageSent=true;}foreach(var response in responses)wire.Send(response);}else if(plan is CoverPlan cover){var responses=cover.ManifestResponses(f);SendCoverFile(cover.Sync,cover.Jpeg);cover.ImageSent=true;foreach(var response in responses)wire.Send(response);}else foreach(var replyFrame in Pl.DeclineAncillary(f,plan.KnownAssetIds,log))wire.Send(replyFrame);continue;}
            if(name!="Progress"&&name!="AssetMetrics"&&name!="InstalledAssets"&&name!="SyncAllowed")throw new IOException("Unerwartete ATC-Nachricht: "+name);
        }
        throw new IOException("Kein eindeutiger Sync-Abschluss. Keine automatische Wiederholung.");
    }
    internal void EnsureAbsent(string path){var code=LibiMobileDevice.Instance.Afc.afc_get_file_info(afc,path,out _);if((int)code!=8)throw new IOException("Dateiziel bereits vorhanden oder nicht sicher prüfbar. Kein Überschreiben.");}
    internal byte[] ReadAudioHash(string path,long expected){
        if(!Mp3Paths.ReadAllowed(path))throw new IOException("Audio-Lesepfad gesperrt.");var api=LibiMobileDevice.Instance.Afc;ulong h=0;Check((int)api.afc_file_open(afc,path,AfcFileMode.FopenRdonly,ref h),"MP3 zurücklesen");
        try{using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);var buffer=new byte[256*1024];long total=0;while(true){uint n=0;var error=api.afc_file_read(afc,h,buffer,(uint)buffer.Length,ref n);if((int)error!=0&&(int)error!=14)Check((int)error,"MP3 zurücklesen");if(n==0)break;if(n>buffer.Length||(total+=n)>expected)throw new IOException("MP3-Länge stimmt nicht.");hash.AppendData(buffer,0,(int)n);}if(total!=expected)throw new IOException("MP3 unvollständig.");return hash.GetHashAndReset();}finally{api.afc_file_close(afc,h);}
    }
    void SendAudioFile(Mp3Plan plan){
        string staged="/Airlock/Media/"+plan.Sync+".mp3",bare="/Airlock/Media/"+plan.Sync;
        if(!Mp3Paths.StagingAllowed(staged)||!Mp3Paths.StagingAllowed(bare)||!Mp3Paths.ReadAllowed("/"+plan.Destination))throw new IOException("MP3-Zielpfad gesperrt.");EnsureAbsent(staged);EnsureAbsent(bare);EnsureAbsent("/"+plan.Destination);
        var api=LibiMobileDevice.Instance.Afc;ulong h=0;using var source=new FileStream(plan.Request.Source,FileMode.Open,FileAccess.Read,FileShare.Read);if(source.Length!=plan.Size||!SHA256.HashData(source).SequenceEqual(plan.Hash))throw new IOException("MP3-Quelle wurde geändert.");source.Position=0;
        Check((int)api.afc_file_open(afc,staged,AfcFileMode.FopenWronly,ref h),"Neue MP3 bereitstellen");
        try{var buffer=new byte[256*1024];int read;long total=0;while((read=source.Read(buffer,0,buffer.Length))>0){int offset=0;while(offset<read){var part=buffer.AsSpan(offset,read-offset).ToArray();uint n=0;Check((int)api.afc_file_write(afc,h,part,(uint)part.Length,ref n),"MP3 übertragen");if(n==0||n>part.Length)throw new IOException("MP3-Schreibvorgang unvollständig.");offset+=(int)n;}total+=read;log("MP3 übertragen: "+total+" / "+plan.Size+" Bytes");}}finally{api.afc_file_close(afc,h);}
        if(!ReadAudioHash(staged,plan.Size).SequenceEqual(plan.Hash))throw new IOException("MP3-Staging nicht bytegenau.");EnsureAbsent(bare);EnsureAbsent("/"+plan.Destination);Check((int)api.afc_rename_path(afc,staged,bare),"MP3 für iPhone freigeben");log("MP3 geschrieben und bytegenau zurückgelesen.");
    }
    public byte[] ReadSavedArtworkDb()
    {
        const string path="/iTunes_Control/Artwork/ArtworkDB";
        var code=LibiMobileDevice.Instance.Afc.afc_get_file_info(afc,path,out _);if((int)code==8)return null;Check((int)code,"ArtworkDB prüfen");
        var bytes=ReadSmall(path,32*1024*1024);if(!ReadSmall(path,32*1024*1024).SequenceEqual(bytes))throw new IOException("Cover-Verzeichnis änderte sich während des Lesens.");return bytes;
    }
    void SendCoverFile(long sync,byte[] jpeg)
    {
        var api=LibiMobileDevice.Instance.Afc;const string dir="/Airlock/Media/Artwork";
        var code=api.afc_get_file_info(afc,dir,out _);if((int)code==8)Check((int)api.afc_make_directory(afc,dir),"Cover-Übergabeordner anlegen");else Check((int)code,"Cover-Übergabeordner prüfen");
        string path=dir+"/"+sync.ToString(System.Globalization.CultureInfo.InvariantCulture);
        Stage(path,jpeg);log("Cover geschrieben und bytegenau zurückgelesen ("+jpeg.Length+" Bytes).");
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
