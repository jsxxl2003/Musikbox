using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Musikbox {
 public sealed class SourceTags {
  public string artist {get;set;}="";
  public string title {get;set;}="";
  public string album {get;set;}="";
  public string year {get;set;}="";
  public string cover {get;set;}="";
 }
 public static class Mp3Source {
  public const long MaxBytes=160L*1024*1024;
  public const string Home="https://myfreemp3.ink/";
  public static bool Allowed(string address){
   if(!Uri.TryCreate(address,UriKind.Absolute,out var uri)||uri.Scheme!="https"||!uri.IsDefaultPort||uri.UserInfo.Length!=0)return false;
   var host=uri.IdnHost.ToLowerInvariant();
   return host=="myfreemp3.ink"||host.EndsWith(".myfreemp3.ink",StringComparison.Ordinal);
  }
  static string Clean(string text){
   var s=Regex.Replace(text??"","[\\p{C}\\s]+"," ").Trim();
   return s.Length<=240?s:"";
  }
  static void Verify(string path){
   var info=new FileInfo(path);
   if(!info.Exists||info.Length<512||info.Length>MaxBytes)throw new IOException("Keine gültige MP3 oder Datei größer als 160 MB.");
   using(var stream=File.OpenRead(path)){
    int a=stream.ReadByte(),b=stream.ReadByte(),c=stream.ReadByte();
    if(!(a==73&&b==68&&c==51)&&!(a==255&&(b&0xe6)==0xe2))throw new IOException("Der Download enthält keine MP3-Audiodaten.");
   }
   using(var file=TagLib.File.Create(path)){
    if(file.Properties.Duration.TotalSeconds<=0||file.Properties.AudioBitrate<=0||
       !file.Properties.Codecs.OfType<TagLib.Mpeg.AudioHeader>().Any(x=>x.AudioLayer==3))
     throw new IOException("Keine lesbare MPEG-Layer-III-Tonspur.");
   }
  }
  public static SourceTags Inspect(string path,SourceTags hints){
   Verify(path);
   using(var f=TagLib.File.Create(path)){
    return new SourceTags{
     artist=Clean(f.Tag.Performers.Length>0?string.Join("; ",f.Tag.Performers):hints.artist),
     title=Clean(string.IsNullOrWhiteSpace(f.Tag.Title)?hints.title:f.Tag.Title),
     album=Clean(string.IsNullOrWhiteSpace(f.Tag.Album)?hints.album:f.Tag.Album),
     year=f.Tag.Year>0?f.Tag.Year.ToString():Clean(hints.year),
     cover=f.Tag.Pictures.Length==0?hints.cover:""
    };
   }
  }
  public static string Save(string source,string folder,SourceTags tags){
   if(!Directory.Exists(folder))throw new IOException("Bitte einen vorhandenen Zielordner wählen.");
   if(new FileInfo(source).Length>MaxBytes)throw new IOException("Die Datei ist größer als 160 MB.");
   string tmp=Path.Combine(folder,".mw-"+Guid.NewGuid().ToString("N")+".mp3");
   try{
    File.Copy(source,tmp,false);
    File.SetAttributes(tmp,FileAttributes.Normal);
    Verify(tmp);
    string artist=Clean(tags.artist),title=Clean(tags.title);
    if(artist.Length==0||title.Length==0)throw new IOException("Bitte Interpret und Titel eintragen.");
    using(var file=TagLib.File.Create(tmp)){
     var tag=file.Tag;bool changed=false;
     if(string.Join("; ",tag.Performers)!=artist){tag.Performers=new[]{artist};changed=true;}
     if(tag.Title!=title){tag.Title=title;changed=true;}
     if(string.IsNullOrWhiteSpace(tag.Album)&&!string.IsNullOrWhiteSpace(tags.album)){tag.Album=Clean(tags.album);changed=true;}
     if(tag.Year==0&&uint.TryParse(tags.year,out var year)&&year>=1000&&year<=9999){tag.Year=year;changed=true;}
     if(tag.Pictures.Length==0&&tags.cover!=null&&tags.cover.StartsWith("data:image/jpeg;base64,",StringComparison.Ordinal)&&tags.cover.Length<2500000){
      try{
       var bytes=Convert.FromBase64String(tags.cover.Substring(23));
       using(var ms=new MemoryStream(bytes))
       using(var picture=System.Drawing.Image.FromStream(ms,true,true)){
        if(picture.Width<=1200&&picture.Height<=1200){
         tag.Pictures=new TagLib.IPicture[]{new TagLib.Picture(new TagLib.ByteVector(bytes)){Type=TagLib.PictureType.FrontCover,MimeType="image/jpeg"}};
         changed=true;
        }
       }
      }catch(ArgumentException){}catch(FormatException){}
     }
     if(changed)file.Save();
    }
    Verify(tmp);
    string name=new string((artist+" - "+title).Select(c=>Path.GetInvalidFileNameChars().Contains(c)?'_':c).ToArray());
    if(name.Length>160)name=name.Substring(0,160);
    name=name.TrimEnd(' ','.');
    var dest=Path.Combine(folder,name+".mp3");
    for(int i=2;File.Exists(dest)||Directory.Exists(dest);i++)dest=Path.Combine(folder,name+" ("+i+").mp3");
    File.Move(tmp,dest);return dest;
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
  }
 }
}
