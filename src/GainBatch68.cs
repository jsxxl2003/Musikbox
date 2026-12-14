using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using System.Collections.Generic;
using System.Text.RegularExpressions;
namespace Musikbox {
 public static partial class BatchGain {
  static string Direct(IList<Song> songs,string exe,string mode,double db,Action check,Action<string> progress,Action<GainProgress> detail=null){
   if(!new[]{"Analyse","Albumanalyse","Track","Album","Undo"}.Contains(mode))throw new ArgumentException("Unbekannte MP3Gain-Aktion.");
   if(!double.IsFinite(db)||db<75||db>105)throw new ArgumentException("Ungültiger Zielpegel.");
   if(!File.Exists(exe))throw new FileNotFoundException("MP3Gain fehlt.",exe);
   var unique=songs.GroupBy(s=>Path.GetFullPath(s.Source),StringComparer.OrdinalIgnoreCase).Select(g=>g.First()).ToArray();
   if(unique.Length==0)throw new ArgumentException("Bitte MP3-Titel auswählen.");
   bool album=mode=="Album"||mode=="Albumanalyse",write=mode!="Analyse"&&mode!="Albumanalyse";
   var groups=album?unique.GroupBy(s=>(s.Album??"")+"\n"+Path.GetDirectoryName(Path.GetFullPath(s.Source)),StringComparer.OrdinalIgnoreCase).Select(g=>g.ToList()):unique.Select(s=>new List<Song>{s});
   string op=mode=="Undo"?"-u":!write?"-s s":(album?"-a":"-r")+" -k -s r -d "+(db-89).ToString("0.0",CultureInfo.InvariantCulture);
   int done=0,failed=0;var report=new StringBuilder();var errors=new StringBuilder();
   foreach(var group in groups){
    check();
    var names=group.Select((s,i)=>i.ToString("D5")+".mp3").ToArray();
    string dir=Path.Combine(Path.GetTempPath(),"MW68-"+Guid.NewGuid().ToString("N"));
    var files=names.Select(n=>Path.Combine(dir,n)).ToArray();
    var originals=group.Select(s=>new FileInfo(s.Source)).ToArray();
    var staged=originals.Select(f=>Path.Combine(f.DirectoryName,".mw-"+Guid.NewGuid().ToString("N")+".tmp")).ToArray();
    int replaced=0;
    try{
     Directory.CreateDirectory(dir);
     for(int i=0;i<group.Count;i++){
      check();var file=originals[i];
      if(!file.Exists||!Ffmpeg.IsMp3(file.FullName))throw new IOException("Keine erreichbare MP3-Datei: "+file.Name);
      if(write&&file.IsReadOnly)throw new IOException("Schreibgeschützt: "+file.Name);
      File.Copy(file.FullName,files[i]);File.SetAttributes(files[i],FileAttributes.Normal);
     }
     string args=op+" -o "+string.Join(" ",names);
     if(args.Length>28000)throw new IOException("Zu viele Titel in einem Album.");
     detail?.Invoke(new GainProgress{Completed=done,Total=unique.Length,File=originals[0].Name,Phase=mode});
     var log=Run(exe,dir,args,check,(line,elapsed)=>{
      var m=Regex.Match(line,@"(\d{1,3})(?:[.,]\d+)?\s*%");
      int idx=Array.FindIndex(names,n=>line.Contains(n));
      detail?.Invoke(new GainProgress{Completed=done,Total=unique.Length,File=originals[Math.Max(0,idx)].Name,Phase=mode,Elapsed=elapsed,Percent=m.Success?Math.Min(100,int.Parse(m.Groups[1].Value)):-1});
     });
     var rows=log.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Select(l=>l.Split('\t')).Where(c=>c.Length>=3 && double.TryParse(c[1],NumberStyles.Float,CultureInfo.InvariantCulture,out _) && double.TryParse(c[2],NumberStyles.Float,CultureInfo.InvariantCulture,out _)).Select(c=>c[0].Trim('"',' ')).ToHashSet(StringComparer.OrdinalIgnoreCase);
     for(int i=0;i<group.Count;i++){
      check();
      if(!rows.Contains(names[i]))throw new IOException("Keine gültige MP3Gain-Ergebniszeile für "+originals[i].Name+"\r\n"+log);
      if(!write)continue;
      
      if(!Gain.Verified(originals[i].FullName,files[i]))throw new IOException("Audio- oder Tag-Prüfung fehlgeschlagen: "+originals[i].Name);
      File.Copy(files[i],staged[i]);
     }
     check();
     if(write){
      try{
       for(int i=0;i<group.Count;i++){
        var now=new FileInfo(originals[i].FullName);
        if(now.Length!=originals[i].Length||now.LastWriteTimeUtc!=originals[i].LastWriteTimeUtc)throw new IOException("Datei wurde zwischenzeitlich geändert: "+now.Name);
        File.Replace(staged[i],now.FullName,staged[i]+".bak");replaced++;
        group[i].PreparedSource=group[i].PreparedProfile=null;
       }
      }catch(Exception cause){
       var recovery=new List<string>();
       for(int i=replaced-1;i>=0;i--){
        try{File.Replace(staged[i]+".bak",originals[i].FullName,null);}
        catch{recovery.Add(staged[i]+".bak");}
       }
       if(recovery.Count>0)throw new IOException(cause.Message+" · Sicherungen prüfen: "+string.Join(", ",recovery));
       throw;
      }
      foreach(string path in staged)try{File.Delete(path+".bak");}catch(IOException){report.AppendLine("Sicherung verblieben: "+path+".bak");}
     }
     for(int i=0;i<names.Length;i++)report.AppendLine(names[i]+" = "+originals[i].Name);
     report.AppendLine(log.Trim());
    }catch(OperationCanceledException){throw;}
    catch(Exception ex){
     failed+=group.Count;
     errors.AppendLine(string.Join(", ",originals.Select(f=>f.Name))+" · "+ex.Message);
    }finally{
     foreach(var path in staged.Concat(files))try{File.Delete(path);}catch{}
     try{Directory.Delete(dir);}catch{}
    }
    done+=group.Count;
    progress?.Invoke(done+" / "+unique.Length+" geprüft");
    detail?.Invoke(new GainProgress{Completed=done,Total=unique.Length,File=originals.Last().Name,Phase=mode});
   }
   string summary=(done-failed)+" / "+done+" Dateien abgeschlossen";
   if(failed>0)throw new IOException(summary+" · "+failed+" nicht verarbeitet\r\n"+errors);
   return summary+"\r\n"+report;
  }
 }
}
