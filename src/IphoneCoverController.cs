using System;using System.IO;using System.Linq;using System.Security.Cryptography;using System.Runtime.Serialization.Json;using System.Windows.Forms;
namespace Musikbox {public partial class Controller {
 IphoneTransferJob PrepareIphoneCover(Song song,byte[] source,string root,bool album=false){
  var jpeg=IphoneCoverImage.Prepare(source);Directory.CreateDirectory(root);string picture=Path.Combine(root,"Cover.jpg");File.WriteAllBytes(picture,jpeg);
  string digest;using(var sha=SHA256.Create())digest=BitConverter.ToString(sha.ComputeHash(jpeg)).Replace("-","");
  var request=new IphoneCoverRequest{Track=new FavoriteTransferItem{Source=song.Source,Artist=song.Artist,Title=song.Title,Album=song.Album,Duration=song.Duration},JpegPath=picture,Sha256=digest,VerifyAlbum=album};
  string input=Path.Combine(root,"Auftrag.json");using(var file=File.Create(input))new DataContractJsonSerializer(typeof(IphoneCoverRequest)).WriteObject(file,request);
  return new IphoneTransferJob{Root=root,Input=input,Command="--cover",Label=album?"Albumcover: "+song.Album:song.Artist+" – "+song.Title,Preview=jpeg,AlbumCover=album};
 }
}}
