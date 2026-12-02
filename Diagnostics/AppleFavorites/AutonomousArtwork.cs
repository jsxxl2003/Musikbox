namespace AppleFavorites;
// Apple may refresh online artist portraits while music is synchronized. These
// rows are independent of local (source 300) title and album cover assignments.
internal static class AutonomousArtwork {
 static string Value(IDictionary<string,string> row,string key){row.TryGetValue(key,out var value);if(value==null)return "";foreach(string prefix in new[]{"String:","Int64:","Int32:"})if(value.StartsWith(prefix,StringComparison.Ordinal))return value.Substring(prefix.Length);return value;}
 static bool ArtistUrl(string value)=>Uri.TryCreate(value,UriKind.Absolute,out var uri)&&uri.Scheme==Uri.UriSchemeHttps&&uri.IsDefaultPort&&uri.IdnHost.EndsWith(".mzstatic.com",StringComparison.OrdinalIgnoreCase)&&uri.AbsolutePath.StartsWith("/image/thumb/AMCArtistImages",StringComparison.Ordinal);
 internal static bool Independent(string table,IDictionary<string,string> row){
  if(Value(row,"artwork_type")!="4")return false;
  if(table=="artwork")return Value(row,"artwork_source_type")=="500"&&ArtistUrl(Value(row,"artwork_token"));
  if(Value(row,"entity_type")!="2"||!long.TryParse(Value(row,"entity_pid"),out long id)||id<=0)return false;
  if(table=="artwork_token")return Value(row,"artwork_source_type")=="500"&&ArtistUrl(Value(row,"artwork_token"));
  return table=="best_artwork_token"&&ArtistUrl(Value(row,"available_artwork_token"));
 }
}
