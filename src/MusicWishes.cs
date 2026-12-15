using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Musikbox {
 public sealed class Wish {
  public string artist {get;set;}
  public string title {get;set;}
  public string note {get;set;}
  static string KeyOf(string input) => new string((input??"").Normalize(NormalizationForm.FormD).ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray()).Replace("ß","ss");
  [JsonIgnore] public string Key => KeyOf(artist)+"|"+KeyOf(title);
  public bool Valid() => !Key.StartsWith("|") && !Key.EndsWith("|") && artist.Length+title.Length<1020 && (note??"").Length<=4096;
 }
 public sealed class WishList {
  public string format {get;set;}="mw.wishes.v1";
  public List<Wish> tracks {get;set;}=new List<Wish>();
  public static WishList Read(string file){
   if(new FileInfo(file).Length>16000000)throw new IOException("Die Wunschdatei ist zu groß.");
   using(var doc=JsonDocument.Parse(File.ReadAllText(file))){
    if(!doc.RootElement.TryGetProperty("format",out var fmt)||fmt.GetString()!="mw.wishes.v1"||!doc.RootElement.TryGetProperty("tracks",out _))throw new IOException("Bitte eine Wunschliste aus Hallo Mikro auswählen.");
    var data=doc.RootElement.Deserialize<WishList>();
    if(data.tracks==null||data.tracks.Count>20000||data.tracks.Any(t=>t==null||!t.Valid()))throw new IOException("Ungültige Einträge in der Wunschliste.");
    return data;
   }
  }
  public void Save(string file){
   string tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
   try{
    if(tracks.Count>20000)throw new IOException("Maximal 20.000 Wünsche.");
    var bytes=JsonSerializer.SerializeToUtf8Bytes(this);
    if(bytes.Length>16000000)throw new IOException("Die Liste ist zu groß.");
    File.WriteAllBytes(tmp,bytes);
    File.Move(tmp,file,true);
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
  }
  public WishList Merge(IEnumerable<Wish> more){
   var seen=new HashSet<string>();
   return new WishList{tracks=tracks.Concat(more).Where(w=>seen.Add(w.Key)).ToList()};
  }
 }
 public partial class Controller {
  WishesWindow activeWishes;
  void ReceiveWishes(WishList incoming){
   string file=Path.Combine(PortablePaths.Data,"Musikwuensche.json");
   Directory.CreateDirectory(PortablePaths.Data);
   var existing=File.Exists(file)?WishList.Read(file):new WishList();
   var next=existing.Merge(incoming.tracks);
   next.Save(file);
   string message="Hallo Mikro · "+(next.tracks.Count-existing.tracks.Count)+" neue Musikwünsche";
   v.Status.Text=message;
   activeWishes?.UpdateReceived(next,message);
  }
  void OpenWishes(){
   if(busy)return;
   var catalog=AllSongs.Select(s=>new Wish{artist=s.Artist,title=s.Title}).Where(w=>w.Valid()).GroupBy(w=>w.Key).Select(g=>g.First()).ToList();
   using(var dialog=new WishesWindow(catalog,Path.Combine(PortablePaths.Data,"Musikwuensche.json"))){
    dialog.SearchWish=wish=>{
     var opened=libraryFolder??Current;
     string folder=LibraryAudioImport.DirectoryFor(opened)??StudioPreferences.Folder("Video-Audio-Import");
     return OpenMyFreeMp3(dialog,folder,null,opened,wish);
    };
    activeWishes=dialog;try{dialog.ShowDialog(v);}finally{activeWishes=null;}
   }
  }
 }
 public sealed class WishesWindow:ModernForm {
  readonly string file;
  readonly List<Wish> catalog;
  readonly HashSet<string> keys;
  WishList data;
  readonly DataGridView grid=new StudioSongGrid{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,MultiSelect=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,BackgroundColor=ModernTheme.Navy,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};
  readonly Label status=new Label{Dock=DockStyle.Bottom,Height=38,Padding=new Padding(12,9,0,0),ForeColor=Color.White};
  readonly StudioTextBox artist=new StudioTextBox{Width=195,PlaceholderText="Interpret"};
  readonly StudioTextBox title=new StudioTextBox{Width=235,PlaceholderText="Titel"};
  readonly StudioTextBox note=new StudioTextBox{Width=265,PlaceholderText="Notiz (optional)"};
  public Func<Wish,Song> SearchWish;
  Wish selected;
  bool missingOnly;
  public WishesWindow(List<Wish> songs,string path){
   file=path; catalog=songs;keys=songs.Select(t=>t.Key).ToHashSet();
   data=File.Exists(file)?WishList.Read(file):new WishList();
   Shown+=(s,e)=>Clear();Text="Musikwünsche · Warteliste";StartPosition=FormStartPosition.CenterParent;Width=1110;Height=615;MinimumSize=new Size(1020,460);
   Font=new Font("Segoe UI",10);BackColor=ModernTheme.Navy;
   var toolbar=new StudioToolRow(this,true){AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Dock=DockStyle.Top,Padding=new Padding(12,10,0,0),WrapContents=true};
   var edit=new StudioToolRow(this,true){AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Dock=DockStyle.Bottom,Padding=new Padding(10,9,0,0),WrapContents=true};
   foreach(var label in new[]{"Status","Interpret","Titel","Notiz"})grid.Columns.Add(label,label);
   grid.Columns[0].FillWeight=72;grid.Columns[3].FillWeight=135;
   toolbar.Controls.Add(MainView.StudioButton("Wünsche importieren",()=>Safe(Import),true));
   toolbar.Controls.Add(MainView.StudioButton("Katalog exportieren",()=>Safe(Export)));
   var filter=MainView.StudioButton("Nur fehlende",()=>{});filter.Enabled=keys.Count>0;
   filter.Click+=(s,e)=>{missingOnly=!missingOnly;filter.Text=missingOnly?"Alle anzeigen":"Nur fehlende";Reload();};
   toolbar.Controls.Add(filter);
   toolbar.Controls.Add(MainView.StudioButton("MyFreeMP3 öffnen",()=>Safe(()=>{
    if(selected==null)throw new IOException("Bitte zuerst einen Musikwunsch markieren.");
    var song=SearchWish?.Invoke(selected);
    if(song==null)return;
    var track=new Wish{artist=song.Artist,title=song.Title};
    bool match=selected.Key==track.Key;
    if(track.Valid()&&keys.Add(track.Key))catalog.Add(track);
    Reload();
    status.Text=match?"Wunsch in der Sammlung vorhanden.":"MP3 eingefügt. Interpret oder Titel weichen vom Wunsch ab.";
   })));
   toolbar.Controls.Add(MainView.StudioButton("Entfernen",()=>Safe(Remove)));
   toolbar.Controls.Add(MainView.StudioButton("Schließen",Close));
   edit.Controls.AddRange(new Control[]{new StudioToolTextField(artist),new StudioToolTextField(title),new StudioToolTextField(note),MainView.StudioButton("Speichern",()=>Safe(Store),true),MainView.StudioButton("Neu",Clear)});
   grid.SelectionChanged+=(s,e)=>{
    if(grid.SelectedRows.Count==0)return;
    selected=grid.SelectedRows[0].Tag as Wish;
    if(selected!=null){artist.Text=selected.artist;title.Text=selected.title;note.Text=selected.note??"";}
   };
   Controls.Add(grid);Controls.Add(toolbar);Controls.Add(edit);Controls.Add(status);Reload();
  }
  void Safe(Action action){try{action();}catch(Exception ex){AppMessage.Show(this,ex.Message);}}
  void Clear(){grid.ClearSelection();selected=null;artist.Clear();title.Clear();note.Clear();artist.Focus();}
  public void UpdateReceived(WishList next,string message){
   var previous=selected;
   var a=artist.Text;var t=title.Text;var n=note.Text;
   data=next;Reload();
   selected=previous==null?null:data.tracks.FirstOrDefault(x=>x.Key==previous.Key);
   artist.Text=a;title.Text=t;note.Text=n;status.Text=message;
  }
  void Reload(){
   grid.Rows.Clear();int missing=0;
   foreach(var w in data.tracks){
    bool found=keys.Contains(w.Key);
    if(!found)missing++;
    if(found&&missingOnly)continue;
    int row=grid.Rows.Add(keys.Count==0?"Ungeprüft":found?"Vorhanden":"Fehlt",w.artist,w.title,w.note);
    grid.Rows[row].Tag=w;
   }
   Clear();
   status.Text=data.tracks.Count+" Wünsche   ·   "+(keys.Count==0?"Keine Sammlung geladen":missing+" fehlen   ·   "+(data.tracks.Count-missing)+" vorhanden   ·   Abgleich nach Interpret und Titel");
  }
  void Commit(WishList next){next.Save(file);data=next;Reload();}
  void Store(){
   var item=new Wish{artist=artist.Text.Trim(),title=title.Text.Trim(),note=note.Text.Trim()};
   if(!item.Valid())throw new IOException("Bitte Interpret und Titel eintragen und die Länge prüfen.");
   if(data.tracks.Any(x=>x!=selected&&x.Key==item.Key))throw new IOException("Dieser Wunsch steht bereits in der Liste.");
   var next=new WishList{tracks=data.tracks.ToList()};
   if(selected==null)next.tracks.Add(item);else next.tracks[next.tracks.IndexOf(selected)]=item;
   Commit(next);
  }
  void Remove(){
   if(selected==null)return;
   if(MessageBox.Show(this,"Nur diesen Wunsch aus der Warteliste entfernen?","Musikwünsche",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
   Commit(new WishList{tracks=data.tracks.Where(x=>x!=selected).ToList()});
  }
  void Import(){
   using(var picker=new AppFileDialog{Title="Wunschliste aus Hallo Mikro öffnen",Filter="Musikwünsche|*.json"}){
    if(picker.ShowDialog(this)!=DialogResult.OK)return;
    var list=WishList.Read(picker.FileName);
    int before=data.tracks.Count;
    Commit(data.Merge(list.tracks));status.Text+="   ·   "+(data.tracks.Count-before)+" neu";
   }
  }
  void Export(){
   if(catalog.Count==0)throw new IOException("Bitte erst eine Sammlung laden.");
   using(var picker=new AppFileDialog(true){Title="Katalog für Hallo Mikro speichern",Filter="Musikkatalog|*.json",FileName="Musikkatalog.json"}){
    if(picker.ShowDialog(this)!=DialogResult.OK)return;
    string dest=Path.GetFullPath(picker.FileName);
    if(!dest.EndsWith(".json",StringComparison.OrdinalIgnoreCase)||string.Equals(dest,Path.GetFullPath(file),StringComparison.OrdinalIgnoreCase))throw new IOException("Bitte eine eigene JSON-Datei für den Katalog wählen.");
    new WishList{format="mw.catalog.v1",tracks=catalog}.Save(dest);
    status.Text=catalog.Count+" Titel für Hallo Mikro exportiert.";
   }
  }
 }
}
