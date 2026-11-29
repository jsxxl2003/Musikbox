using System;using System.IO;using System.Threading;
namespace Musikbox {
 // Serialize our short metadata/cover reads against file changes. Monitor is reentrant.
 public static class MediaFileAccess {
  static readonly object gate=new object();
  sealed class Lease:IDisposable {public Lease(){Monitor.Enter(gate);}public void Dispose(){Monitor.Exit(gate);}}
  public static IDisposable Enter(){return new Lease();}
  public static void Retry(Action action,Action check=null){for(int attempt=0;;attempt++){check?.Invoke();try{action();return;}catch(IOException ex)when((ex.HResult&65535)==32||(ex.HResult&65535)==33){if(attempt>=30)throw new IOException("Die Datei ist weiterhin gesperrt. Die Aktion wurde nicht abgeschlossen.\n"+ex.Message,ex);Thread.Sleep(100);}}}
  public static void CheckWritable(string path,Action check=null){Retry(()=>{using(var file=new FileStream(path,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){}},check);}
 }
}
