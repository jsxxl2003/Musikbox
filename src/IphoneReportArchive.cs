using System;using System.IO;using System.IO.Compression;using System.Linq;using System.Text.RegularExpressions;
namespace Musikbox {
 public static class IphoneReportArchive {
  static readonly object gate=new object();
  static readonly Regex stamp=new Regex(@"^\d{4}-\d{2}-\d{2}_\d{2}-\d{2}-\d{2}-\d{3}$");
  public static string Complete(string root,bool keepWorkingDirectory=false){lock(gate){root=Path.GetFullPath(root);string parent=Path.GetDirectoryName(root),name=Path.GetFileName(root);if(!stamp.IsMatch(name))throw new IOException("Unbekannter Berichtsordner.");string target=Path.Combine(parent,"Letzter-Export.zip"),temp=target+"."+Guid.NewGuid().ToString("N")+".tmp";
   try{using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None)){using(var zip=new ZipArchive(file,ZipArchiveMode.Create,true)){int entry=0;Add(zip,root,root,ref entry);}file.Flush(true);}using(var zip=ZipFile.OpenRead(temp)){foreach(var entry in zip.Entries)using(var data=entry.Open())data.CopyTo(Stream.Null);}File.Move(temp,target,true);}catch{if(File.Exists(temp))File.Delete(temp);throw;}
   if(!keepWorkingDirectory)Directory.Delete(root,true);foreach(string dir in Directory.GetDirectories(parent)){string old=Path.GetFileName(dir);if(stamp.IsMatch(old)&&string.CompareOrdinal(old,name)<0&&(File.GetAttributes(dir)&FileAttributes.ReparsePoint)==0)try{Directory.Delete(dir,true);}catch(IOException){}catch(UnauthorizedAccessException){}}
   foreach(string path in Directory.GetFiles(parent,"*.zip"))if(stamp.IsMatch(Path.GetFileNameWithoutExtension(path))&&string.CompareOrdinal(Path.GetFileNameWithoutExtension(path),name)<=0)try{File.Delete(path);}catch(IOException){}catch(UnauthorizedAccessException){}return target;
  }}
  static void Add(ZipArchive zip,string root,string folder,ref int entry){if((File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0)throw new IOException("Verknüpfter Berichtsordner wird nicht archiviert.");foreach(string path in Directory.GetFiles(folder)){if(Path.GetExtension(path).Equals(".zip",StringComparison.OrdinalIgnoreCase))continue;if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException("Verknüpfte Berichtsdatei wird nicht archiviert.");zip.CreateEntryFromFile(path,(++entry).ToString("D6")+"__"+Path.GetRelativePath(root,path).Replace('\\','_').Replace('/','_'),CompressionLevel.Fastest);}foreach(string dir in Directory.GetDirectories(folder))Add(zip,root,dir,ref entry);}
 }
}
