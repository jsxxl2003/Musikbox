using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Text.RegularExpressions;
namespace Musikbox {
 public static class StudioPreferences {
 static string FilePath(string key){if(!Regex.IsMatch(key,@"^[A-Za-z0-9_-]+$"))throw new ArgumentException("Ungültiger Einstellungsschlüssel.");return Path.Combine(PortablePaths.Data,key+".txt");}
 public static string Get(string key,string fallback=""){try{string p=FilePath(key);return File.Exists(p)?File.ReadAllText(p):fallback;}catch{return fallback;}}
 public static void Set(string key,string value){Directory.CreateDirectory(PortablePaths.Data);string p=FilePath(key),temp=p+"."+Guid.NewGuid().ToString("N")+".tmp";try{File.WriteAllText(temp,value??"");File.Move(temp,p,true);}finally{if(File.Exists(temp))File.Delete(temp);}}
 static string VideoFolderPath(){return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Musikbox-Werkstatt","Video-Audio-Import-Ziel.txt");}
 public static string Folder(string key){string p=Get("Ziel-"+key);if(key=="Video-Audio-Import"){string shared=VideoFolderPath();if(File.Exists(shared)){p=File.ReadAllText(shared).Trim();if(!String.IsNullOrWhiteSpace(p))return p;}if(!String.IsNullOrWhiteSpace(p)){SaveFolder(key,p);return p;}return "";}if(Directory.Exists(p))return p;p=Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);return Directory.Exists(p)?p:PortablePaths.Data;}
 public static void SaveFolder(string key,string path){if(!Directory.Exists(path))throw new DirectoryNotFoundException(path);string full=Path.GetFullPath(path);if(key=="Video-Audio-Import"){string shared=VideoFolderPath();Directory.CreateDirectory(Path.GetDirectoryName(shared));string temp=shared+"."+Guid.NewGuid().ToString("N")+".tmp";try{File.WriteAllText(temp,full);File.Move(temp,shared,true);}finally{if(File.Exists(temp))File.Delete(temp);}}else Set("Ziel-"+key,full);}
 }
 public static class OutputFormatSettings {
 public static readonly string[] Available={"artist","title","album","albumartist","discnumber","genre","track","year","_directory","acoustid_id","ordner"};
 public const string FilenamePattern="%artist% - %title%";
 public const string TagPattern="%artist% - %title% - %album% - %albumartist% - %discnumber% - %genre% - %track% - %year%";
 public static int ActiveMode{get{int mode;return Int32.TryParse(StudioPreferences.Get("Tag-Richtung","0"),out mode)&&mode>=0&&mode<=2?mode:0;}set{if(value<0||value>2)throw new ArgumentOutOfRangeException(nameof(value));StudioPreferences.Set("Tag-Richtung",value.ToString());}}
 public static string ForMode(int mode){if(mode<0||mode>2)throw new ArgumentOutOfRangeException(nameof(mode));return StudioPreferences.Get("Tag-Ausgabeformat-"+mode,mode==1?TagPattern:FilenamePattern);}
 public static void SaveForMode(int mode,string pattern){if(mode<0||mode>2)throw new ArgumentOutOfRangeException(nameof(mode));StudioPreferences.Set("Tag-Ausgabeformat-"+mode,pattern);}
 public static string InputPattern{get{return StudioPreferences.Get("Tag-Eingabeformat-2",FilenamePattern);}set{StudioPreferences.Set("Tag-Eingabeformat-2",value);}}
 public static string Pattern{get{return ForMode(ActiveMode);}set{SaveForMode(ActiveMode,value);}}
 public static string[] Keys(string pattern){return Regex.Matches(pattern??"",@"%([^%]+)%").Cast<Match>().Select(m=>m.Groups[1].Value.ToLowerInvariant()).Where(Available.Contains).Distinct().ToArray();}
 }
}