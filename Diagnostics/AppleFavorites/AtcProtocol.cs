// Wire format, fixed-host signing and identity layout independently implemented from
// fbiba/rustunes, MIT, revision 70f7da82c0dc6c457d24e104a37ebae380c2e697.
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using iMobileDevice;
using iMobileDevice.iDevice;
using iMobileDevice.Lockdown;

namespace AppleFavorites;
internal static class Pl
{
    [DllImport("plist", CallingConvention = CallingConvention.Cdecl)] static extern void plist_from_xml(byte[] xml, uint length, out IntPtr node);
    [DllImport("plist", CallingConvention = CallingConvention.Cdecl)] static extern void plist_from_bin(byte[] bin, uint length, out IntPtr node);
    [DllImport("plist", CallingConvention = CallingConvention.Cdecl)] static extern void plist_to_bin(IntPtr node, out IntPtr bin, out uint length);
    [DllImport("plist", CallingConvention = CallingConvention.Cdecl)] static extern void plist_to_xml(IntPtr node, out IntPtr xml, out uint length);
    [DllImport("plist", CallingConvention = CallingConvention.Cdecl)] static extern void plist_free(IntPtr node);
    [DllImport("plist", CallingConvention = CallingConvention.Cdecl)] static extern void plist_to_bin_free(IntPtr data);
    [DllImport("plist", CallingConvention = CallingConvention.Cdecl)] static extern void plist_to_xml_free(IntPtr data);
    public static bool IsArtworkStagingPath(string path)
    {
        const string prefix="/Airlock/Media/Artwork/";if(path==null||!path.StartsWith(prefix,StringComparison.Ordinal))return false;
        string id=path.Substring(prefix.Length);return long.TryParse(id,out var n)&&n!=0&&n.ToString(System.Globalization.CultureInfo.InvariantCulture)==id;
    }
    public static bool IsArtworkReadPath(string path) => IsArtworkStagingPath(path)||(path!=null&&System.Text.RegularExpressions.Regex.IsMatch(path,@"^/iTunes_Control/iTunes/Artwork/Originals/[0-9a-f]{2}/[0-9a-f]{38}$"));
    public static bool IsSyncPath(string path) => path != null && System.Text.RegularExpressions.Regex.IsMatch(path, @"^/iTunes_Control/Sync/Media/Sync_[0-9A-F]{8}\.plist(?:\.cig)?$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    public static string FreeSyncName(IEnumerable<string> names)
    {
        var existing=new HashSet<string>(names,StringComparer.Ordinal);
        if(existing.Any(n=>n.StartsWith("Sync_",StringComparison.Ordinal)&&n.EndsWith(".plist",StringComparison.Ordinal))) throw new IOException("Sync-Staging enthält noch eine aktive Metadatendatei. Kein Überschreiben.");
        for(int i=0;i<500;i++){string name="Sync_"+i.ToString("X8")+".plist";if(!existing.Contains(name)&&!existing.Contains(name+".cig"))return name;}
        throw new IOException("Kein freier Sync-Dateiname verfügbar.");
    }
    public static XElement[] DeclineAncillary(XElement frame,HashSet<string> known,Action<string> log)
    {
        var manifest=Get(Get(frame,"Params"),"AssetManifest");
        var children=manifest.Elements().ToArray();
        if(children.Length!=2 || children[0].Name!="key" || children[0].Value!="Media" || children[1].Name!="array")throw new IOException("Unbekannter Inhalt der Dateianforderung.");
        var entries=children[1].Elements().ToArray();if(entries.Length>1024)throw new IOException("Zu viele Dateianforderungen.");
        var ids=new HashSet<string>(StringComparer.Ordinal);var messages=new List<XElement>();
        foreach(var entry in entries)
        {
            string id=Get(entry,"AssetID").Value;string parts=Get(Get(entry,"Variant"),"AssetParts").Value;
            log("Zusatzanforderung: AssetID="+id+", Teile="+parts);
            if(!known.Contains(id)||!ids.Add(id)||Get(entry,"AssetType").Value!="Music"||Get(entry,"IsDownload").Name!="true"||(parts!="2"&&parts!="4"))throw new IOException("Unbekannte oder Audio-Dateianforderung; keine automatische Dateiantwort.");
            var parameters=D(("AssetID",S(id)),("Dataclass",S("Media")),("ErrorCode",N(16)),("ErrorIsVisible",new XElement("false")));
            messages.Add(D(("Session",N(2)),("Command",S("FileError")),("Params",parameters)));
        }
        return messages.ToArray();
    }
    public static XElement S(string s) => new("string", s);
    public static XElement N(long n) => new("integer", n);
    public static XElement B(byte[] b) => new("data", Convert.ToBase64String(b));
    public static XElement A(params string[] s) => new("array", s.Select(S));
    public static XElement D(params (string Key, XElement Value)[] pairs) => new("dict", pairs.SelectMany(p => new[] { new XElement("key", p.Key), p.Value }));
    public static XElement Get(XElement d, string key)
    {
        if (d?.Name != "dict") throw new IOException("ATC-Wörterbuch erwartet.");
        var list = d.Elements().ToList();
        if (list.Count % 2 != 0) throw new IOException("ATC-Wörterbuch unvollständig.");
        XElement result = null;
        for (int i = 0; i < list.Count; i += 2)
        {
            if (list[i].Name != "key") throw new IOException("Ungültiger ATC-Schlüssel.");
            if (list[i].Value == key) { if (result != null) throw new IOException("Doppelter ATC-Schlüssel."); result = list[i + 1]; }
        }
        return result ?? throw new IOException("ATC-Feld fehlt: " + key);
    }
    public static byte[] Encode(XElement value)
    {
        var xml = Encoding.UTF8.GetBytes(new XElement("plist", new XAttribute("version", "1.0"), value).ToString(SaveOptions.DisableFormatting));
        plist_from_xml(xml, (uint)xml.Length, out var node);
        if (node == IntPtr.Zero) throw new IOException("Plist-Erstellung fehlgeschlagen.");
        try
        {
            plist_to_bin(node, out var data, out uint length);
            try { if (data == IntPtr.Zero || length > 4 * 1024 * 1024) throw new IOException("Plist-Größe ungültig."); var bytes = new byte[length]; Marshal.Copy(data, bytes, 0, bytes.Length); return bytes; }
            finally { if (data != IntPtr.Zero) plist_to_bin_free(data); }
        }
        finally { plist_free(node); }
    }
    public static XElement Decode(byte[] bytes)
    {
        if (bytes.Length == 0 || bytes.Length > 16 * 1024 * 1024) throw new IOException("Plist-Größe ungültig.");
        IntPtr node;
        if (bytes.AsSpan().StartsWith("bplist"u8)) plist_from_bin(bytes, (uint)bytes.Length, out node);
        else plist_from_xml(bytes, (uint)bytes.Length, out node);
        if (node == IntPtr.Zero) throw new IOException("Plist nicht lesbar.");
        try
        {
            plist_to_xml(node, out var text, out uint length);
            try
            {
                if (text == IntPtr.Zero || length > 32 * 1024 * 1024) throw new IOException("XML-Größe ungültig.");
                var xml = new byte[length]; Marshal.Copy(text, xml, 0, xml.Length);
                using var stream = new MemoryStream(xml);
                using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null });
                return XDocument.Load(reader).Root?.Elements().Single() ?? throw new IOException("Plist ohne Inhalt.");
            }
            finally { if (text != IntPtr.Zero) plist_to_xml_free(text); }
        }
        finally { plist_free(node); }
    }
}
internal static class FixedHostSign
{
    public static readonly byte[] Request = Convert.FromHexString("0101111111111111111111111111111111110440BC2785E0DBF166361E07980A5EA48DBA95B3B8EA265D62AEFEA51BB7B190E0B77126290AD39BB13FECC08C25A9561C517AC11E64905DA029E61BDFD0BA22C313");
    public static byte[] Sign(byte[] reply, byte[] payload)
    {
        if (reply.Length != 83 || reply[0] != 1 || reply[1] != 1 || reply[18] != 64 || payload.Length == 0 || payload.Length > 4 * 1024 * 1024) throw new IOException("Nicht unterstützte ATC-Signatursitzung.");
        using var aes = Aes.Create(); aes.Key = Enumerable.Repeat((byte)0x95, 16).ToArray(); aes.Padding = PaddingMode.None;
        byte[] decoded = aes.DecryptCbc(reply.AsSpan(19,64), reply.AsSpan(2,16), PaddingMode.None);
        var mask = Convert.FromHexString("C6C7C4C5CACBC8C9CECFCCCDB2B3B0B1");
        var key = new byte[16];
        for (int i = 0; i < 16; i++) key[i] = (byte)(decoded[1+i] ^ decoded[39+i] ^ mask[i]);
        aes.Key = Convert.FromHexString("7776EB98AB6CE602E8E892E41BA7E915");
        key = aes.EncryptEcb(key, PaddingMode.None);
        using var hmac = new HMACSHA1(key);
        var hash = hmac.ComputeHash(payload); var tag = Convert.FromHexString("F9FAFBFCFDFEFFF0F1F2F3F4F5F6F7E8E9EAEBEC");
        var signature = new byte[21]; signature[0] = 1;
        for (int i=0;i<20;i++) signature[i+1] = (byte)(hash[i] ^ decoded[18+i] ^ tag[i]);
        CryptographicOperations.ZeroMemory(key); CryptographicOperations.ZeroMemory(decoded);
        return signature;
    }
    public static string LibraryId(byte[] raw)
    {
        if (!raw.AsSpan().StartsWith("frpd"u8)) raw = Convert.FromBase64String(Pl.Get(Pl.Decode(raw), "iPodPrefs").Value);
        if (raw.Length != 1232 || !raw.AsSpan().StartsWith("frpd"u8) || BitConverter.ToUInt16(raw,4)!=1 || BitConverter.ToUInt16(raw,6)!=25 || raw[8]!=1) throw new IOException("Bestehende Bibliotheksidentität nicht eindeutig lesbar. Kein Sync-Versuch.");
        ulong a=BitConverter.ToUInt64(raw,12),b=BitConverter.ToUInt64(raw,20);
        if(a==0 || b==0 || a==b) throw new IOException("Bestehende Bibliotheksidentität ungültig.");
        return (a^b).ToString("X16");
    }
}
internal sealed class AtcWire : IDisposable
{
    readonly iDeviceConnectionHandle connection;
    readonly LockdownServiceDescriptorHandle service;
    readonly Action<string> log;
    readonly DateTime deadline = DateTime.UtcNow.AddSeconds(60);
    int frames;
    public AtcWire(iDeviceHandle device, LockdownClientHandle lockdown, Action<string> log)
    {
        this.log=log;
        Check((int)LibiMobileDevice.Instance.Lockdown.lockdownd_start_service(lockdown,"com.apple.atc",out service),"ATC-Dienst starten");
        var ptr=service.DangerousGetHandle(); ushort port=(ushort)Marshal.ReadInt16(ptr); bool ssl=Marshal.ReadByte(ptr,2)!=0;
        try
        {
            Check((int)LibiMobileDevice.Instance.iDevice.idevice_connect(device,port,out connection),"ATC-Verbindung");
            if(ssl) Check((int)LibiMobileDevice.Instance.iDevice.idevice_connection_enable_ssl(connection),"ATC-TLS");
        }
        catch { connection?.Dispose();service.Dispose();throw; }
    }
    static void Check(int c,string text) { if(c!=0)throw new IOException(text+": Gerätefehler "+c); }
    public void Send(XElement frame)
    {
        var bin=Pl.Encode(frame); var bytes=new byte[bin.Length+4]; BitConverter.GetBytes(bin.Length).CopyTo(bytes,0);bin.CopyTo(bytes,4);
        int offset=0;
        while(offset<bytes.Length)
        {
            if(DateTime.UtcNow>deadline)throw new TimeoutException("ATC-Zeitlimit");
            byte[] part=bytes.AsSpan(offset).ToArray();uint sent=0;
            Check((int)LibiMobileDevice.Instance.iDevice.idevice_connection_send(connection,part,(uint)part.Length,ref sent),"ATC senden");
            if(sent==0||sent>part.Length)throw new IOException("ATC-Sendefehler"); offset+=(int)sent;
        }
        log("ATC gesendet: "+Pl.Get(frame,"Command").Value);
    }
    byte[] Read(int size)
    {
        byte[] result=new byte[size];int offset=0;
        while(offset<size)
        {
            if(DateTime.UtcNow>deadline)throw new TimeoutException("ATC-Zeitlimit");
            byte[] part=new byte[size-offset];uint n=0;
            var code=LibiMobileDevice.Instance.iDevice.idevice_connection_receive_timeout(connection,part,(uint)part.Length,ref n,2000);
            if((int)code==-7 && n==0)continue;
            Check((int)code,"ATC empfangen");
            if(n==0||n>part.Length)throw new IOException("ATC-Verbindung beendet");part.AsSpan(0,(int)n).CopyTo(result.AsSpan(offset));offset+=(int)n;
        }
        return result;
    }
    public XElement Receive()
    {
        if(++frames>256)throw new IOException("ATC-Nachrichtenlimit");
        int size=BitConverter.ToInt32(Read(4));if(size<=0||size>16*1024*1024)throw new IOException("ATC-Rahmengröße ungültig");
        var frame=Pl.Decode(Read(size)); log("ATC empfangen: "+Pl.Get(frame,"Command").Value);return frame;
    }
    public void Dispose() { connection?.Dispose();service?.Dispose(); }
}
