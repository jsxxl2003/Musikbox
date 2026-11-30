using System.Text;
namespace AppleFavorites;
internal static class TransferLog {
 static readonly object gate=new();
 internal static bool Append(string path,string message){
  // Progress output is not part of the device transaction. Even a third-party
  // exclusive file lock must not interrupt an in-flight sync operation.
  lock(gate)try{using var stream=new FileStream(path,FileMode.Append,FileAccess.Write,FileShare.ReadWrite|FileShare.Delete);using var writer=new StreamWriter(stream,new UTF8Encoding(false));writer.WriteLine(message);return true;}catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
 }
 internal static string ReadText(string path){using var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);using var reader=new StreamReader(stream,Encoding.UTF8,true);return reader.ReadToEnd();}
}
