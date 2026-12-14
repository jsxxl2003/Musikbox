using System.Drawing;
using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.ComponentModel;using System.Windows.Forms;
namespace Musikbox {
 public sealed class LibraryViewState {
  public readonly HashSet<string> Selected=new HashSet<string>(StringComparer.OrdinalIgnoreCase);public string Current,First,Column,SortColumn;public int FirstIndex,Horizontal;public bool Descending;
  public static string Key(DataGridViewRow row){if(row.Tag is Song s)return Path.GetFullPath(s.Source);if(row.Tag is Tuple<string,string> g)return g.Item1+"\n"+g.Item2;return null;}
  public static LibraryViewState Capture(DataGridView grid,LibraryViewState previous=null){if(grid.Rows.Count==0||(!grid.Visible&&previous?.First!=null))return previous??new LibraryViewState();var state=new LibraryViewState{First=previous?.First,FirstIndex=previous?.FirstIndex??0,Horizontal=grid.HorizontalScrollingOffset,SortColumn=grid.SortedColumn?.Name??previous?.SortColumn,Descending=grid.SortedColumn==null?previous?.Descending??false:grid.SortOrder==SortOrder.Descending,Column=grid.CurrentCell?.OwningColumn.Name??previous?.Column};foreach(DataGridViewRow row in grid.SelectedRows){string key=Key(row);if(key!=null)state.Selected.Add(key);}state.Current=grid.CurrentRow!=null&&grid.CurrentRow.Selected?Key(grid.CurrentRow):previous?.Current;int first=grid.FirstDisplayedScrollingRowIndex;if(first>=0&&first<grid.Rows.Count){state.First=Key(grid.Rows[first]);state.FirstIndex=first;}return state;}
  public void Restore(DataGridView grid,string anchor=null,bool ensureAnchor=true){if(grid.Rows.Count==0)return;if(SortColumn!=null&&grid.Columns.Contains(SortColumn)&&grid.Columns[SortColumn].SortMode!=DataGridViewColumnSortMode.NotSortable)grid.Sort(grid.Columns[SortColumn],Descending?ListSortDirection.Descending:ListSortDirection.Ascending);
   var rows=grid.Rows.Cast<DataGridViewRow>().Where(r=>!r.IsNewRow).ToArray();var current=rows.FirstOrDefault(r=>String.Equals(Key(r),anchor??Current,StringComparison.OrdinalIgnoreCase));var column=Column!=null&&grid.Columns.Contains(Column)&&grid.Columns[Column].Visible?grid.Columns[Column]:grid.Columns.Cast<DataGridViewColumn>().Where(c=>c.Visible).OrderBy(c=>c.DisplayIndex).FirstOrDefault();if(current!=null&&column!=null)grid.CurrentCell=current.Cells[column.Index];grid.ClearSelection();foreach(var row in rows)row.Selected=Selected.Contains(Key(row)??"");if(current!=null&&ensureAnchor)current.Selected=true;
   var first=rows.FirstOrDefault(r=>String.Equals(Key(r),First,StringComparison.OrdinalIgnoreCase));int index=first?.Index??Math.Min(Math.Max(0,FirstIndex),rows.Length-1);try{if(index>=0&&!grid.Rows[index].Frozen&&grid.Rows[index].Visible)grid.FirstDisplayedScrollingRowIndex=index;grid.HorizontalScrollingOffset=grid.Columns.Contains("Name")&&grid.Columns.Contains("Anzahl")?0:Math.Max(0,Horizontal);if(current!=null&&ensureAnchor&&grid.Visible&&!current.Displayed&&!current.Frozen)grid.FirstDisplayedScrollingRowIndex=current.Index;}catch(InvalidOperationException){}catch(ArgumentOutOfRangeException){}
  }
 }
 public partial class Controller {
  LibraryViewState titleViewState=new LibraryViewState();readonly Dictionary<string,LibraryViewState> groupViewStates=new Dictionary<string,LibraryViewState>();string renderedGroupMode;Song editedSong;
  void SaveSelectedFolder(string oldPath,string name,string number){
   if(busy||v.LibraryMode!="Ordner")return;
   var folder=Current;
   if(folder==null||!String.Equals(folder.SourceDirectory,oldPath,StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("Bitte zuerst einen Ordner auswählen.");
   name=(name??"").Trim();number=(number??"").Trim();
   if(name.Length==0||name.IndexOfAny(Path.GetInvalidFileNameChars())>=0||name=="."||name=="..")throw new InvalidOperationException("Ungültiger Ordnername.");
   bool hasNumber=number.Length!=0;
   if(hasNumber&&(number.Length!=3||!number.All(Char.IsDigit)))throw new InvalidOperationException("Eine eingegebene Ordnernummer muss aus drei Ziffern bestehen.");
   string newName=hasNumber?number+" "+name:name;
   if(p.Folders.Any(f=>f!=folder&&String.Equals(f.Name,newName,StringComparison.OrdinalIgnoreCase)))throw new InvalidOperationException("Dieser Ordnername ist bereits vorhanden.");
   if(hasNumber&&p.Folders.Any(f=>f!=folder&&f.Name!=null&&f.Name.StartsWith(number+" ",StringComparison.OrdinalIgnoreCase)))throw new InvalidOperationException("Diese Ordnernummer ist bereits vergeben.");
   string source=folder.SourceDirectory,target=source;
   if(!String.IsNullOrWhiteSpace(source)&&Directory.Exists(source)){
    string parent=Path.GetDirectoryName(Path.GetFullPath(source).TrimEnd(Path.DirectorySeparatorChar));
    if(String.IsNullOrWhiteSpace(parent))throw new InvalidOperationException("Der Stammordner darf nicht umbenannt werden.");
    target=Path.Combine(parent,newName);
    if(!String.Equals(source,target,StringComparison.OrdinalIgnoreCase)&&Directory.Exists(target))throw new IOException("Der Zielordner existiert bereits.");
   }
   if(String.Equals(folder.Name,newName,StringComparison.Ordinal)&&String.Equals(source,target,StringComparison.Ordinal))return;
   bool moveDirectory=Directory.Exists(source)&&!String.Equals(source,target,StringComparison.Ordinal);
   if(moveDirectory&&p.Folders.Any(f=>f!=folder&&String.Equals(f.SourceDirectory,source,StringComparison.OrdinalIgnoreCase)))
    throw new InvalidOperationException("Dieser Quellordner wird von mehreren Musikbox-Ordnern verwendet und darf nicht automatisch umbenannt werden.");
   string sourceFull=moveDirectory?Path.GetFullPath(source).TrimEnd(Path.DirectorySeparatorChar):null;
   string prefix=sourceFull==null?null:sourceFull+Path.DirectorySeparatorChar;
   string MovedPath(string path){
    if(!moveDirectory||String.IsNullOrWhiteSpace(path))return path;
    string full=Path.GetFullPath(path);
    if(String.Equals(full.TrimEnd(Path.DirectorySeparatorChar),sourceFull,StringComparison.OrdinalIgnoreCase))return target;
    return full.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)?Path.Combine(target,full.Substring(prefix.Length)):path;
   }
   var songPaths=AllSongs.Select(song=>(Song:song,OldSource:song.Source,OldArtwork:song.Artwork,Source:MovedPath(song.Source),Artwork:MovedPath(song.Artwork))).ToArray();
   var folderPaths=p.Folders.Select(item=>(Folder:item,OldDirectory:item.SourceDirectory,OldCover:item.Cover,Directory:MovedPath(item.SourceDirectory),Cover:MovedPath(item.Cover))).ToArray();
   string oldName=folder.Name,oldTheme=folder.Theme;
   if(moveDirectory)Directory.Move(source,target);
   try{
    foreach(var item in songPaths){item.Song.Source=item.Source;item.Song.Artwork=item.Artwork;}
    foreach(var item in folderPaths){item.Folder.SourceDirectory=item.Directory;item.Folder.Cover=item.Cover;}
    folder.Name=newName;folder.Theme=name;foreach(var song in folder.Songs)song.FolderName=newName;
   }catch{
    foreach(var item in songPaths){item.Song.Source=item.OldSource;item.Song.Artwork=item.OldArtwork;}
    foreach(var item in folderPaths){item.Folder.SourceDirectory=item.OldDirectory;item.Folder.Cover=item.OldCover;}
    folder.Name=oldName;folder.Theme=oldTheme;foreach(var song in folder.Songs)song.FolderName=oldName;
    if(moveDirectory)Directory.Move(target,source);
    throw;
   }
   InvalidateArtwork();Changed("Ordner bearbeiten");
   RefreshFolders(p.Folders.IndexOf(folder));
   var renamedRow=v.Groups.Rows.Cast<DataGridViewRow>().FirstOrDefault(row=>row.Tag is Tuple<string,string> group&&group.Item1=="folder"&&group.Item2==newName);
   if(renamedRow!=null){
    refresh=true;try{v.Groups.CurrentCell=renamedRow.Cells["Name"];v.Groups.ClearSelection();renamedRow.Selected=true;}finally{refresh=false;}
    SyncGroupSelection();
   }
  }
  void SwitchLibraryMode(string mode){if(busy)return;v.Songs.EndEdit();CommitSideTags();recentImportPaths=null;libraryFolder=null;groupField=groupValue=null;v.LibraryMode=mode=="Alle"?"Titel":mode;PopulateLibrary();}
  DataGridViewRow SelectedGroupRow(){
   var row=v.Groups.CurrentRow;
   return row!=null&&row.Selected?row:v.Groups.SelectedRows.Cast<DataGridViewRow>().FirstOrDefault();
  }
  IEnumerable<BoxFolder> AlbumFolders(string album){
   return p.Folders.Where(folder=>folder.Songs.Any(song=>String.Equals(song.Album??"",album,StringComparison.Ordinal)));
  }
  void SyncGroupSelection(){
   if(refresh)return;
   if(v.LibraryMode=="Ordner"){
    var folder=Current;
    if(folder!=null){
     refresh=true;try{v.Folders.SelectedIndex=p.Folders.IndexOf(folder);}finally{refresh=false;}
    }
    ShowFolderArtwork(folder);
   }else if(v.LibraryMode=="Alben"){
    var row=SelectedGroupRow();
    var group=row?.Tag as Tuple<string,string>;
    if(group!=null&&group.Item1=="album"){
     string name=Convert.ToString(row.Cells["Name"].Value);
     foreach(var folder in AlbumFolders(group.Item2)){
      try{
       string path=FolderArtwork.Resolve(folder);
       if(!File.Exists(path))continue;
       using(var image=Image.FromFile(path))v.SetCurrentAlbum(name,new Bitmap(image));
       return;
      }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
     }
     v.SetCurrentAlbum(name,null);
    }else v.SetCurrentAlbum(null,null);
   }
  }
  void CaptureLibraryViews(){titleViewState=LibraryViewState.Capture(v.Songs,titleViewState);if(renderedGroupMode!=null){groupViewStates.TryGetValue(renderedGroupMode,out var previous);groupViewStates[renderedGroupMode]=LibraryViewState.Capture(v.Groups,previous);}}
  void PreserveEditedSongInLibrary(Song song){
   if(song==null||v.LibraryMode!="Titel")return;
   if(!v.Songs.Rows.Cast<DataGridViewRow>().Any(r=>Object.ReferenceEquals(r.Tag,song))){
    if(recentImportPaths!=null&&(!String.IsNullOrWhiteSpace(song.Source))&&!recentImportPaths.Contains(Path.GetFullPath(song.Source)))recentImportPaths=null;
    if(libraryFolder!=null&&!libraryFolder.Songs.Contains(song))libraryFolder=null;
    if(groupField!=null&&(groupField=="album"?song.Album:song.Artist)!=groupValue){groupField=null;groupValue=null;}
    PopulateLibrary();
   }
   var row=v.Songs.Rows.Cast<DataGridViewRow>().FirstOrDefault(r=>Object.ReferenceEquals(r.Tag,song));
   if(row==null)return;
   int horizontal=v.Songs.HorizontalScrollingOffset;var currentColumn=v.Songs.CurrentCell?.OwningColumn;
   bool before=refresh;refresh=true;try{
    v.Songs.ClearSelection();row.Selected=true;
    var column=currentColumn!=null&&currentColumn.Visible?currentColumn:v.Songs.Columns.Cast<DataGridViewColumn>().Where(x=>x.Visible).OrderBy(x=>x.DisplayIndex).FirstOrDefault();
    if(column!=null)v.Songs.CurrentCell=row.Cells[column.Index];
    if(v.Songs.Visible&&!row.Displayed)try{v.Songs.FirstDisplayedScrollingRowIndex=row.Index;}catch(InvalidOperationException){}
    v.Songs.HorizontalScrollingOffset=horizontal;titleViewState=LibraryViewState.Capture(v.Songs,titleViewState);
   }finally{refresh=before;}
  }
  void RestoreActiveLibraryView(){bool before=refresh;refresh=true;try{if(v.LibraryMode=="Titel")titleViewState.Restore(v.Songs,EditedPath);else if(groupViewStates.TryGetValue(v.LibraryMode,out var state))state.Restore(v.Groups,null,false);else v.RestoreGroupSort();}finally{refresh=before;}}
  string EditedPath{get{return editedSong==null?null:Path.GetFullPath(editedSong.Source);}}
 }
}
