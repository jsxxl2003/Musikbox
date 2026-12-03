using System;using System.IO;using System.Linq;using System.Drawing;using System.Collections.Generic;using System.Runtime.Serialization.Json;using System.Diagnostics;using System.Threading.Tasks;using System.Windows.Forms;
namespace Musikbox {public partial class Controller {
 FavoriteChoices favoriteChoices;
 void InitializeFavorites(){
  favoriteChoices=new FavoriteChoices(Path.Combine(PortablePaths.Data,"Favoriten.json"),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Musikbox-Werkstatt","Favoriten.json"));
  if(!v.Songs.Columns.Contains("Favorit")){var column=new DataGridViewTextBoxColumn{Name="Favorit",HeaderText="★",Width=58,MinimumWidth=45,ReadOnly=true,SortMode=DataGridViewColumnSortMode.Automatic};v.Songs.Columns.Add(column);column.DisplayIndex=0;column.DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleCenter;column.HeaderCell.ToolTipText="Apple-Favorit · Anklicken zum Setzen/Entfernen";}
  v.Songs.Columns["Favorit"].SortMode=DataGridViewColumnSortMode.Automatic;
  v.Songs.Columns["Favorit"].HeaderCell.ToolTipText="Nach Favoriten sortieren · erneut klicken zum Umkehren";
  v.Songs.SortCompare+=(s,e)=>{if(e.Column.Name!="Favorit")return;var a=v.Songs.Rows[e.RowIndex1].Tag as Song;var b=v.Songs.Rows[e.RowIndex2].Tag as Song;bool first=a!=null&&(favoriteChoices.Get(a.Source)??a.Favorite??false);bool second=b!=null&&(favoriteChoices.Get(b.Source)??b.Favorite??false);e.SortResult=second.CompareTo(first);e.Handled=true;};
  v.Songs.CellFormatting+=(s,e)=>{if(e.RowIndex<0||e.RowIndex>=v.Songs.Rows.Count||e.ColumnIndex<0||e.ColumnIndex>=v.Songs.Columns.Count||v.Songs.Columns[e.ColumnIndex].Name!="Favorit")return;var song=v.Songs.Rows[e.RowIndex].Tag as Song;if(song==null)return;bool? value=favoriteChoices.Get(song.Source)??song.Favorite;if(!song.Favorite.HasValue&&value.HasValue)song.Favorite=value;e.Value=value==true?"★":"☆";e.CellStyle.ForeColor=value==true?Color.Gold:ModernTheme.Muted;e.CellStyle.SelectionForeColor=e.CellStyle.ForeColor;e.FormattingApplied=true;};
  v.Songs.CellClick+=(s,e)=>{if(busy||e.RowIndex<0||e.ColumnIndex<0||v.Songs.Columns[e.ColumnIndex].Name!="Favorit")return;var song=v.Songs.Rows[e.RowIndex].Tag as Song;if(song!=null)SetFavorite(new[]{song},!(favoriteChoices.Get(song.Source)??song.Favorite??false));};
  v.Songs.CellToolTipTextNeeded+=(s,e)=>{if(e.RowIndex>=0&&e.ColumnIndex>=0&&v.Songs.Columns[e.ColumnIndex].Name=="Favorit")e.ToolTipText="Stern anklicken; danach an iPhone senden. Nicht markierte Titel bleiben unverändert.";};
  if(v.Songs.ContextMenuStrip!=null){v.Songs.ContextMenuStrip.Items.Add(new ToolStripSeparator());v.Songs.ContextMenuStrip.Items.Add("★ Favorit setzen (Auswahl)",null,(s,e)=>SetFavorite(SelectedSongs(),true));v.Songs.ContextMenuStrip.Items.Add("☆ Favorit entfernen (Auswahl)",null,(s,e)=>SetFavorite(SelectedSongs(),false));}
  v.TagEditor.AppleFavoritesRequested+=()=>Run(SendToIphone);
  v.Groups.SelectionChanged+=(s,e)=>QueueSelectionCounters();
  v.FormClosed+=(s,e)=>{foreach(var song in AllSongs)if(song.Favorite.HasValue&&!favoriteChoices.Get(song.Source).HasValue)favoriteChoices.Set(song.Source,song.Favorite.Value);};
 }
 void SetFavorite(IEnumerable<Song> songs,bool value){if(busy)return;int count=0;foreach(var song in songs){song.Favorite=value;favoriteChoices.Set(song.Source,value);count++;}v.Songs.Invalidate();UpdateSelectionCounters(true);v.Status.Text=count+" Favoritenwünsche gespeichert · an iPhone senden zum Übertragen.";}
}}
