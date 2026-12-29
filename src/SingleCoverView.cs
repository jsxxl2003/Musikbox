using System;using System.IO;using System.Drawing;using System.Windows.Forms;
namespace Musikbox {
 // This view deliberately never resolves folder/album artwork.
 public sealed class SingleCoverView:ModernForm {
  public readonly PictureBox Preview=new PictureBox{Name="Singlecover-Vorschau",Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom,BackColor=ModernTheme.Background};
  public string SelectedArtwork{get;private set;}
  readonly Label status=new Label{Dock=DockStyle.Top,Height=30,AutoEllipsis=true,ForeColor=ModernTheme.Muted};
  readonly Button apply;
  public SingleCoverView(Song song){
   Text="Singlecover · "+song.Artist+" – "+song.Title;Size=new Size(650,650);MinimumSize=new Size(480,420);StartPosition=FormStartPosition.CenterParent;
   var body=new Panel{Dock=DockStyle.Fill,Padding=new Padding(16),BackColor=ModernTheme.Background};Controls.Add(body);
   var buttons=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=82,WrapContents=true,Padding=new Padding(0,8,0,0)};
   buttons.Controls.Add(MainView.StudioButton("Singlecover suchen …",()=>{using(var search=new CoverSearchView(song.Artist,song.Title))if(search.ShowDialog(this)==DialogResult.OK)Choose(search.SelectedArtwork);}));
   buttons.Controls.Add(MainView.StudioButton("Bilddatei wählen …",()=>{using(var file=new AppOpenFileDialog{Filter="Coverbilder|*.jpg;*.jpeg;*.png"})if(file.ShowDialog(this)==DialogResult.OK)Choose(file.FileName);}));
   apply=MainView.StudioButton("Übernehmen",()=>{TitleCoverChoice.Validate(SelectedArtwork);DialogResult=DialogResult.OK;},true);apply.Enabled=false;buttons.Controls.Add(apply);
   var close=MainView.StudioButton("Schließen",()=>DialogResult=DialogResult.Cancel);buttons.Controls.Add(close);CancelButton=close;
   body.Controls.Add(Preview);body.Controls.Add(status);body.Controls.Add(buttons);
   try{
    byte[] data=!String.IsNullOrEmpty(song.Artwork)&&File.Exists(song.Artwork)?File.ReadAllBytes(song.Artwork):MediaMetadata.Artwork(song.Source);
    if(data!=null&&data.Length>0){using(var stream=new MemoryStream(data))using(var image=Image.FromStream(stream))Preview.Image=new Bitmap(image);status.Text="Titelcover dieser Musikdatei";}
    else status.Text="In dieser Musikdatei ist kein Titelcover vorhanden.";
   }catch(Exception){status.Text="Das Titelcover dieser Musikdatei konnte nicht gelesen werden.";}
  }
  void Choose(string path){try{TitleCoverChoice.Validate(path);using(var image=Image.FromFile(path)){var next=new Bitmap(image);var previous=Preview.Image;Preview.Image=next;previous?.Dispose();}SelectedArtwork=path;status.Text="Ausgewähltes Singlecover · mit Übernehmen speichern";apply.Enabled=true;}catch(Exception ex){AppMessage.Show(this,ex.Message,"Cover nicht übernommen");}}
  protected override void Dispose(bool disposing){if(disposing){var image=Preview.Image;Preview.Image=null;image?.Dispose();}base.Dispose(disposing);}
 }
}
