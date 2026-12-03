using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Runtime.Serialization;using System.Runtime.Serialization.Json;
namespace Musikbox {
 public sealed class FavoriteChoices {
  readonly Dictionary<string,bool> choices=new Dictionary<string,bool>(StringComparer.OrdinalIgnoreCase);readonly string[] paths;
  public FavoriteChoices(params string[] paths){this.paths=paths;foreach(var path in paths.Where(File.Exists).OrderBy(File.GetLastWriteTimeUtc)){try{using(var f=File.OpenRead(path)){var saved=(Dictionary<string,bool>)new DataContractJsonSerializer(typeof(Dictionary<string,bool>)).ReadObject(f);foreach(var pair in saved)choices[pair.Key]=pair.Value;}}catch(IOException){}catch(SerializationException){}}}
  public bool? Get(string source){bool value;return !String.IsNullOrWhiteSpace(source)&&choices.TryGetValue(Path.GetFullPath(source),out value)?(bool?)value:null;}
  public void Set(string source,bool value){choices[Path.GetFullPath(source)]=value;Save();}
  void Save(){foreach(var path in paths){string temp=path+".tmp";try{Directory.CreateDirectory(Path.GetDirectoryName(path));using(var f=File.Create(temp))new DataContractJsonSerializer(typeof(Dictionary<string,bool>)).WriteObject(f,choices);if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);}catch(IOException){}catch(UnauthorizedAccessException){}}}
 }
 [DataContract] public sealed class FavoriteTransferItem {
  [DataMember]public string Source;[DataMember]public string Artist;[DataMember]public string Title;[DataMember]public string Album;[DataMember]public double Duration;[DataMember]public bool Favorite;[DataMember]public bool ApplyFavorite;[DataMember]public string JpegPath;[DataMember]public string Sha256;
 }
 [DataContract] public sealed class FavoriteTransferResult {
  [DataMember]public bool Cancelled;[DataMember]public int TotalTitles;[DataMember]public int AudioCompleted;[DataMember]public int TotalCovers;[DataMember]public int CoversCompleted;
  [DataMember]public bool Success;[DataMember]public bool Completed;[DataMember]public string Message;[DataMember]public List<FavoriteTransferStatus> Items;
 }
 [DataContract] public sealed class FavoriteTransferStatus {
  [DataMember]public string Source;[DataMember]public bool Favorite;[DataMember]public bool Verified;
 }
}
