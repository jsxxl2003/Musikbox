using System;using System.IO;using System.Linq;using System.Drawing;using System.Collections.Generic;using System.Runtime.Serialization.Json;using System.Diagnostics;using System.Threading.Tasks;using System.Windows.Forms;
namespace Musikbox {public partial class Controller {
 FavoriteChoices favoriteChoices;
 void InitializeFavorites(){
  favoriteChoices=new FavoriteChoices(Path.Combine(PortablePaths.Data,"Favoriten.json"),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Musikbox-Werkstatt","Favoriten.json"));
  if(!v.Songs.Columns.Contains("Favorit")){var column=new DataGridViewTextBoxColumn{Name="Favorit",HeaderText="★",Width=58,MinimumWidth=45,ReadOnly=true,SortMode=DataGridViewColumnSortMode.NotSortable};v.Songs.Columns.Add(column);column.DisplayIndex=0;column.DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleCenter;column.HeaderCell.ToolTipText="Apple-Favorit · Anklicken zum Setzen/Entfernen";}
  v.Songs.CellFormatting+=(s,e)=>{if(e.RowIndex<0||v.Songs.Columns[e.ColumnIndex].Name!="Favorit")return;var song=v.Songs.Rows[e.RowIndex].Tag as Song;if(song==null)return;bool? value=favoriteChoices.Get(song.Source)??song.Favorite;if(!song.Favorite.HasValue&&value.HasValue)song.Favorite=value;e.Value=value==true?"★":"☆";e.CellStyle.ForeColor=value==true?Color.Gold:ModernTheme.Muted;e.CellStyle.SelectionForeColor=e.CellStyle.ForeColor;e.FormattingApplied=true;};
  v.Songs.CellClick+=(s,e)=>{if(busy||e.RowIndex<0||e.ColumnIndex<0||v.Songs.Columns[e.ColumnIndex].Name!="Favorit")return;var song=v.Songs.Rows[e.RowIndex].Tag as Song;if(song!=null)SetFavorite(new[]{song},!(favoriteChoices.Get(song.Source)??song.Favorite??false));};
  v.Songs.CellToolTipTextNeeded+=(s,e)=>{if(e.RowIndex>=0&&e.ColumnIndex>=0&&v.Songs.Columns[e.ColumnIndex].Name=="Favorit")e.ToolTipText="Stern anklicken; danach Apple-Favoriten übernehmen. Nicht markierte Titel bleiben unverändert.";};
  if(v.Songs.ContextMenuStrip!=null){v.Songs.ContextMenuStrip.Items.Add(new ToolStripSeparator());v.Songs.ContextMenuStrip.Items.Add("★ Favorit setzen (Auswahl)",null,(s,e)=>SetFavorite(SelectedSongs(),true));v.Songs.ContextMenuStrip.Items.Add("☆ Favorit entfernen (Auswahl)",null,(s,e)=>SetFavorite(SelectedSongs(),false));v.Songs.ContextMenuStrip.Items.Add("Apple-Favoriten übernehmen …",null,(s,e)=>TransferAppleFavorites());v.Songs.ContextMenuStrip.Items.Add("Cover auf iPhone übernehmen …",null,(s,e)=>Run(TransferIphoneCover));}
  v.TagEditor.AppleFavoritesRequested+=TransferAppleFavorites;
  v.FormClosed+=(s,e)=>{foreach(var song in AllSongs)if(song.Favorite.HasValue&&!favoriteChoices.Get(song.Source).HasValue)favoriteChoices.Set(song.Source,song.Favorite.Value);};
 }
 void SetFavorite(IEnumerable<Song> songs,bool value){if(busy)return;int count=0;foreach(var song in songs){song.Favorite=value;favoriteChoices.Set(song.Source,value);count++;}v.Songs.Invalidate();v.Status.Text=count+" Favoritenwünsche gespeichert · Apple-Favoriten übernehmen zum Übertragen.";}
 void TransferAppleFavorites(){
  if(busy)return;v.Songs.EndEdit();var selected=SelectedSongs();if(selected.Count==0)selected=AllSongs.ToList();
  var items=selected.Select(song=>new{Song=song,Value=favoriteChoices.Get(song.Source)??song.Favorite}).Where(x=>x.Value.HasValue).GroupBy(x=>Path.GetFullPath(x.Song.Source),StringComparer.OrdinalIgnoreCase).Select(g=>g.First()).Select(x=>new FavoriteTransferItem{Source=x.Song.Source,Artist=x.Song.Artist,Title=x.Song.Title,Album=x.Song.Album,Duration=x.Song.Duration,Favorite=x.Value.Value}).ToList();
  if(items.Count==0){AppMessage.Show(v,"Bitte zuerst Sterne in der Titelliste setzen oder ausdrücklich entfernen.");return;}
  if(items.Count>499){AppMessage.Show(v,"Bitte höchstens 499 Titel pro Übernahme auswählen.");return;}
  string exe=PortablePaths.Tool(Path.Combine("Apple-Favoriten","Apple-Favoriten-Test.exe"));if(!File.Exists(exe)){AppMessage.Show(v,"Das Apple-Favoriten-Werkzeug fehlt. Bitte das vollständige neue Paket entpacken.");return;}
  string root=Path.Combine(PortablePaths.Data,"Apple-Favoriten",DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff"));Directory.CreateDirectory(root);string input=Path.Combine(root,"Auftrag.json");using(var f=File.Create(input))new DataContractJsonSerializer(typeof(List<FavoriteTransferItem>)).WriteObject(f,items);
  ShowIphoneTransfer(root,input,"--batch","Apple-Favoriten übernehmen",items.Count+" Titel · iPhone per USB anschließen und entsperren.\r\nMusik-App und CopyTrans für die Übernahme schließen. Sterne werden direkt aus der Werkstatt übertragen.",null);
 }
 void ShowIphoneTransfer(string root,string input,string command,string title,string helpText,byte[] preview){
  string exe=PortablePaths.Tool(Path.Combine("Apple-Favoriten","Apple-Favoriten-Test.exe"));if(!File.Exists(exe)){AppMessage.Show(v,"Das iPhone-Werkzeug fehlt. Bitte das vollständige Paket entpacken.");return;}
  using(var dialog=new ModernForm{Text=title,Width=preview==null?720:850,Height=preview==null?400:460,StartPosition=FormStartPosition.CenterParent}){
   var help=new Label{Dock=DockStyle.Top,Height=85,Padding=new Padding(12),Text=helpText};
   var status=new TextBox{Multiline=true,ReadOnly=true,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Vertical};var buttons=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=60,Padding=new Padding(10)};var start=MainView.StudioButton("Auf iPhone übernehmen",()=>{},true);var close=MainView.StudioButton("Schließen",()=>dialog.Close());var reportOpen=MainView.StudioButton("Berichtordner öffnen",()=>Process.Start(new ProcessStartInfo(root){UseShellExecute=true}));reportOpen.Enabled=false;buttons.Controls.Add(start);buttons.Controls.Add(close);buttons.Controls.Add(reportOpen);dialog.Controls.Add(status);if(preview!=null){using(var stream=new MemoryStream(preview))using(var image=Image.FromStream(stream)){var picture=new PictureBox{Dock=DockStyle.Left,Width=240,SizeMode=PictureBoxSizeMode.Zoom,Image=new Bitmap(image)};dialog.Controls.Add(picture);dialog.FormClosed+=(sender,args)=>picture.Image.Dispose();}}dialog.Controls.Add(help);dialog.Controls.Add(buttons);ModernTheme.Apply(dialog);
   var progressTimer=new System.Windows.Forms.Timer{Interval=500};progressTimer.Tick+=(sender,args)=>{try{string log=Path.Combine(root,"Protokoll.txt");if(File.Exists(log)){status.Text=String.Join(Environment.NewLine,File.ReadAllLines(log).Reverse().Take(12).Reverse());status.SelectionStart=status.TextLength;status.ScrollToCaret();}}catch(IOException){}};dialog.FormClosed+=(sender,args)=>progressTimer.Dispose();
   bool running=false;dialog.FormClosing+=(s,e)=>{if(running)e.Cancel=true;};
   start.Click+=async(s,e)=>{
    if(running)return;running=true;start.Enabled=false;close.Enabled=false;SetBusy(true);progressTimer.Start();status.Text="iPhone verbinden und Übertragung starten …";
    try{
     await Task.Run(()=>{var info=new ProcessStartInfo(exe){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Path.GetDirectoryName(exe)};info.ArgumentList.Add(command);info.ArgumentList.Add(input);info.ArgumentList.Add(root);using(var process=Process.Start(info)){if(!process.WaitForExit(180000)){process.Kill(true);throw new TimeoutException("Zeitlimit erreicht. Bitte das Ergebnis auf dem iPhone prüfen; keine automatische Wiederholung.");}}});
     FavoriteTransferResult result;using(var f=File.OpenRead(Path.Combine(root,"Ergebnis.json")))result=(FavoriteTransferResult)new DataContractJsonSerializer(typeof(FavoriteTransferResult)).ReadObject(f);status.Text=result.Message+"\r\nBericht: "+root;v.Status.Text=result.Message;
     if(result.Success&&result.Items!=null)foreach(var entry in result.Items.Where(x=>x.Verified)){favoriteChoices.Set(entry.Source,entry.Favorite);}v.Songs.Invalidate();
    }catch(Exception ex){status.Text=ex.Message+"\r\nBericht: "+root;}
    finally{progressTimer.Stop();running=false;SetBusy(false);close.Enabled=true;reportOpen.Enabled=true;}
   };
   dialog.ShowDialog(v);
  }
 }
}}
