using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
namespace Musikbox {
 public static class StudioColumnLayout {
  sealed class Entry {public string Name;public int Index,Width;public bool Visible;}
  public static void Save(DataGridView grid,params string[] paths){
   var lines=grid.Columns.Cast<DataGridViewColumn>().Select(c=>c.Name+"\t"+c.DisplayIndex+"\t"+c.Width+"\t"+c.Visible).ToArray();
   foreach(string path in paths.Where(p=>!String.IsNullOrEmpty(p)).Distinct(StringComparer.OrdinalIgnoreCase)){
    string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
    try{Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllLines(temp,lines);File.Move(temp,path,true);}catch(IOException){}catch(UnauthorizedAccessException){}finally{try{if(File.Exists(temp))File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}}
   }
  }
  public static bool Load(DataGridView grid,params string[] paths){
   foreach(string path in paths.Where(p=>!String.IsNullOrEmpty(p)&&File.Exists(p)).Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(File.GetLastWriteTimeUtc)){
    var entries=new List<Entry>();var names=new HashSet<string>(StringComparer.Ordinal);
    try{
     foreach(string line in File.ReadAllLines(path)){
      var a=line.Split('\t');int index,width;bool visible;
      if(a.Length!=4||!grid.Columns.Contains(a[0])||!Int32.TryParse(a[1],out index)||index<0||!Int32.TryParse(a[2],out width)||width<1||!Boolean.TryParse(a[3],out visible)||!names.Add(a[0]))continue;
      entries.Add(new Entry{Name=a[0],Index=index,Width=width,Visible=visible});
     }
    }catch(IOException){continue;}catch(UnauthorizedAccessException){continue;}
    if(!entries.Any(e=>e.Visible))continue;
    foreach(DataGridViewColumn column in grid.Columns)column.Visible=column.Name=="Favorit"&&!names.Contains("Favorit");
    foreach(var e in entries){var c=grid.Columns[e.Name];c.Width=Math.Max(c.MinimumWidth,Math.Min(20000,e.Width));c.Visible=e.Visible;}
    // Put saved columns first in their exact order, leaving newly introduced
    // columns hidden at the end until the user chooses to show them.
    foreach(var e in entries.OrderBy(e=>e.Index).Reverse())grid.Columns[e.Name].DisplayIndex=0;
    if(!names.Contains("Favorit")&&grid.Columns.Contains("Favorit"))grid.Columns["Favorit"].DisplayIndex=0;
    return true;
   }
   return false;
  }
 }
}
