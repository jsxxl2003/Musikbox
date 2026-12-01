using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Security.Cryptography;
namespace Musikbox {
 public sealed class FileTagAction {
  sealed class Entry {public string Before,After,OldCopy,NewCopy,OldHash,NewHash;public Dictionary<string,string> OldTags,NewTags;}
  readonly List<Entry> entries=new List<Entry>();public readonly string Id=Guid.NewGuid().ToString("N");bool applied,commitAttempted;
  static string Hash(string path){using(var file=File.OpenRead(path))using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(file));}
  public static FileTagAction Apply(IList<TagChange> changes,string backupRoot,Action check=null,Action<int,int,string> progress=null){using(MediaFileAccess.Enter()){
   TagConversion.Validate(changes);var action=new FileTagAction();var touched=new List<TagChange>();var backups=new Dictionary<TagChange,string>();string transaction=Path.Combine(backupRoot,"Transaction-"+action.Id);
   // Check the complete selection before changing the first file.
   int completed=0,total=changes.Count*4;
   foreach(var c in changes){progress?.Invoke(completed,total,"Datei prüfen · "+Path.GetFileName(c.Source));MediaFileAccess.CheckWritable(c.Source,check);completed++;}
   try{
    foreach(var c in changes){check?.Invoke();progress?.Invoke(completed,total,"Sicherung · "+Path.GetFileName(c.Source));completed++;if(c.Fields.Count>0||c.ArtworkPath!=null){Directory.CreateDirectory(transaction);string copy=Path.Combine(transaction,backups.Count.ToString()+".original");File.Copy(c.Source,copy);backups[c]=copy;}}
    foreach(var c in changes){check?.Invoke();progress?.Invoke(completed,total,"Tags schreiben · Datei "+(completed-changes.Count*2+1)+" / "+changes.Count+" · "+Path.GetFileName(c.Source));completed++;var previous=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);if(c.Fields.Count>0){var existing=TagFields.Read(c.Source);foreach(var field in c.Fields)previous[field.Key]=existing.ContainsKey(field.Key)?existing[field.Key]:"";}
     touched.Add(c);
     if(c.Fields.Count>0)MediaFileAccess.Retry(()=>{TagFields.Write(c.Source,c.Fields);TagFields.Verify(c.Source,c.Fields);},check);
     if(c.ArtworkPath!=null)MediaFileAccess.Retry(()=>EmbeddedArtwork.Write(c.Source,c.ArtworkPath,c.AppendArtwork),check);
     if(!String.Equals(c.Source,c.Target,StringComparison.OrdinalIgnoreCase))MediaFileAccess.Retry(()=>File.Move(c.Source,c.Target),check);
     action.entries.Add(new Entry{Before=c.Source,After=c.Target,OldTags=previous,NewTags=new Dictionary<string,string>(c.Fields,StringComparer.OrdinalIgnoreCase)});
    }
    // Validate all results before modifying any Song reference.
    foreach(var c in changes){check?.Invoke();progress?.Invoke(completed,total,"Ergebnis prüfen · "+Path.GetFileName(c.Target));MediaMetadata.Read(c.Target);completed++;}progress?.Invoke(total,total,"Tags gespeichert");
   }catch(Exception failure){var rollbackErrors=new List<string>();foreach(var c in touched.AsEnumerable().Reverse()){try{
      if(!String.Equals(c.Source,c.Target,StringComparison.OrdinalIgnoreCase)&&File.Exists(c.Target)&&!File.Exists(c.Source))MediaFileAccess.Retry(()=>File.Move(c.Target,c.Source));
      if(backups.TryGetValue(c,out var copy))MediaFileAccess.Retry(()=>File.Copy(copy,c.Source,true));
     }catch(Exception rollback){rollbackErrors.Add(c.Source+": "+rollback.Message);}}
    if(rollbackErrors.Count>0)throw new IOException("Dateiaktion fehlgeschlagen. Sicherungen bleiben unter "+transaction+" erhalten.\n"+String.Join("\n",rollbackErrors),failure);
    try{if(Directory.Exists(transaction))Directory.Delete(transaction,true);}catch{}
    throw;
   }
   try{if(Directory.Exists(transaction))Directory.Delete(transaction,true);}catch{}
   action.applied=true;foreach(var c in changes){c.Song.Source=c.Target;if(c.Song.PendingTags!=null)foreach(string key in c.Fields.Keys)c.Song.PendingTags.Remove(key);if(c.ArtworkPath!=null)c.Song.Artwork=null;var read=MediaMetadata.Read(c.Target);c.Song.Artist=read.Artist;c.Song.Title=read.Title;c.Song.Album=read.Album;c.Song.AlbumArtist=read.AlbumArtist;c.Song.DiscNumber=read.DiscNumber;c.Song.AlbumOverride=true;c.Song.Year=read.Year;c.Song.Genre=read.Genre;c.Song.Comment=read.Comment;c.Song.Track=read.Track;c.Song.AcoustidId=read.AcoustidId;c.Song.Bitrate=read.Bitrate;c.Song.TagType=read.TagType;c.Song.PreparedSource=c.Song.PreparedProfile=null;if(c.Song.PendingTags!=null)foreach(var pending in c.Song.PendingTags){switch(pending.Key){case "albumartist":c.Song.AlbumArtist=pending.Value;break;case "discnumber":c.Song.DiscNumber=pending.Value;break;case "artist":c.Song.Artist=pending.Value;break;case "title":c.Song.Title=pending.Value;break;case "album":c.Song.Album=pending.Value;break;case "year":c.Song.Year=pending.Value;break;case "genre":c.Song.Genre=pending.Value;break;case "track":c.Song.Track=pending.Value;break;case "comment":c.Song.Comment=pending.Value;break;case "acoustid_id":c.Song.AcoustidId=pending.Value;break;}}}return action;}}
  public void Restore(bool forward){using(MediaFileAccess.Enter()){foreach(var e in entries){string current=forward?e.Before:e.After,target=forward?e.After:e.Before;if(!File.Exists(current))throw new IOException("Datei nicht gefunden: "+current);if(!String.Equals(current,target,StringComparison.OrdinalIgnoreCase)&&File.Exists(target))throw new IOException("Ziel bereits vorhanden: "+target);}foreach(var e in entries){string current=forward?e.Before:e.After,target=forward?e.After:e.Before;if(!String.Equals(current,target,StringComparison.OrdinalIgnoreCase))File.Move(current,target);if(e.OldTags.Count>0)TagFields.Write(target,forward?e.NewTags:e.OldTags);}applied=forward;}}
 }
}
