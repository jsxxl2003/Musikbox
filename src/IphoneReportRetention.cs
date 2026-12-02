using System;using System.IO;using System.Text.RegularExpressions;
namespace Musikbox {
 public static class IphoneReportRetention {
  static readonly object gate=new object();
  public static string Complete(string completedRoot){lock(gate)return CompleteCore(completedRoot);}
  static string CompleteCore(string completedRoot){
   string source=Path.GetFullPath(completedRoot),parent=Path.GetDirectoryName(source),latest=Path.Combine(parent,"Letzte-erfolgreiche-Uebertragung"),previous=latest+"-vorher-"+Guid.NewGuid().ToString("N");
   if(!Directory.Exists(source))throw new DirectoryNotFoundException(source);bool savedPrevious=false;
   if(Directory.Exists(latest)){Directory.Move(latest,previous);savedPrevious=true;}
   try{Directory.Move(source,latest);}catch{if(savedPrevious)Directory.Move(previous,latest);throw;}
   // Only application-generated transfer reports in the same parent are retired.
   foreach(string directory in Directory.GetDirectories(parent)){
    string name=Path.GetFileName(directory);if(directory==latest||((Regex.IsMatch(name,@"^\d{4}-\d{2}-\d{2}_\d{2}-\d{2}-\d{2}-\d{3}$")&&String.CompareOrdinal(name,Path.GetFileName(source))>=0))||(!Regex.IsMatch(name,@"^\d{4}-\d{2}-\d{2}_\d{2}-\d{2}-\d{2}-\d{3}$")&&!name.StartsWith("Letzte-erfolgreiche-Uebertragung-vorher-",StringComparison.Ordinal)))continue;
    try{if((File.GetAttributes(directory)&FileAttributes.ReparsePoint)==0)Directory.Delete(directory,true);}catch(IOException){}catch(UnauthorizedAccessException){}
   }
   return latest;
  }
 }
}
