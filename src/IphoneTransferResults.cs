using System;using System.IO;using System.Text;using System.Runtime.Serialization.Json;using System.Collections.Generic;using System.Threading.Tasks;
namespace Musikbox {
 public static class IphoneTransferResults {
  public static FavoriteTransferResult Read(string path){
   // The USB helper writes UTF-8 with a BOM. Decode it before giving JSON to
   // DataContractJsonSerializer, which rejects that BOM on a raw byte stream.
   using(var reader=new StreamReader(path,Encoding.UTF8,true))
   using(var json=new MemoryStream(Encoding.UTF8.GetBytes(reader.ReadToEnd())))
    return (FavoriteTransferResult)new DataContractJsonSerializer(typeof(FavoriteTransferResult)).ReadObject(json);
  }
 }
 public static class IphoneTransferSequence {
  public static async Task RunAsync(IEnumerable<IphoneTransferJob> jobs,Func<IphoneTransferJob,Task<FavoriteTransferResult>> execute,Action<IphoneTransferJob,FavoriteTransferResult> verified,Func<bool> cancelRequested=null){
   foreach(var job in jobs){if(cancelRequested!=null&&cancelRequested())throw new OperationCanceledException("Keine weiteren Übertragungsblöcke gestartet.");var result=await execute(job);if(result!=null&&result.Cancelled)throw new OperationCanceledException(result.Message);if(!IphoneTransferCompletion.Verified(result)||(job.ExpectedTitles>0&&result.TotalTitles!=job.ExpectedTitles))throw new InvalidOperationException(result?.Message??"Übertragung nicht bestätigt.");verified(job,result);}
  }
 }
}
