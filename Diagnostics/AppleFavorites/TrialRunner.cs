using System.Text;
using System.Text.Json;

namespace AppleFavorites;
internal static class TrialRunner
{
    public static int Run(string folder,int desired,bool allowRecentReset=false)
    {
        Directory.CreateDirectory(folder);
        void Log(string s)=>File.AppendAllText(Path.Combine(folder,"Protokoll.txt"),DateTime.Now.ToString("HH:mm:ss")+"  "+s+"\r\n",Encoding.UTF8);
        string work=Path.Combine(folder,"Lokale-Datenbankkopien");
        string outcome="Test nicht abgeschlossen.";int exit=1;
        try
        {
            Log("Apple-Favoritentest 0.4: einzelner Titel Amber Phoenix – Wildfire Heart. Gewünschter Status="+desired);
            using var reader=new DeviceReader(Log);reader.Connect();
            string before=reader.Capture(Path.Combine(work,"Vorher"));
            var plan=TrialPlan.Read(before,desired,allowRecentReset);
            Log("Kurzfristige PC-Sync-Zähler bei "+plan.RecentRows+" Titeln; ausdrückliche Freigabe="+allowRecentReset+". Gesamt-Abspielzahlen werden nicht verändert und nachgeprüft.");
            File.WriteAllText(Path.Combine(folder,"Vorher-Musikstatus.json"),JsonSerializer.Serialize(Report.Analyze(before,reader.DeviceToken),Report.Json),Encoding.UTF8);
            if(plan.Before==desired){outcome="KEINE ÄNDERUNG ERFORDERLICH: Testtitel hat bereits den gewünschten Status "+desired+". Kein Synchronisationsversuch ausgeführt.";exit=0;}
            else
            {
                // Keep the original stable DB + WAL locally before any request. Never send a DB back.
                string backup=Path.Combine(Path.GetDirectoryName(folder),"Sicherungen",Path.GetFileName(folder));Directory.CreateDirectory(backup);
                foreach(string name in new[]{"MediaLibrary.sqlitedb","MediaLibrary.sqlitedb-wal"})
                {string p=Path.Combine(Path.GetDirectoryName(before),name);if(File.Exists(p))File.Copy(p,Path.Combine(backup,name),false);}
                Log("Vorher-Sicherung lokal gespeichert. Originaldatenbank wird nicht hochgeladen oder ersetzt.");
                string transfer;
                try {reader.SendFavorite(plan);transfer="Synchronisationsdienst meldete Abschluss.";}
                catch(Exception e){transfer="Synchronisationsversuch beendet: "+e.GetType().Name+": "+e.Message;Log(transfer);}
                // Never infer success from a service acknowledgement; even a failed reply needs a fresh read.
                Log("iPhone-Zustand erneut auslesen…");
                string after=reader.Capture(Path.Combine(work,"Nachher"));
                File.WriteAllText(Path.Combine(folder,"Nachher-Musikstatus.json"),JsonSerializer.Serialize(Report.Analyze(after,reader.DeviceToken),Report.Json),Encoding.UTF8);
                string verdict=plan.Verify(before,after);
                outcome=transfer+"\r\n"+verdict;
                if(verdict.StartsWith("BESTÄTIGT",StringComparison.Ordinal))exit=0;
                string postBackup=Path.Combine(backup,"Nachher");Directory.CreateDirectory(postBackup);
                foreach(string name in new[]{"MediaLibrary.sqlitedb","MediaLibrary.sqlitedb-wal"})
                {string p=Path.Combine(Path.GetDirectoryName(after),name);if(File.Exists(p))File.Copy(p,Path.Combine(postBackup,name),false);}
            }
        }
        catch(Exception e){outcome=e.GetType().Name+": "+e.Message+"\r\nKein Erfolg bestätigt. Keine automatische Wiederholung. Bitte Ergebnis-ZIP zurückgeben.";}
        finally
        {
            Log(outcome);
            File.WriteAllText(Path.Combine(folder,"Bericht.txt"),"APPLE-FAVORITENTEST 0.4.0\r\n"+outcome+"\r\n\r\nDer Test sendet höchstens eine update_track-Operation für Wildfire Heart von Amber Phoenix. Kein Reset, kein Import, keine Löschung, kein Ersetzen der Musikdatenbank.\r\nDer ZIP-Bericht enthält ausgewählte Musikdaten, keine vollständigen Datenbanken und keine Musikdateien. Sicherungen bleiben lokal im Ergebnisordner.\r\n",Encoding.UTF8);
            try{if(Directory.Exists(work))Directory.Delete(work,true);}catch{}
            Report.Package(folder);
        }
        return exit;
    }
}
