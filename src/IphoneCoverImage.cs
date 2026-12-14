using System;using System.IO;using System.Drawing;using System.Drawing.Imaging;using System.Drawing.Drawing2D;using System.Linq;using System.Runtime.Serialization;
namespace Musikbox {
 [DataContract]public sealed class IphoneCoverRequest {
  [DataMember]public FavoriteTransferItem Track;[DataMember]public string JpegPath;[DataMember]public string Sha256;[DataMember(EmitDefaultValue=false)]public bool VerifyAlbum;[DataMember(EmitDefaultValue=false)]public bool UseTemporaryTrack;
 }
 public static class IphoneCoverImage {
  public static byte[] Prepare(byte[] bytes){
   if(bytes==null||bytes.Length==0||bytes.Length>20*1024*1024)throw new ArgumentException("Bitte ein gültiges Cover bis 20 MB wählen.");
   using(var input=new MemoryStream(bytes))using(var image=Image.FromStream(input)){
    if(image.Width<1||image.Height<1||image.Width>12000||image.Height>12000||(long)image.Width*image.Height>64000000)throw new ArgumentException("Coverabmessungen sind zu groß.");
    double factor=Math.Min(1d,1600d/Math.Max(image.Width,image.Height));int width=Math.Max(1,(int)Math.Round(image.Width*factor)),height=Math.Max(1,(int)Math.Round(image.Height*factor));
    using(var rgb=new Bitmap(width,height,PixelFormat.Format24bppRgb)){
     using(var g=Graphics.FromImage(rgb)){g.Clear(Color.White);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(image,new Rectangle(0,0,width,height));}
     using(var output=new MemoryStream())using(var parameters=new EncoderParameters(1)){parameters.Param[0]=new EncoderParameter(System.Drawing.Imaging.Encoder.Quality,92L);rgb.Save(output,ImageCodecInfo.GetImageEncoders().First(x=>x.FormatID==ImageFormat.Jpeg.Guid),parameters);return output.ToArray();}
    }
   }
  }
 }
}
