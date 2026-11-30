using System;using System.Drawing;using System.Linq;using System.Collections.Generic;using System.Windows.Forms;
namespace Musikbox {
 public class SideTagEditor:UserControl {
  public event Action ApplyRequested,WriteFilesRequested,TrackNumbersRequested,AppleFavoritesRequested;
  public Func<string,IEnumerable<string>> SuggestionProvider;
  public readonly Dictionary<string,StudioComboBox> Choices=new Dictionary<string,StudioComboBox>();
  public readonly TextBox Artist=Field(),Title=Field(),Album=Field(),Year=Field(),Genre=Field(),Comment=Field(),Track=Field(),Acoustid=Field(),DirectoryName=Field(),FolderName=Field(),AlbumArtist=Field(),DiscNumber=Field();
  public readonly CheckBox ChangeArtist=Flag("Interpret"),ChangeTitle=Flag("Titel"),ChangeAlbum=Flag("Album"),ChangeYear=Flag("Jahr"),ChangeGenre=Flag("Genre"),ChangeComment=Flag("Kommentar"),ChangeTrack=Flag("Track"),ChangeAcoustid=Flag("AcoustID"),ChangeAlbumArtist=Flag("Album-Interpret"),ChangeDiscNumber=Flag("CD-Nummer");
  public readonly Label SaveProgress=new Label{Text="",AutoSize=false,ForeColor=Color.White,BackColor=Color.Transparent,TextAlign=ContentAlignment.MiddleLeft,Visible=false};readonly StudioPanel card=new StudioPanel();readonly Label heading;readonly StudioActionButton apply;readonly Dictionary<string,StudioPanel> boxes=new Dictionary<string,StudioPanel>();readonly Dictionary<string,Label> labels=new Dictionary<string,Label>();readonly Dictionary<string,TextBox> fields;List<Song> currentSelection=new List<Song>();string currentTheme="";bool loading;string displayPattern=OutputFormatSettings.Pattern;
  public const string DefaultFields=OutputFormatSettings.FilenamePattern;
  public readonly StudioActionButton AppleFavoritesButton=new StudioActionButton{Text="Apple-Favoriten übernehmen",Name="Apple-Favoriten"};
  public readonly StudioActionButton TrackNumbers=new StudioActionButton{Text="Track-Nummern-Assistent",Name="Track-Nummern-Assistent"};
  static TextBox Field(){return new StudioTextBox{BorderStyle=BorderStyle.None,Font=StudioDrawing.Font(12),BackColor=StudioDrawing.Hex("#272537"),ForeColor=Color.White,Tag="StudioExact"};}static CheckBox Flag(string s){return new CheckBox{Text=s,Visible=false};}
  public bool Pending{get{return new[]{ChangeArtist,ChangeTitle,ChangeAlbum,ChangeYear,ChangeGenre,ChangeComment,ChangeTrack,ChangeAcoustid,ChangeAlbumArtist,ChangeDiscNumber}.Any(f=>f.Checked);}}
  public SideTagEditor(){Tag="StudioExact";BackColor=Color.Transparent;Dock=DockStyle.Fill;Height=410;card.Dock=DockStyle.Fill;Controls.Add(card);heading=new StudioLabel{Text="",TextPixels=17,Bold=true,Font=StudioDrawing.Font(17,true),ForeColor=ModernTheme.Ink,BackColor=Color.Transparent,Tag="StudioExact"};card.Controls.Add(heading);apply=new StudioActionButton{Text="Speichern",Primary=true};apply.Click+=(s,e)=>{if(ApplyRequested!=null)ApplyRequested();};card.Controls.Add(apply);card.Controls.Add(SaveProgress);
   fields=new Dictionary<string,TextBox>{{"artist",Artist},{"title",Title},{"album",Album},{"year",Year},{"genre",Genre},{"track",Track},{"acoustid_id",Acoustid},{"albumartist",AlbumArtist},{"discnumber",DiscNumber},{"_directory",DirectoryName},{"ordner",FolderName}};
   string[] names={"Interpret","Titel","Album","Jahr","Genre","Track","AcoustID","Album\nInterpret","CD-Nummer","Quellordner","Ordner"};var flags=new[]{ChangeArtist,ChangeTitle,ChangeAlbum,ChangeYear,ChangeGenre,ChangeTrack,ChangeAcoustid,ChangeAlbumArtist,ChangeDiscNumber};int i=0;
   foreach(var pair in fields){string key=pair.Key;var label=new StudioLabel{Text=names[i],TextPixels=12,Font=StudioDrawing.Font(12),TextAlign=ContentAlignment.MiddleLeft,ForeColor=ModernTheme.Muted,BackColor=Color.Transparent,Tag="StudioExact"};labels.Add(key,label);card.Controls.Add(label);var box=new StudioPanel{Radius=7,Fill=StudioDrawing.Hex("#272537"),Gradient=false,Border=ModernTheme.Edge};box.Controls.Add(pair.Value);boxes.Add(key,box);card.Controls.Add(box);if(i<flags.Length){var flag=flags[i];pair.Value.TextChanged+=(s,e)=>{if(!loading)flag.Checked=true;};}i++;}
   foreach(string key in new[]{"album","albumartist","genre"}){
    var field=fields[key];var picker=new StudioComboBox{Name="MetadataChoices-"+key,AccessibleName=labels[key].Text.Replace('\n',' ')+" auswählen",DropDownStyle=ComboBoxStyle.DropDownList,ArrowOnly=true,MaxDropDownItems=12,BackColor=StudioDrawing.Hex("#272537"),Tag="StudioExact",Enabled=false};Choices.Add(key,picker);boxes[key].Controls.Add(picker);
    picker.DropDown+=(sender,e)=>{var values=Suggestions(key);picker.Items.Clear();picker.Items.AddRange(values.Cast<object>().ToArray());picker.SelectedIndex=Array.FindIndex(values,x=>String.Equals(x,field.Text,StringComparison.OrdinalIgnoreCase));};
    picker.SelectionChangeCommitted+=(sender,e)=>{if(picker.SelectedItem!=null&&!field.ReadOnly)field.Text=picker.SelectedItem.ToString();};
    field.KeyDown+=(sender,e)=>{if(!field.ReadOnly&&(e.KeyCode==Keys.F4||(e.Alt&&e.KeyCode==Keys.Down))){picker.DroppedDown=true;e.Handled=e.SuppressKeyPress=true;}};
   }
   DirectoryName.ReadOnly=FolderName.ReadOnly=true;
   var menu=new ContextMenuStrip{BackColor=ModernTheme.Silver,ForeColor=ModernTheme.Ink};
   menu.Items.Add("Metadatenfelder auswählen …",null,(sender,e)=>ChooseFields());
   menu.Items.Add("Apple-Favoriten übernehmen …",null,(sender,e)=>AppleFavoritesRequested?.Invoke());
   menu.ShowImageMargin=false;
   ModernTheme.StyleMenu(menu);
   card.ContextMenuStrip=menu;
   card.Controls.Add(AppleFavoritesButton);AppleFavoritesButton.Click+=(sender,e)=>AppleFavoritesRequested?.Invoke();
   TrackNumbers.Click+=(sender,e)=>TrackNumbersRequested?.Invoke();
   card.Controls.Add(TrackNumbers);
   Resize+=(sender,e)=>Arrange();
   Arrange();
  }
  public string[] Suggestions(string key){
   var values=SuggestionProvider==null?Enumerable.Empty<string>():SuggestionProvider(key)??Enumerable.Empty<string>();
   if(fields.ContainsKey(key))values=values.Concat(new[]{fields[key].Text});
   return values.Where(x=>!String.IsNullOrWhiteSpace(x)).Select(x=>x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x=>x,StringComparer.CurrentCultureIgnoreCase).ToArray();
  }
  void ChooseFields(){using(var dialog=new OutputFormatView(displayPattern))if(dialog.ShowDialog(FindForm())==DialogResult.OK){OutputFormatSettings.Pattern=dialog.Pattern;ApplyFormat();}}
  public void ApplyFormat(){displayPattern=OutputFormatSettings.Pattern;if(!Pending)ShowSelection(currentSelection,currentTheme);else Arrange();}
  void Arrange(){if(fields==null)return;float scale=1;
#if NET8_0_OR_GREATER
   scale=DeviceDpi/96f;
#endif
   Func<float,int> p=x=>(int)Math.Round(x*scale);heading.Visible=false;heading.SetBounds(0,0,0,0);apply.SetBounds(Math.Max(p(154),Width-p(118)),p(16),p(102),p(42));SaveProgress.SetBounds(p(12),p(16),Math.Max(p(80),Width-p(144)),p(42));foreach(var key in fields.Keys){boxes[key].Visible=false;labels[key].Visible=false;}int n=0;foreach(string key in OutputFormatSettings.Keys(displayPattern)){if(!fields.ContainsKey(key))continue;var box=boxes[key];var label=labels[key];label.Visible=box.Visible=true;label.SetBounds(p(16),p(66+n*44),p(82),p(36));box.SetBounds(p(102),p(66+n*44),Math.Max(p(70),Width-p(118)),p(36));var field=fields[key];field.Font=StudioDrawing.Font(12*scale);field.SetBounds(p(10),p(9),Math.Max(20,box.Width-p(20)-(Choices.ContainsKey(key)?p(32):0)),p(20));if(Choices.TryGetValue(key,out var picker)){picker.Font=field.Font;picker.SetBounds(box.Width-p(34),p(2),p(32),box.Height-p(4));picker.Top=(box.Height-picker.Height)/2;picker.DropDownWidth=Math.Max(p(180),box.Width);}n++;}MinimumSize=new Size(0,p(Math.Max(218,158+n*44)));TrackNumbers.SetBounds(p(16),Math.Max(p(66+n*44),Height-p(84)),Math.Max(p(70),Width-p(32)),p(34));AppleFavoritesButton.SetBounds(p(16),TrackNumbers.Bottom+p(6),Math.Max(p(70),Width-p(32)),p(34));}
  public void ShowSelection(List<Song> songs,string theme){currentSelection=songs.ToList();currentTheme=theme;bool batchRename=OutputFormatSettings.ActiveMode==0&&songs.Count>1;loading=true;try{heading.Text="";Artist.Text=TagEditing.Common(songs,s=>s.Artist);Title.Text=TagEditing.Common(songs,s=>s.Title);Album.Text=TagEditing.Common(songs,s=>s.Album);Year.Text=TagEditing.Common(songs,s=>s.Year);Genre.Text=TagEditing.Common(songs,s=>s.Genre);Comment.Text=TagEditing.Common(songs,s=>s.Comment);Track.Text=TagEditing.Common(songs,s=>s.Track);Acoustid.Text=TagEditing.Common(songs,s=>s.AcoustidId);DirectoryName.Text=TagEditing.Common(songs,s=>TagSchema.Value(s,"_directory"));FolderName.Text=TagEditing.Common(songs,s=>TagSchema.Value(s,"ordner"));AlbumArtist.Text=TagEditing.Common(songs,s=>s.AlbumArtist);DiscNumber.Text=TagEditing.Common(songs,s=>s.DiscNumber);foreach(var flag in new[]{ChangeArtist,ChangeTitle,ChangeAlbum,ChangeYear,ChangeGenre,ChangeComment,ChangeTrack,ChangeAcoustid,ChangeAlbumArtist,ChangeDiscNumber})flag.Checked=false;foreach(var field in fields.Values)field.ReadOnly=songs.Count==0||batchRename||field==DirectoryName||field==FolderName;foreach(var picker in Choices.Values)picker.Enabled=songs.Count>0&&!batchRename;Arrange();}finally{loading=false;}}
 }
}
