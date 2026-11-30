using System;using System.IO;using System.Linq;using System.Drawing;using System.Windows.Forms;
namespace Musikbox {public partial class Controller {
 static Button CoverButton(string caption,Action action,bool primary=false){var button=MainView.StudioButton(caption,action,primary);button.Width=Math.Max(300,button.Width+22);if(button is StudioActionButton studio)studio.WrapText=true;return button;}
 void OpenCoverSubmodule(string page){var panel=ModulePage(page,"Die aktuelle Titelauswahl bleibt in der gemeinsamen Liste verfügbar.");var buttons=ModuleButtons(panel);if(page=="Coversuche")buttons.Controls.Add(CoverButton("Titelcover suchen / auswählen",()=>Run(SearchCover),true));
  if(page=="Coverbearbeitung"){buttons.Controls.Add(CoverButton("Ordnercover bearbeiten",()=>Run(DesignCover),true));buttons.Controls.Add(CoverButton("Titelcover ersetzen",()=>Run(SearchCover)));}
  if(page=="Covergestaltung"){buttons.Controls.Add(CoverButton("Ordnercover gestalten",()=>Run(DesignCover),true));buttons.Controls.Add(CoverButton("Cover-Serie",()=>Run(CoverSeries)));}
  if(page=="Cover zuweisen / exportieren"){buttons.Controls.Add(CoverButton("Ordnercover zuweisen",()=>Run(SetCover),true));buttons.Controls.Add(CoverButton("Titelcover zuweisen",()=>Run(SearchCover)));buttons.Controls.Add(CoverButton("Cover als Bild exportieren",()=>Run(ExportCoverImage)));}
  buttons.Controls.Add(CoverButton("an iPhone senden",()=>Run(SendToIphone)));
  v.ShowModule(panel,paths=>SelectWorkingPaths(paths));
 }
 void ExportCoverImage(){var song=v.LibraryMode=="Ordner"?null:SelectedSong;byte[] bytes=null;if(song!=null){if(!String.IsNullOrEmpty(song.Artwork)&&File.Exists(song.Artwork))bytes=File.ReadAllBytes(song.Artwork);else if(File.Exists(song.Source))bytes=MediaMetadata.Artwork(song.Source);}if(bytes==null&&Current!=null&&!String.IsNullOrEmpty(Current.Cover)&&File.Exists(Current.Cover))bytes=File.ReadAllBytes(Current.Cover);if(bytes==null)throw new Exception("Die Auswahl enthält kein Cover.");using(var d=new AppSaveFileDialog{Filter="JPEG-Bild|*.jpg|PNG-Bild|*.png",FileName="Cover.jpg"})if(d.ShowDialog(v)==DialogResult.OK)using(var stream=new MemoryStream(bytes))using(var image=Image.FromStream(stream))image.Save(d.FileName,Path.GetExtension(d.FileName).Equals(".png",StringComparison.OrdinalIgnoreCase)?System.Drawing.Imaging.ImageFormat.Png:System.Drawing.Imaging.ImageFormat.Jpeg);}
}}
