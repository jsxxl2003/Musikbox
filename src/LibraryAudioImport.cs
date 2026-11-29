using System;using System.IO;using System.Linq;using System.Collections.Generic;
namespace Musikbox {
 public static class LibraryAudioImport {
  static string Full(string path){return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);}
  public static string DirectoryFor(BoxFolder folder){if(folder==null)return null;if(!String.IsNullOrWhiteSpace(folder.SourceDirectory)&&Directory.Exists(folder.SourceDirectory))return Full(folder.SourceDirectory);var paths=folder.Songs.Where(s=>!String.IsNullOrWhiteSpace(s.Source)).Select(s=>Full(Path.GetDirectoryName(Path.GetFullPath(s.Source)))).Distinct(StringComparer.OrdinalIgnoreCase).Take(2).ToArray();return paths.Length==1&&Directory.Exists(paths[0])?paths[0]:null;}
  public static List<Song> Add(Project project,BoxFolder opened,IEnumerable<string> files,Func<string,Song> read){
   var existing=new HashSet<string>(project.Folders.SelectMany(f=>f.Songs).Select(s=>Full(s.Source)),StringComparer.OrdinalIgnoreCase);
   var songs=files.Select(Path.GetFullPath).Where(path=>existing.Add(Full(path))).Select(read).ToList();
   var assignments=new List<Tuple<Song,BoxFolder>>();var created=new List<BoxFolder>();
   foreach(var song in songs){string dir=Full(Path.GetDirectoryName(Path.GetFullPath(song.Source)));var folder=opened!=null&&project.Folders.Contains(opened)&&String.Equals(DirectoryFor(opened),dir,StringComparison.OrdinalIgnoreCase)?opened:project.Folders.Concat(created).FirstOrDefault(f=>String.Equals(DirectoryFor(f),dir,StringComparison.OrdinalIgnoreCase));
    if(folder==null){string name=Path.GetFileName(dir),unique=name;int suffix=2;while(project.Folders.Concat(created).Any(f=>String.Equals(f.Name,unique,StringComparison.OrdinalIgnoreCase)))unique=name+" ("+suffix+++ ")";folder=new BoxFolder{Name=unique,Theme=Rules.Theme(name),SourceDirectory=dir};created.Add(folder);}
    assignments.Add(Tuple.Create(song,folder));
   }
   if(project.Folders.Count+created.Count>99)throw new IOException("Der Import wuerde mehr als 99 Bibliotheksordner erzeugen.");
   project.Folders.AddRange(created);foreach(var assignment in assignments){assignment.Item1.FolderName=Path.GetFileName(Path.GetDirectoryName(assignment.Item1.Source));assignment.Item2.Songs.Add(assignment.Item1);}return songs;
  }
 }
 public partial class Controller {
  void AddVideoFiles(string[] paths,BoxFolder opened){
   var added=LibraryAudioImport.Add(p,opened,paths,MediaMetadata.Read);if(added.Count==0)return;
   var song=added[0];var folder=p.Folders.First(f=>f.Songs.Contains(song));v.SearchBox.Clear();recentImportPaths=null;libraryFolder=folder;groupField=groupValue=null;v.LibraryMode="Titel";Changed("Video-Audio-Import zur Bibliothek hinzufuegen");RefreshFolders(p.Folders.IndexOf(folder));
  }
 }
}
