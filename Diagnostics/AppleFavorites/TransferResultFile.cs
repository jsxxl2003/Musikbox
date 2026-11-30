using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
[assembly:InternalsVisibleTo("IphoneTransfer18")]
namespace AppleFavorites;
internal static class TransferResultFile {
 internal static void Write(string folder,BatchResponse result){File.WriteAllText(Path.Combine(folder,"Ergebnis.json"),JsonSerializer.Serialize(result,Report.Json),Encoding.UTF8);}
}
