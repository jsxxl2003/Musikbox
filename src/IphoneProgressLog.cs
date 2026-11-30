using System.IO;using System.Text;using System.Collections.Generic;
namespace Musikbox {
 public static class IphoneProgressLog {
  public static StreamReader OpenReader(string path){return new StreamReader(new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete),Encoding.UTF8,true);}
  public static string[] ReadLines(string path){using(var reader=OpenReader(path)){var lines=new List<string>();string line;while((line=reader.ReadLine())!=null)lines.Add(line);return lines.ToArray();}}
 }
}
