using System.Xml.Linq;
namespace AppleFavorites;
internal sealed class Mp3BatchPlan:TrialPlan {
 internal readonly List<Mp3Plan> Tracks=new();
 internal static Mp3BatchPlan Create(IEnumerable<Mp3Plan> tracks){var result=new Mp3BatchPlan();result.Tracks.AddRange(tracks);if(result.Tracks.Count==0||result.Tracks.Count>499)throw new IOException("Ungültige MP3-Serie.");var first=result.Tracks[0];result.Anchor=first.Anchor;result.Database=first.Database;result.Container=first.Container;result.KnownAssetIds=first.KnownAssetIds;var ids=new HashSet<long>();foreach(var track in result.Tracks)if(track.Existing||track.Anchor!=result.Anchor||track.Database!=result.Database||!ids.Add(track.Sync))throw new IOException("Unvereinbare MP3-Serie.");return result;}
 public override XElement Operations(){var first=Tracks[0].Operations();var operations=Pl.Get(first,"operations");foreach(var track in Tracks.Skip(1))foreach(var insert in Pl.Get(track.Operations(),"operations").Elements().Skip(1))operations.Add(new XElement(insert));return first;}
 internal IEnumerable<XElement> Respond(XElement frame,Action<Mp3Plan> send){
  var manifest=Pl.Get(Pl.Get(frame,"Params"),"AssetManifest");var children=manifest.Elements().ToArray();if(children.Length!=2||children[0].Value!="Media"||children[1].Name!="array"||children[1].Elements().Count()>1024)throw new IOException("Ungültiges Serienmanifest.");
  var prepared=new List<(Mp3Plan Track,XElement[] Responses)>();var foreign=new List<XElement>();var seen=new HashSet<string>();foreach(var entry in children[1].Elements()){
   string id=Pl.Get(entry,"AssetID").Value;if(!seen.Add(id))throw new IOException("Doppelte Dateianforderung in einem Manifest.");var track=Tracks.SingleOrDefault(p=>p.Sync.ToString()==id);if(track==null){foreign.Add(entry);continue;}
   var media=Pl.D(("Media",new XElement("array",new XElement(entry))));var parameters=Pl.D(("AssetManifest",media));var own=Pl.D(("Params",parameters));prepared.Add((track,track.ManifestResponses(own)));
  }
  // Validate every entry before the first write; foreign requests retain the existing allowlist.
  var declined=Pl.DeclineAncillary(Pl.D(("Params",Pl.D(("AssetManifest",Pl.D(("Media",new XElement("array",foreign))))))),KnownAssetIds,_=>{}).ToArray();foreach(var part in prepared){send(part.Track);foreach(var response in part.Responses)yield return response;}foreach(var response in declined)yield return response;
 }
}
