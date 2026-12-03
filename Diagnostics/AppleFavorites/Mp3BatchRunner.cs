using System.Text;using System.Text.Json;
namespace AppleFavorites;
internal static class Mp3BatchRunner {
 internal static int Run(string input,string folder){
  Directory.CreateDirectory(folder);var result=new BatchResponse();string work=Path.Combine(folder,"Lokale-Kopien");void Log(string text)=>TransferLog.Append(Path.Combine(folder,"Protokoll.txt"),DateTime.Now.ToString("HH:mm:ss")+"  "+text);
  try{var requests=JsonSerializer.Deserialize<List<FavoriteRequest>>(File.ReadAllText(input));using var reader=new DeviceReader(Log);reader.Connect();Mp3Series.Process(reader,requests,folder,result,Log);}
  catch(OperationCanceledException ex){result.Cancelled=true;result.Success=false;result.Message=ex.Message+" MP3s bestätigt: "+result.AudioCompleted+" / "+result.TotalTitles+"; Titelcover bestätigt: "+result.CoversCompleted+" / "+result.TotalCovers;Log(result.Message);}
  catch(Exception ex){result.Success=false;result.Message="Übertragung nicht vollständig bestätigt · MP3s: "+result.AudioCompleted+" / "+result.TotalTitles+" · Titelcover: "+result.CoversCompleted+" / "+result.TotalCovers+". "+ex.Message;Log(result.Message);}
  finally{try{if(result.Success&&Directory.Exists(work))Directory.Delete(work,true);}catch{}TransferResultFile.Write(folder,result);File.WriteAllText(Path.Combine(folder,"Bericht.txt"),result.Message,Encoding.UTF8);try{Report.Package(folder);}catch{}}
  return result.Success?0:1;
 }
}
