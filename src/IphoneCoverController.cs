using System;using System.IO;using System.Linq;using System.Security.Cryptography;using System.Runtime.Serialization.Json;using System.Windows.Forms;
namespace Musikbox {public partial class Controller {
 void TransferIphoneCover(){
  if(busy)return;v.Songs.EndEdit();var songs=SelectedSongs();if(songs.Count!=1){AppMessage.Show(v,"Für den ersten Cover-Versuch bitte genau einen Titel in der Titelliste markieren.");return;}
  var song=songs[0];if(!String.Equals(Path.GetExtension(song.Source),".mp3",StringComparison.OrdinalIgnoreCase)){AppMessage.Show(v,"Für den ersten Cover-Versuch bitte eine MP3-Datei wählen.");return;}
  byte[] source=null;if(!String.IsNullOrEmpty(song.Artwork)&&File.Exists(song.Artwork))source=File.ReadAllBytes(song.Artwork);else if(File.Exists(song.Source))source=MediaMetadata.Artwork(song.Source);
  if(source==null){using(var picker=new AppOpenFileDialog{Filter="Coverbilder|*.jpg;*.jpeg;*.png",Title="Cover für "+song.Artist+" – "+song.Title+" auswählen"}){if(picker.ShowDialog(v)!=DialogResult.OK)return;source=File.ReadAllBytes(picker.FileName);}}
  var jpeg=IphoneCoverImage.Prepare(source);string root=Path.Combine(PortablePaths.Data,"Apple-Cover",DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff"));Directory.CreateDirectory(root);string picture=Path.Combine(root,"Cover.jpg");File.WriteAllBytes(picture,jpeg);
  string digest;using(var sha=SHA256.Create())digest=BitConverter.ToString(sha.ComputeHash(jpeg)).Replace("-","");
  var request=new IphoneCoverRequest{Track=new FavoriteTransferItem{Source=song.Source,Artist=song.Artist,Title=song.Title,Album=song.Album,Duration=song.Duration},JpegPath=picture,Sha256=digest};
  string input=Path.Combine(root,"Auftrag.json");using(var file=File.Create(input))new DataContractJsonSerializer(typeof(IphoneCoverRequest)).WriteObject(file,request);
  ShowIphoneTransfer(root,input,"--cover","Cover auf iPhone übernehmen",song.Artist+" – "+song.Title+"\r\niPhone anschließen/entsperren. Musik-App und CopyTrans schließen.\r\nApple Music kann dabei auch das zugehörige Albumcover aktualisieren.",jpeg);
 }
}}
