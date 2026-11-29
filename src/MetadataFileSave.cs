using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Threading.Tasks;using System.Windows.Forms;
namespace Musikbox {
 public static class MetadataFilePlan {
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
  async void SaveDialogTagChanges(List<Song> songs,Dictionary<string,string> edits){if(busy)return;bool started=false;try{var plan=MetadataFilePlan.Create(songs,edits);SetBusy(true);started=true;string root=Path.Combine(PortablePaths.Data,"Datei-Rueckgaengig");var action=await Task.Run(()=>FileTagAction.Apply(plan,root));fileActions[action.Id]=action;InvalidateArtwork();Changed("Dateiaktion:"+action.Id,true);PopulateLibrary();}catch(Exception ex){AppMessage.Show(v,ex.Message,"Tags konnten nicht gespeichert werden");}finally{if(started)SetBusy(false);}}

  async void SaveSideTagsToFiles(){
   if(busy)return;var selected=sideSelection.ToList();if(selected.Count==0){AppMessage.Show(v,"Bitte zuerst Titel markieren.");return;}
   if(OutputFormatSettings.ActiveMode==0&&selected.Count>1){try{var renamePlan=TagConversion.Plan(selected,0,OutputFormatSettings.Pattern,OutputFormatSettings.Pattern,"");SaveFileChanges(renamePlan,"Tag → Dateiname");}catch(Exception ex){AppMessage.Show(v,ex.Message,"Dateien konnten nicht umbenannt werden");}return;}
   var fields=new[]{v.TagEditor.Artist,v.TagEditor.Title,v.TagEditor.Album,v.TagEditor.Year,v.TagEditor.Genre,v.TagEditor.Comment,v.TagEditor.AlbumArtist,v.TagEditor.DiscNumber};
   var flags=new[]{v.TagEditor.ChangeArtist,v.TagEditor.ChangeTitle,v.TagEditor.ChangeAlbum,v.TagEditor.ChangeYear,v.TagEditor.ChangeGenre,v.TagEditor.ChangeComment,v.TagEditor.ChangeAlbumArtist,v.TagEditor.ChangeDiscNumber};
   var texts=fields.Select(x=>x.Text).ToArray();var checkedFields=flags.Select(x=>x.Checked).ToArray();string[] names={"artist","title","album","year","genre","comment","albumartist","discnumber"};
   var edits=new Dictionary<string,string>();for(int i=0;i<names.Length;i++)if(checkedFields[i])edits[names[i]]=texts[i];if(v.TagEditor.ChangeTrack.Checked)edits["track"]=v.TagEditor.Track.Text;if(v.TagEditor.ChangeAcoustid.Checked)edits["acoustid_id"]=v.TagEditor.Acoustid.Text;
   if(edits.Any(x=>(x.Key=="artist"||x.Key=="title"||x.Key=="album")&&String.IsNullOrWhiteSpace(x.Value))&&AppMessage.Show(v,"Ein geändertes Feld ist leer. Dieses Feld bei den ausgewählten Dateien leeren?","Tags leeren",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
   bool started=false,saved=false;int written=0;
   try{
    var plan=MetadataFilePlan.Create(selected,edits).Where(change=>change.Fields.Count>0).ToList();if(plan.Count==0){v.Status.Text="Keine Metadatenänderungen zum Speichern.";return;}written=plan.Count;string backupRoot=Path.Combine(PortablePaths.Data,"Datei-Rueckgaengig");
    // Explicit file save owns these edits; do not commit them into project history first.
    sideCommitting=true;try{SetBusy(true);started=true;}finally{sideCommitting=false;}
    v.Status.Text="Metadaten werden in "+written+" Dateien gespeichert …";
    var action=await Task.Run(()=>FileTagAction.Apply(plan,backupRoot));fileActions[action.Id]=action;InvalidateArtwork();
    v.TagEditor.ShowSelection(selected,Current==null?"":Current.Theme);Changed("Dateiaktion:"+action.Id,true);PopulateLibrary();PreserveEditedSongInLibrary(selected[0]);bool selectionRefresh=refresh;refresh=true;try{foreach(DataGridViewRow row in v.Songs.Rows)row.Selected=selected.Contains(row.Tag as Song);}finally{refresh=selectionRefresh;}if(playerSong!=null&&selected.Contains(playerSong))RefreshPlayerArtwork();saved=true;
   }catch(Exception ex){AppMessage.Show(v,ex.Message,"Metadaten konnten nicht gespeichert werden");}
   finally{if(started){SetBusy(false);if(!saved){for(int i=0;i<fields.Length;i++){fields[i].Text=texts[i];flags[i].Checked=checkedFields[i];}}}}
   if(saved)v.Status.Text="Metadaten in "+written+" Dateien gespeichert";
  }
 }
}
