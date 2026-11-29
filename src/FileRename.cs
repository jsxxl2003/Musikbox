using System;
using System.IO;
using System.Collections.Generic;
using System.Windows.Forms;
namespace Musikbox {
 public static class FileRename {
  public static TagChange PlanDisplayName(Song song,string name){
   TagFormat.FileName(name);string extension=Path.GetExtension(song.Source);
   // Only the editable name is shown. Keep the actual source extension even
   // when the name contains dots; tolerate pasting a complete filename.
   if(extension.Length>0&&name!=Path.GetFileNameWithoutExtension(song.Source)&&name.EndsWith(extension,StringComparison.OrdinalIgnoreCase))name=name.Substring(0,name.Length-extension.Length);
   TagFormat.FileName(name);return Plan(song,name+extension);
  }
  public static TagChange Plan(Song song,string filename){
   string source=Path.GetFullPath(song.Source),extension=Path.GetExtension(source);
   TagFormat.FileName(filename);
   if(Path.GetExtension(filename).Length==0)filename+=extension;
   if(!String.Equals(Path.GetExtension(filename),extension,StringComparison.OrdinalIgnoreCase))throw new ArgumentException("Bitte die Dateiendung "+extension+" beibehalten.");
   TagFormat.FileName(filename);
   var change=new TagChange{Song=song,Source=source,Target=Path.Combine(Path.GetDirectoryName(source),filename),Description=Path.GetFileName(source)+" → "+filename};
   TagConversion.Validate(new[]{change});return change;
  }
 }
 public partial class Controller {
  readonly Dictionary<Song,string> pendingFilenameRenames=new Dictionary<Song,string>();
  string EditedFilename(Song song){return pendingFilenameRenames.TryGetValue(song,out var target)?Path.GetFileNameWithoutExtension(target):Path.GetFileNameWithoutExtension(song.Source);}
  void ValidateFilenameCell(object sender,DataGridViewCellValidatingEventArgs e){
   if(refresh||e.RowIndex<0||e.ColumnIndex<0||v.Songs.Columns[e.ColumnIndex].Name!="Quelle")return;
   var row=v.Songs.Rows[e.RowIndex];if(!(row.Tag is Song song))return;
   try{FileRename.PlanDisplayName(song,Convert.ToString(e.FormattedValue));row.ErrorText="";}
   catch(Exception ex){e.Cancel=true;row.ErrorText=ex.Message;v.Status.Text=ex.Message;}
  }
  void RefreshFilenameCell(Song song){bool before=refresh;refresh=true;try{foreach(DataGridViewRow row in v.Songs.Rows)if(row.Tag==song)row.Cells["Quelle"].Value=EditedFilename(song);}finally{refresh=before;}}
  void RenameFilenameCell(Song song,string filename){
   try{
    var change=FileRename.PlanDisplayName(song,filename);
    if(String.Equals(change.Source,change.Target,StringComparison.OrdinalIgnoreCase)){pendingFilenameRenames.Remove(song);RefreshFilenameCell(song);return;}
    pendingFilenameRenames[song]=change.Target;RefreshFilenameCell(song);
    v.Status.Text="Dateiname geändert · mit Speichern rechts in die Musikdatei übernehmen.";
   }catch(Exception ex){bool before=refresh;refresh=true;try{foreach(DataGridViewRow row in v.Songs.Rows)if(row.Tag==song)row.Cells["Quelle"].Value=EditedFilename(song);}finally{refresh=before;}v.Status.Text=ex.Message;}
  }
 }
}
