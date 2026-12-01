using System;using System.IO;using System.Linq;using System.Text;using System.Collections.Generic;using System.Threading.Tasks;using System.Runtime.Serialization;using System.Runtime.Serialization.Json;using Musikbox;using AppleFavorites;
class IphoneTransfer18 {
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);Console.WriteLine("PASS "+message);}
 [STAThread]static int Main(string[] args){if(args.Length==2&&args[0]=="--log-writer"){for(int i=0;i<500;i++){if(!TransferLog.Append(args[1],"Zeile "+i+" · Grüße"))return 2;System.Threading.Thread.Sleep(1);}return 0;}string root=Path.Combine(Path.GetTempPath(),"MW-iPhone-Ergebnis-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);try{
  string logPath=Path.Combine(root,"Protokoll.txt");File.WriteAllText(logPath,"Start\r\n");
  using(var oldReader=new FileStream(logPath,FileMode.Open,FileAccess.Read,FileShare.Read)){
   bool reproduced=false;try{File.AppendAllText(logPath,"Alt\r\n");}catch(IOException){reproduced=true;}Check(reproduced,"Windows reproduziert bisherigen Schreibabbruch bei offenem Fortschrittsleser");
  }
  using(var sharedReader=IphoneProgressLog.OpenReader(logPath)){Check(TransferLog.Append(logPath,"Gleichzeitig schreiben · Größe"),"Produktiver USB-Schreiber schreibt trotz offenem produktivem Fortschrittsleser");Check(sharedReader.ReadToEnd().Contains("Gleichzeitig schreiben · Größe"),"Offener Fortschrittsleser sieht vollständige neue Zeile samt Umlauten");}
  using(var exclusive=new FileStream(logPath,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){Check(!TransferLog.Append(logPath,"Extern blockiert"),"Fremde exklusive Protokollsperre löst keinen Übertragungsabbruch aus");}
  File.WriteAllText(logPath,"");var processInfo=new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath){UseShellExecute=false,CreateNoWindow=true};processInfo.ArgumentList.Add("--log-writer");processInfo.ArgumentList.Add(logPath);
  using(var writer=System.Diagnostics.Process.Start(processInfo)){var clock=System.Diagnostics.Stopwatch.StartNew();int reads=0;while(!writer.HasExited&&clock.ElapsedMilliseconds<20000){using(var liveReader=IphoneProgressLog.OpenReader(logPath)){liveReader.ReadToEnd();System.Threading.Thread.Sleep(1);}reads++;}if(!writer.HasExited){writer.Kill(true);throw new Exception("Zeitlimit beim parallelen Protokolltest");}Check(writer.ExitCode==0&&reads>0,"Getrennter Windows-Prozess schreibt während laufender Fortschrittsanzeige fehlerfrei");}
  var written=IphoneProgressLog.ReadLines(logPath);Check(written.Length==500&&written.Distinct().Count()==500&&written[499]=="Zeile 499 · Grüße","Alle 500 Fortschrittszeilen bleiben vollständig und ohne Verlust erhalten");
  var jobs=new List<IphoneTransferJob>();
  for(int i=0;i<3;i++){
   string dir=Path.Combine(root,i.ToString());Directory.CreateDirectory(dir);
   var response=new BatchResponse{Success=true,Completed=true,Message=i==0?"Zwei Favoriten bestätigt – Größe geprüft.":"Cover bytegenau bestätigt."};
   if(i==0){response.Items.Add(new FavoriteResult{Source=@"D:\Musik\Änne – Eins.mp3",Favorite=true,Verified=true});response.Items.Add(new FavoriteResult{Source=@"D:\Musik\Zwei.mp3",Favorite=false,Verified=true});}
   TransferResultFile.Write(dir,response);var path=Path.Combine(dir,"Ergebnis.json");
   Check(File.ReadAllBytes(path).Take(3).SequenceEqual(new byte[]{239,187,191}),"Echtes USB-Werkzeug erzeugt Ergebnis mit UTF-8-BOM, Schritt "+i);
   bool oldFailure=false;try{using(var f=File.OpenRead(path))new DataContractJsonSerializer(typeof(FavoriteTransferResult)).ReadObject(f);}catch(SerializationException){oldFailure=true;}Check(oldFailure,"Bisheriger Leser reproduziert gemeldeten Abbruch, Schritt "+i);
   var actual=IphoneTransferResults.Read(path);Check(actual.Message==response.Message&&actual.Success&&actual.Completed&&actual.Items.Count==response.Items.Count,"Haupt-App liest tatsächlichen Werkzeugbericht samt Umlauten, Schritt "+i);
   if(i==0)Check(actual.Items[0].Favorite&&!actual.Items[1].Favorite&&actual.Items.All(x=>x.Verified)&&actual.Items[0].Source==response.Items[0].Source,"Individuelle Favoritenwünsche und Windows-Pfade bleiben erhalten");
   jobs.Add(new IphoneTransferJob{Root=dir,Command=i==0?"--batch":"--cover"});
  }
  int invoked=0,verified=0;
  IphoneTransferSequence.RunAsync(jobs,job=>{invoked++;return Task.FromResult(IphoneTransferResults.Read(Path.Combine(job.Root,"Ergebnis.json")));},(job,result)=>verified++).GetAwaiter().GetResult();
  Check(invoked==3&&verified==3,"Gemeinsamer Produktionsablauf liest Favoriten und startet danach beide Cover bis zum vollständigen Erfolg");
  int cancelCalls=0,cancelVerified=0;bool requested=false,cancelled=false;var pending=new TaskCompletionSource<FavoriteTransferResult>(TaskCreationOptions.RunContinuationsAsynchronously);var running=IphoneTransferSequence.RunAsync(jobs,job=>{cancelCalls++;return pending.Task;},(job,result)=>cancelVerified++,()=>requested);requested=true;Check(!running.IsCompleted&&cancelCalls==1,"Abbrechen tötet keinen bereits laufenden iPhone-Schreibblock");pending.SetResult(new FavoriteTransferResult{Success=true,Completed=true,Items=new List<FavoriteTransferStatus>()});try{running.GetAwaiter().GetResult();}catch(OperationCanceledException){cancelled=true;}Check(cancelled&&cancelCalls==1&&cancelVerified==1,"Abbrechen übernimmt bestätigten Block und startet keinen Folgetitelblock");
  foreach(bool bom in new[]{false,true}){string path=Path.Combine(root,"Variante.json");File.WriteAllText(path,"{\"Success\":true,\"Completed\":true,\"Message\":\"Größe\",\"Items\":[]}",new UTF8Encoding(bom));Check(IphoneTransferResults.Read(path).Message=="Größe","Berichte mit und ohne BOM werden unterstützt: "+bom);}
  int calls=0;bool stopped=false;try{IphoneTransferSequence.RunAsync(jobs,job=>{calls++;var result=IphoneTransferResults.Read(Path.Combine(job.Root,"Ergebnis.json"));if(calls==2)result.Completed=false;return Task.FromResult(result);},(job,result)=>{}).GetAwaiter().GetResult();}catch(InvalidOperationException){stopped=true;}
  Check(stopped&&calls==2,"Echter unvollständiger Coverabschluss stoppt vor Folgetitel und automatischem Schließen");
  File.WriteAllText(Path.Combine(root,"Defekt.json"),"kein gültiger Ergebnisbericht",Encoding.UTF8);bool rejected=false;try{IphoneTransferResults.Read(Path.Combine(root,"Defekt.json"));}catch(SerializationException){rejected=true;}Check(rejected,"Defekter Bericht wird weiterhin abgewiesen");
  Console.WriteLine("Produzenten-/Leser-Integration ohne iPhone geprüft; reale gemeinsame USB-Übernahme bleibt Geräteprüfung.");return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}finally{try{Directory.Delete(root,true);}catch{}}}
}
