namespace AppleFavorites;
internal sealed record MusicGroupCandidate(long Id,string Name,string AlbumArtist,long Tracks);
internal static class MusicGroupSelection {
 static bool Same(string a,string b)=>string.Equals((a??"").Trim().Normalize(),(b??"").Trim().Normalize(),StringComparison.OrdinalIgnoreCase);
 internal static long Resolve(IEnumerable<MusicGroupCandidate> groups,string name,string albumArtist){
  var matches=groups.Where(g=>g.Id!=0&&Same(g.Name,name)&&(albumArtist==null||Same(g.AlbumArtist,albumArtist))).ToList();
  if(matches.Count==1)return matches[0].Id;
  var active=matches.Where(g=>g.Tracks>0).ToList();if(active.Count==1)return active[0].Id;
  // With no unique compatible group, propose a fresh PID. Native insert_track
  // resolves grouping from the sent names; do not rename, merge or delete rows.
  return 0;
 }
}
