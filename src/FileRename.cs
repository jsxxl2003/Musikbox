using System;
using System.IO;
using System.Collections.Generic;
using System.Windows.Forms;
namespace Musikbox {
 public static class FileRename {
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
  string EditedFilename(Song song){return pendingFilenameRenames.TryGetValue(song,out var target)?Path.GetFileName(target):Path.GetFileName(song.Source);}
  void ValidateFilenameCell(object sender,DataGridViewCellValidatingEventArgs e){
   if(refresh||e.RowIndex<0||e.ColumnIndex<0||v.Songs.Columns[e.ColumnIndex].Name!="Quelle")return;
   var row=v.Songs.Rows[e.RowIndex];if(!(row.Tag is Song song))return;
   try{FileRename.Plan(song,Convert.ToString(e.FormattedValue));row.ErrorText="";}
   catch(Exception ex){e.Cancel=true;row.ErrorText=ex.Message;v.Status.Text=ex.Message;}
  }
  void RenameFilenameCell(Song song,string filename){
   try{
    var change=FileRename.Plan(song,filename);
    if(String.Equals(change.Source,change.Target,StringComparison.OrdinalIgnoreCase)){pendingFilenameRenames.Remove(song);return;}
    pendingFilenameRenames[song]=change.Target;
    v.Status.Text="Dateiname geändert · mit Speichern rechts in die Musikdatei übernehmen.";
   }catch(Exception ex){bool before=refresh;refresh=true;try{foreach(DataGridViewRow row in v.Songs.Rows)if(row.Tag==song)row.Cells["Quelle"].Value=EditedFilename(song);}finally{refresh=before;}v.Status.Text=ex.Message;}
  }
 }
}
