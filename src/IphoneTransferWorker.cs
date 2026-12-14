using System;using System.IO;using System.Diagnostics;using System.Threading.Tasks;
namespace Musikbox {
 public interface IIphoneTransferWorker {
  bool Available{get;}
  Task<FavoriteTransferResult> RunAsync(IphoneTransferJob job);
 }
 public sealed class IphoneTransferWorker:IIphoneTransferWorker {
  string Executable{get{return PortablePaths.Tool(Path.Combine("Apple-Favoriten","Apple-Favoriten-Test.exe"));}}
  public bool Available{get{return File.Exists(Executable);}}
  public Task<FavoriteTransferResult> RunAsync(IphoneTransferJob job){return Task.Run(()=>{
   string exe=Executable;var info=new ProcessStartInfo(exe){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Path.GetDirectoryName(exe)};info.ArgumentList.Add(job.Command);info.ArgumentList.Add(job.Input);info.ArgumentList.Add(job.Root);
   using(var process=Process.Start(info)){if(!process.WaitForExit(job.Command=="--mp3-batch"?7200000:job.Command=="--mp3"||job.Command=="--album-cover-test"?600000:180000)){process.Kill(true);throw new TimeoutException("Zeitlimit erreicht. Bitte das Ergebnis auf dem iPhone prüfen; keine automatische Wiederholung.");}}
   return IphoneTransferResults.Read(Path.Combine(job.Root,"Ergebnis.json"));
  });}
 }
}
