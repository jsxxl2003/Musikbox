using System;using System.Drawing;using System.IO;using System.Windows.Forms;
namespace Musikbox {
 public sealed class IphoneTransferView:ModernForm {
  public readonly Label Instructions=new Label{AutoSize=true,Dock=DockStyle.Fill,Padding=new Padding(12),Margin=Padding.Empty};
  public readonly TextBox Status=new TextBox{Multiline=true,ReadOnly=true,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Vertical,Margin=Padding.Empty};
  public readonly Button StartTransfer=MainView.StudioButton("Auf iPhone übernehmen",()=>{},true),CloseTransfer=MainView.StudioButton("Schließen",()=>{}),OpenReport=MainView.StudioButton("Berichtordner öffnen",()=>{});
  public readonly Button CancelTransfer=MainView.StudioButton("Abbrechen",()=>{});
  public readonly Label SeriesSummary=new Label{Dock=DockStyle.Top,Height=28,AutoEllipsis=true,Visible=false};
  public readonly ProgressBar SeriesProgress=new StudioProgressBar{Dock=DockStyle.Top,Height=8,Maximum=100,Visible=false};
  public readonly CheckBox Files=new CheckBox{Text="MP3-Dateien",AutoSize=true};
  public void BackgroundVerification(){Hide();}
  public readonly CheckBox Favorites=new CheckBox{Text="Favoriten",AutoSize=true},Covers=new CheckBox{Text="Cover",AutoSize=true};
  public readonly Button ChooseCover=MainView.StudioButton("Cover auswählen",()=>{});
  readonly PictureBox picture=new PictureBox{Dock=DockStyle.Left,Width=240,SizeMode=PictureBoxSizeMode.Zoom,Visible=false};
  public void SetPreview(byte[] bytes){var previous=picture.Image;picture.Image=null;if(bytes!=null)using(var stream=new MemoryStream(bytes))using(var image=Image.FromStream(stream))picture.Image=new Bitmap(image);previous?.Dispose();picture.Visible=picture.Image!=null;}
  public IphoneTransferView(string title,string helpText,byte[] preview){
   Text=title;Width=preview==null?760:850;Height=preview==null?460:520;MinimumSize=new Size(500,400);StartPosition=FormStartPosition.CenterParent;
   var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Margin=Padding.Empty,Padding=Padding.Empty};layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));Controls.Add(layout);
   Instructions.Text=helpText;layout.Controls.Add(Instructions,0,0);
   var options=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Padding=new Padding(10),Margin=Padding.Empty};options.Controls.Add(Files);options.Controls.Add(Favorites);options.Controls.Add(Covers);options.Controls.Add(ChooseCover);layout.Controls.Add(options,0,1);
   var body=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty};body.Controls.Add(Status);body.Controls.Add(SeriesSummary);body.Controls.Add(SeriesProgress);layout.Controls.Add(body,0,2);
   body.Controls.Add(picture);SetPreview(preview);Disposed+=(s,e)=>picture.Image?.Dispose();
   var buttons=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Padding=new Padding(10),Margin=Padding.Empty,WrapContents=true};buttons.Controls.Add(StartTransfer);buttons.Controls.Add(CancelTransfer);CancelTransfer.Enabled=false;buttons.Controls.Add(CloseTransfer);buttons.Controls.Add(OpenReport);OpenReport.Enabled=false;layout.Controls.Add(buttons,0,3);ModernTheme.Apply(this);
  }
 }
}
