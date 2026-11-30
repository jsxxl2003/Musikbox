using System.Globalization;using System.Text.RegularExpressions;
namespace AppleFavorites;
internal static class Mp3Paths {
 internal static bool StagingAllowed(string path){const string prefix="/Airlock/Media/";if(path==null||!path.StartsWith(prefix,StringComparison.Ordinal))return false;string id=path.Substring(prefix.Length);if(id.EndsWith(".mp3",StringComparison.Ordinal))id=id[..^4];return long.TryParse(id,NumberStyles.None,CultureInfo.InvariantCulture,out var n)&&n>0&&n.ToString(CultureInfo.InvariantCulture)==id;}
 internal static bool ReadAllowed(string path)=>StagingAllowed(path)||(path!=null&&Regex.IsMatch(path,@"^/iTunes_Control/Music/F[0-4][0-9]/MW[A-F0-9]{20}\.mp3$",RegexOptions.CultureInvariant));
}
