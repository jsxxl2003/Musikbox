using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Threading.Tasks;using System.Windows.Forms;
namespace Musikbox {
 public static class MetadataFilePlan {
  public static List<TagChange> FromFilenames(IEnumerable<Song> selection,string pattern,IDictionary<string,string> edits,IDictionary<Song,string> filenames){
   var result=new List<TagChange>();var keys=OutputFormatSettings.Keys(pattern);
   bool fieldList=String.Equals((pattern??"").Trim(),String.Join(" - ",keys.Select(key=>"%"+key+"%")),StringComparison.OrdinalIgnoreCase)&&(keys.Contains("title")&&(keys.Contains("artist")||keys.Length==1));
   foreach(var song in selection){
    string path=filenames!=null&&filenames.TryGetValue(song,out var target)?target:song.Source;string name=Path.GetFileNameWithoutExtension(path);
    var fields=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
    if(fieldList){
     // The field chooser also controls the visible metadata fields. Album,
     // genre, year etc. do not have to be encoded in an artist-title filename.
     var separator=System.Text.RegularExpressions.Regex.Match(name,@"\s+[-–—]\s+");int split=separator.Success?separator.Index:-1;int separatorLength=separator.Length;
     if(split>0&&split+separatorLength<name.Length){if(keys.Contains("artist"))fields["artist"]=name.Substring(0,split).Trim();fields["title"]=name.Substring(split+separatorLength).Trim();}
     else if(keys.Length==1&&keys[0]=="title")fields["title"]=name;
    }else foreach(var pair in TagFormat.Parse(name,pattern))if(TagSchema.Fields.Any(field=>field.Writable&&String.Equals(field.Key,pair.Key,StringComparison.OrdinalIgnoreCase)))fields[pair.Key]=pair.Value;
    // Deliberate edits in the table or side editor remain authoritative.
    if(song.PendingTags!=null)foreach(var pair in song.PendingTags)if(!fields.ContainsKey(pair.Key))fields[pair.Key]=pair.Value;
    foreach(var pair in edits)if(!fields.ContainsKey(pair.Key))fields[pair.Key]=pair.Value;
    result.AddRange(Create(new[]{song},fields));
   }return result;
  }
  public static List<TagChange> Create(IEnumerable<Song> selection,IDictionary<string,string> edits){
   var result=new List<TagChange>();var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   foreach(var song in selection){string path=Path.GetFullPath(song.Source);if(!seen.Add(path))continue;
    var fields=song.PendingTags==null?new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase):new Dictionary<string,string>(song.PendingTags,StringComparer.OrdinalIgnoreCase);
    foreach(var pair in edits){if(!new[]{"artist","title","album","year","genre","comment","track","acoustid_id","albumartist","discnumber"}.Contains(pair.Key.ToLowerInvariant()))throw new ArgumentException("Unbekanntes Metadatenfeld: "+pair.Key);if(pair.Key.Equals("discnumber",StringComparison.OrdinalIgnoreCase))MediaMetadata.ParseDisc(pair.Value);fields[pair.Key]=(pair.Value??"").Trim();}
    // An explicit save also promotes displayed filename-derived identity into real tags.
    // Existing nonempty tags and an explicitly requested empty value remain authoritative.
    using(MediaFileAccess.Enter())using(var file=TagLib.File.Create(path)){
     if(!fields.ContainsKey("artist")&&!String.IsNullOrWhiteSpace(song.Artist)&&file.Tag.Performers.All(String.IsNullOrWhiteSpace))fields["artist"]=song.Artist.Trim();
     if(!fields.ContainsKey("title")&&!String.IsNullOrWhiteSpace(song.Title)&&String.IsNullOrWhiteSpace(file.Tag.Title))fields["title"]=song.Title.Trim();
    }
    result.Add(new TagChange{Song=song,Source=path,Target=path,Fields=fields,ArtworkPath=String.IsNullOrEmpty(song.Artwork)?null:song.Artwork,Description="Metadaten in Originaldatei speichern"});
   }return result;
  }
 }
 public partial class Controller {
  Action<int,int,string> TagSaveProgress(){return (done,total,text)=>v.BeginInvoke((Action)(()=>{if(v.IsDisposed||!busy)return;v.Progress.Value=Math.Min(100,done*100/Math.Max(1,total));v.Status.Text=text+" · "+v.Progress.Value+" %";}));}

  async void SaveDialogTagChanges(List<Song> songs,Dictionary<string,string> edits){if(busy)return;bool started=false;try{SetBusy(true);started=true;v.Status.Text="Tags werden vorbereitet …";var plan=await Task.Run(()=>MetadataFilePlan.Create(songs,edits));string root=Path.Combine(PortablePaths.Data,"Datei-Rueckgaengig");var action=await Task.Run(()=>FileTagAction.Apply(plan,root,null,TagSaveProgress()));fileActions[action.Id]=action;InvalidateArtwork();Changed("Dateiaktion:"+action.Id,true);PopulateLibrary();}catch(Exception ex){AppMessage.Show(v,ex.Message,"Tags konnten nicht gespeichert werden");}finally{if(started)SetBusy(false);}}

  async void SaveSideTagsToFiles(){
   if(busy)return;
   int horizontal=v.Songs.HorizontalScrollingOffset;
   try{
    if(!v.Songs.EndEdit()){v.Status.Text="Bitte die aktuelle Eingabe korrigieren oder mit Escape abbrechen.";return;}
    var selected=SelectedSongs();if(selected.Count==0){v.Status.Text="Bitte zuerst Titel markieren.";return;}
    if(!new HashSet<Song>(sideSelection).SetEquals(selected)){CommitSideTags();SyncSideTags();}
    var fields=new[]{v.TagEditor.Artist,v.TagEditor.Title,v.TagEditor.Album,v.TagEditor.Year,v.TagEditor.Genre,v.TagEditor.Comment,v.TagEditor.AlbumArtist,v.TagEditor.DiscNumber,v.TagEditor.Track,v.TagEditor.Acoustid};
    var flags=new[]{v.TagEditor.ChangeArtist,v.TagEditor.ChangeTitle,v.TagEditor.ChangeAlbum,v.TagEditor.ChangeYear,v.TagEditor.ChangeGenre,v.TagEditor.ChangeComment,v.TagEditor.ChangeAlbumArtist,v.TagEditor.ChangeDiscNumber,v.TagEditor.ChangeTrack,v.TagEditor.ChangeAcoustid};
    var texts=fields.Select(x=>x.Text).ToArray();var checkedFields=flags.Select(x=>x.Checked).ToArray();string[] names={"artist","title","album","year","genre","comment","albumartist","discnumber","track","acoustid_id"};
    var edits=new Dictionary<string,string>();for(int i=0;i<names.Length;i++)if(checkedFields[i])edits[names[i]]=texts[i];
    if(edits.Any(x=>(x.Key=="artist"||x.Key=="title"||x.Key=="album")&&String.IsNullOrWhiteSpace(x.Value))&&AppMessage.Show(v,"Ein geändertes Feld ist leer. Dieses Feld bei den ausgewählten Dateien leeren?","Tags leeren",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
    // The upper button only stores settings; this final save executes the
    // selected filename-to-tag direction for each selected file independently.
    sideCommitting=true;try{SetBusy(true);}finally{sideCommitting=false;}
    v.Status.Text="Tags für "+selected.Count+" Dateien werden vorbereitet …";
    int mode=OutputFormatSettings.ActiveMode;string pattern=OutputFormatSettings.ForMode(1);string renamePattern=OutputFormatSettings.ForMode(0);
    var plan=await Task.Run(()=>mode==1?MetadataFilePlan.FromFilenames(selected,pattern,edits,pendingFilenameRenames):MetadataFilePlan.Create(selected,edits));
    foreach(var change in plan){if(mode==0){var values=TagFields.Read(change.Source);foreach(var pair in change.Fields)values[pair.Key]=pair.Value;string name=TagFormat.Expand(renamePattern,values)+Path.GetExtension(change.Source);TagFormat.FileName(name);change.Target=Path.Combine(Path.GetDirectoryName(change.Source),name);}else if(pendingFilenameRenames.TryGetValue(change.Song,out var target))change.Target=target;}
    plan=plan.Where(change=>change.Fields.Count>0||change.Target!=change.Source).ToList();
    if(plan.Count==0){v.Status.Text="Keine Metadatenänderungen zum Speichern.";return;}
    TagConversion.Validate(plan);
    bool started=false,saved=false;PlaybackInfo resume=null;Song resumeSong=playerSong;
    try{
     // The explicit file action owns the draft, including edits in the grid.
     sideCommitting=true;try{SetBusy(true);started=true;}finally{sideCommitting=false;}
     if(playerSong!=null&&selected.Contains(playerSong)){resume=playback.Read();playerTimer.Stop();playback.Stop();}
     v.Status.Text="Metadaten werden in "+plan.Count+" Dateien gespeichert …";
     var action=await Task.Run(()=>FileTagAction.Apply(plan,Path.Combine(PortablePaths.Data,"Datei-Rueckgaengig"),null,TagSaveProgress()));fileActions[action.Id]=action;InvalidateArtwork();
     foreach(var song in selected)pendingFilenameRenames.Remove(song);
     v.TagEditor.ShowSelection(selected,Current==null?"":Current.Theme);Changed("Dateiaktion:"+action.Id,true);PopulateLibrary();PreserveEditedSongInLibrary(selected[0]);
     bool before=refresh;refresh=true;try{foreach(DataGridViewRow row in v.Songs.Rows)row.Selected=selected.Contains(row.Tag as Song);}finally{refresh=before;}
     if(playerSong!=null&&selected.Contains(playerSong))RefreshPlayerArtwork();saved=true;
    }finally{
     if(resume!=null&&resumeSong==playerSong){try{playerFile=PlaybackFile(playerSong);if(resume.Open&&(resume.Mode==PlaybackMode.Playing||resume.Mode==PlaybackMode.Paused)){playback.Play(playerFile);if(resume.Duration>0)playback.Seek((double)resume.Position/resume.Duration);if(resume.Mode==PlaybackMode.Paused)playback.Pause();else playerTimer.Start();}RefreshPlayerArtwork();UpdatePlayer();}catch(Exception ex){v.Player.ShowError(ex.Message);}}
     if(started){sideCommitting=true;try{SetBusy(false);}finally{sideCommitting=false;}if(!saved){for(int i=0;i<fields.Length;i++){fields[i].Text=texts[i];flags[i].Checked=checkedFields[i];}}v.Songs.HorizontalScrollingOffset=horizontal;}
    }
    if(saved)v.Status.Text="Metadaten in "+plan.Count+" Dateien gespeichert";
   }catch(Exception ex){AppMessage.Show(v,ex.Message,"Änderungen konnten nicht gespeichert werden");}finally{if(busy){sideCommitting=true;try{SetBusy(false);}finally{sideCommitting=false;}}v.Songs.HorizontalScrollingOffset=horizontal;}
  }
 }
}
