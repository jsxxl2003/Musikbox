using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
namespace Musikbox {
 public static class CopyTransExport {
  public static string[] SourceFolders(IEnumerable<Song> songs){return songs.Where(song=>song!=null&&!String.IsNullOrWhiteSpace(song.Source)&&File.Exists(song.Source)).Select(song=>Path.GetDirectoryName(Path.GetFullPath(song.Source))).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();}
  public static void OpenSourceFolders(IEnumerable<Song> songs,Action<ProcessStartInfo> launch){
   var folders=SourceFolders(songs);if(folders.Length==0)throw new DirectoryNotFoundException("Der aktuell bearbeitete Musikordner ist nicht mehr erreichbar.");
   // Open the existing directory itself through Windows ShellExecute. Passing
   // backslash-escaped quotes to explorer.exe could open its default location.
   foreach(string folder in folders)launch(new ProcessStartInfo(folder){UseShellExecute=true,WorkingDirectory=folder});
  }
 }
}
