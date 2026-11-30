using System;using System.IO;using System.Linq;using System.Text;using System.Collections.Generic;using System.Threading.Tasks;using System.Runtime.Serialization;using System.Runtime.Serialization.Json;using Musikbox;using AppleFavorites;
class IphoneTransfer18 {
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);Console.WriteLine("PASS "+message);}
 [STAThread]static int Main(){string root=Path.Combine(Path.GetTempPath(),"MW-iPhone-Ergebnis-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);try{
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
  foreach(bool bom in new[]{false,true}){string path=Path.Combine(root,"Variante.json");File.WriteAllText(path,"{\"Success\":true,\"Completed\":true,\"Message\":\"Größe\",\"Items\":[]}",new UTF8Encoding(bom));Check(IphoneTransferResults.Read(path).Message=="Größe","Berichte mit und ohne BOM werden unterstützt: "+bom);}
  int calls=0;bool stopped=false;try{IphoneTransferSequence.RunAsync(jobs,job=>{calls++;var result=IphoneTransferResults.Read(Path.Combine(job.Root,"Ergebnis.json"));if(calls==2)result.Completed=false;return Task.FromResult(result);},(job,result)=>{}).GetAwaiter().GetResult();}catch(InvalidOperationException){stopped=true;}
  Check(stopped&&calls==2,"Echter unvollständiger Coverabschluss stoppt vor Folgetitel und automatischem Schließen");
  File.WriteAllText(Path.Combine(root,"Defekt.json"),"kein gültiger Ergebnisbericht",Encoding.UTF8);bool rejected=false;try{IphoneTransferResults.Read(Path.Combine(root,"Defekt.json"));}catch(SerializationException){rejected=true;}Check(rejected,"Defekter Bericht wird weiterhin abgewiesen");
  Console.WriteLine("Produzenten-/Leser-Integration ohne iPhone geprüft; reale gemeinsame USB-Übernahme bleibt Geräteprüfung.");return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}finally{try{Directory.Delete(root,true);}catch{}}}
}
