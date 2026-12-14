using System.Text.Json;using System.Xml.Linq;
namespace AppleFavorites;
internal sealed class IncompleteTrackReplacement:TrialPlan {
 internal readonly List<Mp3Plan> Targets=new();
 internal static IncompleteTrackReplacement Create(IEnumerable<Mp3Plan> selected){var p=new IncompleteTrackReplacement();p.Targets.AddRange(selected);if(p.Targets.Count<1||p.Targets.Count>499||p.Targets.Any(t=>!t.Existing||!t.MissingAudio||t.Sync<=0)||p.Targets.Select(t=>t.Sync).Distinct().Count()!=p.Targets.Count)throw new IOException("Ersetzung benötigt eindeutige unvollständige Titel.");var first=p.Targets[0];p.Anchor=first.Anchor;p.Database=first.Database;p.Container=first.Container;p.KnownAssetIds=first.KnownAssetIds;if(p.Targets.Any(t=>t.Anchor!=p.Anchor||t.Database!=p.Database))throw new IOException("Unvereinbarer Ausgangsstand für Ersetzung.");return p;}
 public override XElement Operations(){
  var info=Pl.D(("primary_container_pid",Pl.N(Container)));
  var update=Pl.D(("operation",Pl.S("update_db_info")),("pid",Pl.N(Database)),("db_info",info));
  var operations=new XElement("array",update);
  foreach(var target in Targets)operations.Add(Pl.D(("operation",Pl.S("delete_track")),("pid",Pl.N(target.Sync))));
  return Pl.D(("revision",Pl.N(Anchor+1L)),("timestamp",new XElement("date",DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"))),("operations",operations));
 }
 public override string Verify(string before,string after){var ids=Targets.Select(t=>t.Item).ToHashSet();using(var db=Open(after))foreach(var target in Targets){using var cmd=db.CreateCommand();cmd.CommandText="SELECT COUNT(*) FROM item_store WHERE sync_id=$id";cmd.Parameters.AddWithValue("$id",target.Sync);if(Convert.ToInt64(cmd.ExecuteScalar())!=0)throw new IOException("Unvollständiger Titel wurde noch nicht entfernt: "+target.Request.Title);}foreach(string table in new[]{"item","item_extra","item_store","item_state","item_stats"})if(!Survivors(before,table,ids).SequenceEqual(Survivors(after,table,ids)))throw new IOException("Ersetzung hat unbeteiligte Titeldaten verändert: "+table);return "Ausgewählte unvollständige Einträge entfernt; Neuübertragung kann starten.";}
 internal static string[] Survivors(string path,string table,HashSet<long> ids){using var db=Open(path);using var cmd=db.CreateCommand();cmd.CommandText="SELECT * FROM "+table;using var row=cmd.ExecuteReader();var result=new List<string>();while(row.Read()){if(ids.Contains(Convert.ToInt64(row["item_pid"])))continue;var values=new SortedDictionary<string,string>();for(int i=0;i<row.FieldCount;i++){string key=row.GetName(i);if(table=="item_stats"&&(key=="play_count_recent"||key=="skip_count_recent"))continue;values[key]=row.IsDBNull(i)?null:row.GetValue(i) is byte[] b?Convert.ToBase64String(b):Convert.ToString(row.GetValue(i),System.Globalization.CultureInfo.InvariantCulture);}result.Add(JsonSerializer.Serialize(values));}return result.OrderBy(x=>x,StringComparer.Ordinal).ToArray();}
}
