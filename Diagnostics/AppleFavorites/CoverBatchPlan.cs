using System.Xml.Linq;
namespace AppleFavorites;
internal sealed class CoverBatchPlan:TrialPlan {
 internal readonly List<CoverPlan> Covers=new();
 internal static CoverBatchPlan Create(IEnumerable<CoverPlan> covers){var result=new CoverBatchPlan();result.Covers.AddRange(covers);if(result.Covers.Count==0||result.Covers.Count>499)throw new IOException("Ungültige Coverserie.");var first=result.Covers[0];result.Anchor=first.Anchor;result.Database=first.Database;result.Container=first.Container;result.KnownAssetIds=first.KnownAssetIds;var ids=new HashSet<long>();var caches=new HashSet<uint>();foreach(var cover in result.Covers)if(cover.NewTrack||cover.Anchor!=result.Anchor||cover.Database!=result.Database||!ids.Add(cover.Sync)||!caches.Add(cover.Cache))throw new IOException("Unvereinbare Coverzuordnungen.");return result;}
 public override XElement Operations(){var first=Covers[0].Operations();var operations=Pl.Get(first,"operations");foreach(var cover in Covers.Skip(1))foreach(var update in Pl.Get(cover.Operations(),"operations").Elements().Skip(1))operations.Add(new XElement(update));return first;}
 internal IEnumerable<XElement> Respond(XElement frame,Action<CoverPlan> send){
  var manifest=Pl.Get(Pl.Get(frame,"Params"),"AssetManifest");var children=manifest.Elements().ToArray();if(children.Length!=2||children[0].Value!="Media"||children[1].Name!="array"||children[1].Elements().Count()>1024)throw new IOException("Ungültiges Cover-Serienmanifest.");var prepared=new List<(CoverPlan Cover,XElement[] Responses)>();var foreign=new List<XElement>();var seen=new HashSet<string>();
  foreach(var entry in children[1].Elements()){string id=Pl.Get(entry,"AssetID").Value;if(!seen.Add(id))throw new IOException("Doppelte Coveranforderung.");var cover=Covers.SingleOrDefault(p=>p.Sync.ToString()==id);if(cover==null){foreign.Add(entry);continue;}var media=Pl.D(("Media",new XElement("array",new XElement(entry))));var parameters=Pl.D(("AssetManifest",media));prepared.Add((cover,cover.ManifestResponses(Pl.D(("Params",parameters)))));}
  var otherMedia=Pl.D(("Media",new XElement("array",foreign)));var otherParams=Pl.D(("AssetManifest",otherMedia));var declined=Pl.DeclineAncillary(Pl.D(("Params",otherParams)),KnownAssetIds,_=>{}).ToArray();var responses=new List<XElement>();foreach(var part in prepared){send(part.Cover);responses.AddRange(part.Responses);}responses.AddRange(declined);return responses;
 }
}
internal static class CoverBatchTransfer {
 internal static string Apply(DeviceReader reader,string before,IEnumerable<FavoriteRequest> requests,string work,Action<string> log){
  var selected=requests.Where(r=>!string.IsNullOrEmpty(r.JpegPath)).ToArray();if(selected.Length==0)return before;var covers=new List<CoverPlan>();byte[] saved=reader.ReadSavedArtworkDb();uint next=0;foreach(var request in selected){var cover=CoverPlan.Build(before,new CoverRequest{Track=request,JpegPath=request.JpegPath,Sha256=request.Sha256},saved);cover.Cache=Math.Max(cover.Cache,next);if(cover.Cache>=int.MaxValue)throw new IOException("Coverkennungen erschöpft.");next=cover.Cache+1;covers.Add(cover);}
  if(covers.Count==0)return before;
  log("MP3-Titel sind registriert · "+covers.Count+" individuelle Titelcover werden jetzt gemeinsam zugeordnet.");var batch=CoverBatchPlan.Create(covers);reader.SendFavorite(batch);string after=reader.Capture(Path.Combine(work,"Nach-Cover"));var ignored=new HashSet<string>{"artwork","artwork_token","best_artwork_token"};if(!TrialPlan.Fingerprint(before,new HashSet<long>(),ignored).SequenceEqual(TrialPlan.Fingerprint(after,new HashSet<long>(),ignored)))throw new IOException("Coverzuordnung hat zusätzliche Musikdaten verändert.");
  var rows=new Dictionary<string,List<SortedDictionary<string,string>>>();foreach(var cover in covers){if(!cover.ImageSent)throw new IOException("Titelcover nicht angefordert · Ziel-ID "+cover.Sync);// ImageSent is set only after SendCoverFile has staged and byte-verified the JPEG.
   // Verify the final database assignment without reopening each relocated artwork file over AFC.
   cover.VerifyBatch(before,after,covers,rows);log("Titelcover: Staging bytegenau bestätigt, endgültige Datenbankzuordnung bestätigt · Ziel-ID "+cover.Sync);}
  return after;
 }
}
