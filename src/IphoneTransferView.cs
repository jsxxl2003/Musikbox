using System;using System.Drawing;using System.IO;using System.Windows.Forms;
namespace Musikbox {
 public sealed class IphoneTransferProgress:Control {
  int value;public int Minimum{get;set;}public int Maximum{get;set;}=100;public int Value{get{return value;}set{this.value=value;Invalidate();}}
  public IphoneTransferProgress(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);BackColor=ModernTheme.Navy;Tag="StudioExact";}
  protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(ModernTheme.Navy);int width=(int)(ClientSize.Width*Math.Max(0,Math.Min(1,(Value-Minimum)/(double)Math.Max(1,Maximum-Minimum))));using(var fill=new SolidBrush(ModernTheme.Accent))e.Graphics.FillRectangle(fill,0,0,width,ClientSize.Height);}
 }
 public sealed class IphoneTransferView:ModernForm {
  public readonly Label Instructions=new Label{AutoSize=true,Dock=DockStyle.Fill,Padding=new Padding(12),Margin=Padding.Empty};
  public readonly TextBox Status=new StudioTextBox{Multiline=true,ReadOnly=true,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Vertical,BorderStyle=BorderStyle.None,Margin=Padding.Empty};
  public readonly Button StartTransfer=MainView.StudioButton("Auf iPhone übernehmen",()=>{},true),CloseTransfer=MainView.StudioButton("Schließen",()=>{}),OpenReport=MainView.StudioButton("Berichtordner öffnen",()=>{});
  public readonly Button CancelTransfer=MainView.StudioButton("Abbrechen",()=>{});
  public readonly CheckBox Files=new CheckBox{Text="MP3-Dateien",AutoSize=true};
  public void BackgroundVerification(){Hide();}
  public readonly CheckBox Favorites=new CheckBox{Text="Favoriten",AutoSize=true},Covers=new CheckBox{Text="Titelcover",AutoSize=true},AlbumCovers=new CheckBox{Text="Albumcover",AutoSize=true,Visible=false};
  public readonly Button ChooseCover=MainView.StudioButton("Cover auswählen",()=>{});
  public readonly Label TransferCount=new Label{Dock=DockStyle.Top,Height=25,Text="Übertragung noch nicht gestartet",Padding=new Padding(5,3,0,0)};
  public readonly IphoneTransferProgress TransferProgress=new IphoneTransferProgress{Dock=DockStyle.Bottom,Height=10,Minimum=0,Maximum=100};
  public void SetFileProgress(int done,int total){TransferCount.Text="Neue MP3s bereitgestellt: "+done+" / "+total+" · Abschlussprüfung folgt";TransferProgress.Value=total<=0?0:Math.Max(0,Math.Min(100,(int)(100L*done/total)));}
  readonly PictureBox picture=new PictureBox{Dock=DockStyle.Left,Width=240,SizeMode=PictureBoxSizeMode.Zoom,Visible=false};
  public void SetPreview(byte[] bytes){var previous=picture.Image;picture.Image=null;if(bytes!=null)using(var stream=new MemoryStream(bytes))using(var image=Image.FromStream(stream))picture.Image=new Bitmap(image);previous?.Dispose();picture.Visible=picture.Image!=null;}
  public IphoneTransferView(string title,string helpText,byte[] preview){
   Text=title;Width=preview==null?760:850;Height=preview==null?460:520;MinimumSize=new Size(500,400);StartPosition=FormStartPosition.CenterParent;
   var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Margin=Padding.Empty,Padding=Padding.Empty};layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));Controls.Add(layout);
   Instructions.Text=helpText;layout.Controls.Add(Instructions,0,0);
   var options=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Padding=new Padding(10),Margin=Padding.Empty};options.Controls.Add(Files);options.Controls.Add(Favorites);options.Controls.Add(Covers);options.Controls.Add(AlbumCovers);options.Controls.Add(ChooseCover);layout.Controls.Add(options,0,1);
   var body=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty};body.Controls.Add(Status);var progress=new Panel{Dock=DockStyle.Top,Height=40};progress.Controls.Add(TransferCount);progress.Controls.Add(TransferProgress);body.Controls.Add(progress);layout.Controls.Add(body,0,2);
   body.Controls.Add(picture);SetPreview(preview);Disposed+=(s,e)=>picture.Image?.Dispose();
   var buttons=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Padding=new Padding(10),Margin=Padding.Empty,WrapContents=true};buttons.Controls.Add(StartTransfer);CancelTransfer.Enabled=false;buttons.Controls.Add(CancelTransfer);buttons.Controls.Add(CloseTransfer);buttons.Controls.Add(OpenReport);OpenReport.Enabled=false;layout.Controls.Add(buttons,0,3);ModernTheme.Apply(this);
  }
 }
}
