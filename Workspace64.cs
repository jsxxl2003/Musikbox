using System;using System.IO;using System.Linq;using System.Drawing;using System.Reflection;using System.Diagnostics;using System.Windows.Forms;using System.Runtime.InteropServices;using Musikbox;using MusikboxTests;
class Workspace64 {
 static int count;static Exception uiError;static void Check(bool ok,string name){if(!ok)throw new Exception(name);count++;Console.WriteLine("PASS "+name);}static object Field(object o,string n){return o.GetType().GetField(n,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(o);}static object Call(object o,string n,params object[] a){return o.GetType().GetMethod(n,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(o,a);}
 static void Wait(Func<bool> ready){var watch=Stopwatch.StartNew();while(watch.ElapsedMilliseconds<5000){Application.DoEvents();if(uiError!=null)throw uiError;if(watch.ElapsedMilliseconds>100&&ready())return;System.Threading.Thread.Sleep(10);}throw new Exception("UI-Zeitlimit");}static System.Collections.Generic.IEnumerable<Control> All(Control c){yield return c;foreach(Control x in c.Controls)foreach(var y in All(x))yield return y;}
 static void TestSharedToolbarLayout(MainView view,Controller controller){
  var previousSize=view.ClientSize;
  int previousMode=OutputFormatSettings.ActiveMode;
  try{
   OutputFormatSettings.ActiveMode=2;
   var navigation=(StudioScrollPanel)Field(view,"studioNavigation");
   var tips=(ToolTip)Field(view,"studioTips");
   var covers=navigation.Controls.OfType<Button>().Single(button=>button.Text=="Cover-Studio");
   var audio=navigation.Controls.OfType<Button>().Single(button=>button.Text=="Audio-Werkzeuge");
   covers.PerformClick();audio.PerformClick();
   foreach(var size in new[]{new Size(1000,680),new Size(1700,900)}){
    view.ClientSize=size;
    var navButtons=navigation.Controls.OfType<StudioActionButton>().Where(button=>button.Visible).OrderBy(button=>button.Top).ToArray();
    Check(navButtons.Length==18,"Beide Navigationsgruppen ausgeklappt");
    for(int index=0;index<navButtons.Length;index++){
     var button=navButtons[index];
     int captionHeight=(int)Call(button,"NavigationHeight",button.Width,StudioDrawing.Scale(view));
     Check(button.Height>=captionHeight&&button.Right<=navigation.Width-navigation.RailWidth&&(index==0||button.Top>=navButtons[index-1].Bottom),"Navigationsbeschriftung hat Platz: "+button.Text);
     Check(String.IsNullOrEmpty(tips.GetToolTip(button)),"Kein doppelter Navigationstooltip: "+button.Text);
    }
    Call(controller,"OpenStudioModule","Bibliothek");Application.DoEvents();
    int listTop=view.Songs.PointToScreen(Point.Empty).Y;
    foreach(string page in new[]{"Tag-Editor","MP3Gain","FFmpeg","fre:ac","Konvertierung","Coversuche","Coverbearbeitung","Covergestaltung","Cover zuweisen / exportieren","Musikerkennung"}){
     Call(controller,"OpenStudioModule",page);Application.DoEvents();
     Check(view.Songs.Visible&&view.Songs.PointToScreen(Point.Empty).Y==listTop,"Gemeinsame Listenoberkante: "+page+" "+size);
    }
    foreach(string page in new[]{"Tag-Editor","MP3Gain","Video-Audio-Import"}){
     Call(controller,"OpenStudioModule",page);Application.DoEvents();
     var bar=All(view.ModuleHost).OfType<FlowLayoutPanel>().First(row=>row.Dock==DockStyle.Top);
     float scale=StudioDrawing.Scale(view);
     var buttons=bar.Controls.OfType<Button>().Where(b=>b.Visible).ToArray();
     using(var font=StudioDrawing.Font(16*scale)){
      foreach(var button in buttons){
       int width=TextRenderer.MeasureText(button.Text,font,Size.Empty,TextFormatFlags.SingleLine|TextFormatFlags.NoPadding).Width;
       Check(button.Width>=width+12*scale&&button.Right<=bar.ClientSize.Width,"Voll lesbarer Button: "+button.Text);
       using(var rendered=new Bitmap(button.Width,button.Height)){
        button.DrawToBitmap(rendered,button.ClientRectangle);
        var fill=rendered.GetPixel(button.Width/2,4);
        Check(fill.B>fill.R&&fill.R>fill.G+15,"Lila Button: "+button.Text);
       }
      }
     }
     if(page=="Tag-Editor"){
      foreach(var editor in All(bar).OfType<TextBox>().Where(box=>box.Name=="Tag-Muster"||box.Name=="Tag-Eingabemuster")){
       Check(editor.Left>0&&editor.Top>0&&Math.Abs(editor.Top-(editor.Parent.ClientSize.Height-editor.Bottom))<=1,"Mustertext mittig im Eingabefeld: "+editor.Name);
      }
     }
     if(page=="MP3Gain"&&size.Width==1000)
      Check(buttons.Select(button=>button.Top).Distinct().Count()>1,"MP3Gain-Buttons umbrechen bei schmalem Fenster");
     if(page=="Video-Audio-Import"){
      var quality=bar.Controls.OfType<ComboBox>().Single(box=>box.Text=="Standard (V2)");
      Check(quality.Width>=TextRenderer.MeasureText(quality.Text,quality.Font).Width+31,"Video-Qualitaet voll lesbar");
     }
    }
   }
  }finally{OutputFormatSettings.ActiveMode=previousMode;view.ClientSize=previousSize;}
 }
 static void TestFolderCover(MainView view,Controller controller,Project project,string root,string replacement){
  string path=Path.Combine(root,"album.jpg");
  using(var image=new Bitmap(4,4)){
   using(var graphics=Graphics.FromImage(image))graphics.Clear(Color.Red);
   image.Save(path,System.Drawing.Imaging.ImageFormat.Jpeg);
  }
  Call(controller,"OpenStudioModule","Cover zuweisen / exportieren");
  Call(controller,"SwitchLibraryMode","Ordner");Application.DoEvents();
  var folder=project.Folders[0];
  var row=view.Groups.Rows.Cast<DataGridViewRow>().Single(r=>(string)r.Cells["Name"].Value==folder.Name);
  view.Groups.CurrentCell=row.Cells["Name"];view.Groups.ClearSelection();row.Selected=true;Application.DoEvents();
  var artwork=(StudioArt)Field(view,"nowArt");
  Check(artwork.Artwork is Bitmap found&&found.GetPixel(0,0).R>200,"album.jpg erscheint automatisch als aktuelles Ordnercover");
  var otherFolder=project.Folders[1];
  var otherRow=view.Groups.Rows.Cast<DataGridViewRow>().Single(r=>(string)r.Cells["Name"].Value==otherFolder.Name);
  view.Groups.CurrentCell=otherRow.Cells["Name"];view.Groups.ClearSelection();otherRow.Selected=true;
  Call(controller,"SwitchLibraryMode","Alben");Application.DoEvents();
  string album=folder.Songs[0].Album;
  var albumRow=view.Groups.Rows.Cast<DataGridViewRow>().Single(r=>(string)r.Cells["Name"].Value==album);
  view.Groups.CurrentCell=albumRow.Cells["Name"];view.Groups.ClearSelection();albumRow.Selected=true;Application.DoEvents();
  var card=(Control)Field(view,"nowCard");
  Check(card.Controls["NowHeading"].Text=="Aktuelles Album"&&((Label)Field(view,"nowTitle")).Text==album&&artwork.Artwork is Bitmap albumCover&&albumCover.GetPixel(0,0).R>200,"Albumvorschau zeigt das erkannte Ordnercover");
  var titleArtwork=folder.Songs.Select(song=>song.Artwork).ToArray();
  bool captionsFit=false,openedInFolder=false;
  using(var timer=new Timer{Interval=30}){
   timer.Tick+=(sender,args)=>{
    var picker=Application.OpenForms.OfType<AppOpenFileDialog>().FirstOrDefault();
    if(picker==null)return;
    timer.Stop();
    openedInFolder=picker.CurrentDirectory==root;
    captionsFit=All(picker).OfType<Button>().Where(b=>b.Text=="Öffnen"||b.Text=="Neuer Ordner").All(b=>b.Width>=TextRenderer.MeasureText(b.Text,b.Font).Width+8)
     &&All(picker).OfType<Label>().Any(l=>l.Text=="Suche in diesem Ordner"&&l.Width>=TextRenderer.MeasureText(l.Text,l.Font).Width);
    picker.NameInput.Text=replacement;picker.AcceptSelection();picker.Close();
   };
   timer.Start();
   All(view.ModuleHost).OfType<Button>().Single(b=>b.Text=="Ordnercover zuweisen").PerformClick();
  }
  Check(captionsFit&&openedInFolder,"Dateidialog zeigt vollstaendige Beschriftungen und oeffnet im aktuellen Ordner");
  Check(folder.Cover==replacement&&otherFolder.Cover!=replacement&&artwork.Artwork is Bitmap assigned&&assigned.GetPixel(0,0).B>200,"Albumansicht weist das Bild dem passenden Ordner zu und aktualisiert die Vorschau");
  Call(controller,"SwitchLibraryMode","Ordner");Application.DoEvents();
  row=view.Groups.Rows.Cast<DataGridViewRow>().Single(r=>(string)r.Cells["Name"].Value==folder.Name);
  view.Groups.CurrentCell=row.Cells["Name"];view.Groups.ClearSelection();row.Selected=true;Application.DoEvents();
  Check(card.Controls["NowHeading"].Text=="Aktueller Ordner"&&artwork.Artwork is Bitmap restored&&restored.GetPixel(0,0).B>200,"Ordner und Album zeigen dasselbe zugewiesene Cover");
  Call(controller,"SwitchLibraryMode","Alben");Application.DoEvents();
  Check(artwork.Artwork is Bitmap returned&&returned.GetPixel(0,0).B>200&&folder.Songs.Select(song=>song.Artwork).SequenceEqual(titleArtwork),"Albumcover bleibt beim Ansichtswechsel sichtbar und Titelcover bleiben unveraendert");
 }
 static void TestOptionalFolderNumber(MainView view,Controller controller,string root,string replacement){
  string source=Path.Combine(root,"000 Country");Directory.CreateDirectory(source);
  string cover=Path.Combine(source,"zugewiesen.png");File.Copy(replacement,cover);
  string track=Path.Combine(source,"Titel.mp3");File.WriteAllBytes(track,new byte[256]);
  var song=new Song{Source=track,Artist="Interpret",Title="Titel"};
  var folder=new BoxFolder{Name="000 Country",Theme="Country",SourceDirectory=source,Cover=cover,Songs=new System.Collections.Generic.List<Song>{song}};
  var project=new Project();project.Folders.Add(folder);
  Call(controller,"ReplaceProject",project,null,true);Call(controller,"OpenStudioModule","Bibliothek");Call(controller,"SwitchLibraryMode","Ordner");Application.DoEvents();
  var row=view.Groups.Rows[0];view.Groups.CurrentCell=row.Cells["Name"];row.Selected=true;Application.DoEvents();
  var number=All(view).OfType<TextBox>().Single(box=>box.AccessibleName=="Ordnernummer");
  var save=All(view).OfType<Button>().Single(button=>button.Text=="Ordner speichern");
  Check(number.Text=="000","Vorhandene Ordnernummer steht im Eingabefeld");
  number.Clear();save.PerformClick();Application.DoEvents();
  string renamed=Path.Combine(root,"Country");
  Check(folder.Name=="Country"&&!Directory.Exists(source)&&Directory.Exists(renamed)&&song.Source==Path.Combine(renamed,"Titel.mp3")&&File.Exists(song.Source),"Ordner und Musikdatei koennen ohne Ordnernummer gespeichert werden");
  var artwork=(StudioArt)Field(view,"nowArt");
  Check(view.Groups.CurrentRow?.Selected==true&&view.Groups.CurrentRow.Cells["Name"].Value.ToString()=="Country"&&folder.Cover==Path.Combine(renamed,"zugewiesen.png")&&artwork.Artwork is Bitmap first&&first.GetPixel(0,0).B>200,"Ordner bleibt markiert und zugewiesenes Cover ist nach Umbenennen sichtbar");
  number.Text="007";save.PerformClick();Application.DoEvents();
  Check(folder.Name=="007 Country"&&File.Exists(folder.Cover)&&artwork.Artwork is Bitmap second&&second.GetPixel(0,0).B>200,"Freiwillige Ordnernummer und Cover koennen weiterhin gespeichert werden");
 }
 [DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int Style(IntPtr h,int index);
 [STAThread] static int Main(){Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);int result=1;using(var host=new Form{ShowInTaskbar=false,Opacity=0,Size=new Size(1,1)}){host.Shown+=(s,e)=>host.BeginInvoke((Action)(()=>{result=RunTests();host.Close();}));Application.Run(host);}return result;}
 static int RunTests(){using var watchdog=new System.Threading.Timer(_=>{Console.Error.WriteLine("Workspace-UI-Zeitlimit");Environment.Exit(2);},null,120000,System.Threading.Timeout.Infinite);Application.ThreadException+=(s,e)=>uiError=e.Exception;string root=Path.Combine(Path.GetTempPath(),"Musikbox64-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);try{string red=Path.Combine(root,"red.png"),blue=Path.Combine(root,"blue.png");using(var bitmap=new Bitmap(2,2)){using(var g=Graphics.FromImage(bitmap))g.Clear(Color.Red);bitmap.Save(red);using(var g=Graphics.FromImage(bitmap))g.Clear(Color.Blue);bitmap.Save(blue);}
 using(var v=new MainView(Path.Combine(root,"layout.json"))){var c=new Controller(v,Path.Combine(root,"backups"),new Playback(new PlaybackTestDevice()));var p=new Project();for(int f=0;f<3;f++){var folder=new BoxFolder{Name=f.ToString("D3")+" Test",Theme="Test",SourceDirectory=root};for(int n=0;n<80;n++){string file=Path.Combine(root,f+"-"+n+".mp3");File.WriteAllBytes(file,new byte[256]);folder.Songs.Add(new Song{Source=file,Artist="Künstler "+n.ToString("D2"),Title="Titel "+n,Album="Album "+f,Artwork=n%2==0?red:blue,Bitrate=128,TagType="ID3v2.3"});}p.Folders.Add(folder);}Call(c,"ReplaceProject",p,null,true);v.Show();v.WindowState=FormWindowState.Normal;v.ClientSize=new Size(1500,900);Wait(()=>v.Songs.Visible);
 var edited=p.Folders[1].Songs[44];v.Songs.Sort(v.Songs.Columns["Titel"],System.ComponentModel.ListSortDirection.Descending);var selected=v.Songs.Rows.Cast<DataGridViewRow>().Single(r=>r.Tag==edited);v.Songs.ClearSelection();v.Songs.CurrentCell=selected.Cells[v.Songs.Columns["Titel"].Index];selected.Selected=true;v.Songs.FirstDisplayedScrollingRowIndex=selected.Index;v.Songs.HorizontalScrollingOffset=120;Call(c,"SyncSideTags",true);Wait(()=>v.TitleCover.Image!=null);int top=v.Songs.FirstDisplayedScrollingRowIndex,horizontal=v.Songs.HorizontalScrollingOffset;
 var played=p.Folders[2].Songs[43];Call(c,"LoadPlayer",played);Call(c,"StartPlayer");Wait(()=>v.Player.Caption.Text==played.Title);Check(v.DisplayedSong==edited&&v.TagEditor.Title.Text==edited.Title,"Bearbeiteter Titel bleibt unabhängig vom Player");
 foreach(string page in new[]{"Bibliothek","Coversuche","Coverbearbeitung","Covergestaltung","Cover zuweisen / exportieren","MP3Gain","fre:ac","FFmpeg","Video-Audio-Import","Tag-Editor"}){Call(c,"OpenStudioModule",page);var buttons=All(v).OfType<Button>().Where(b=>b.AccessibleName=="Titel anzeigen"||b.AccessibleName=="Ordner anzeigen").ToArray();Check(buttons.Length==0,page+" keine doppelten Titel/Ordner-Buttons");if(page=="Video-Audio-Import"){Wait(()=>v.ModuleHost.Visible&&!v.Songs.Visible&&!v.Groups.Visible);Check(v.ModuleHost.Height>=400,"Video-Audio-Import nutzt grossen Arbeitsbereich");Check(v.DisplayedSong==edited,"Video-Audio-Import behaelt bearbeiteten Titel");continue;}Call(c,"SwitchLibraryMode","Ordner");Wait(()=>v.Groups.Visible);Check(!v.Groups.RowHeadersVisible,"Gruppenliste ohne uebermalten Zeilenkopf");if(page=="Bibliothek"){var editor=All(v).OfType<TextBox>().Where(x=>x.AccessibleName=="Ordnername"||x.AccessibleName=="Ordnernummer").ToArray();Check(editor.Length==2&&editor.All(x=>x.BackColor.R<100&&x.BackColor.G<100&&x.BackColor.B<100),"Ordnerfelder dunkel statt weiss");Check(All(v).OfType<Label>().Any(x=>x.Text=="Ordnername")&&All(v).OfType<Label>().Any(x=>x.Text=="Ordnernummer (optional)"),"Ordnernummer als optional gekennzeichnet");}Check(v.DisplayedSong==edited,page+" zuletzt bearbeiteter Titel bleibt gespeichert");Check(v.Groups.Parent is StudioScrollFrame&&((StudioScrollFrame)v.Groups.Parent).Content==v.Groups,page+" eigene Ordner-Scrollfläche");Call(c,"SwitchLibraryMode","Titel");Wait(()=>v.Songs.Visible&&v.Songs.SelectedRows.Count>0);Check(v.Songs.SelectedRows.Cast<DataGridViewRow>().Any(r=>r.Tag==edited),page+" bearbeiteter Titel wieder markiert");Check(v.Songs.Rows.Cast<DataGridViewRow>().Single(r=>r.Tag==edited).Displayed,page+" bearbeiteter Titel sichtbar");Check(v.Songs.SortedColumn.Name=="Titel"&&v.Songs.SortOrder==SortOrder.Descending,page+" Sortierung erhalten");Console.WriteLine(page+" Scrollwert: "+v.Songs.FirstDisplayedScrollingRowIndex+"/"+v.Songs.HorizontalScrollingOffset+" erwartet "+top+"/"+horizontal);Check(v.Songs.FirstDisplayedScrollingRowIndex==top&&v.Songs.HorizontalScrollingOffset==horizontal,page+" Scrollposition erhalten");Wait(()=>v.TitleCover.Image!=null);Check(((Bitmap)v.TitleCover.Image).GetPixel(0,0).R==255,page+" passendes Cover bleibt zugeordnet");Call(c,"PopulateLibrary");Check(v.Songs.FirstDisplayedScrollingRowIndex==top,page+" Aktualisierung nach Dateispeichern erhält Position");}
 foreach(var audioPage in new[]{"MP3Gain","fre:ac","FFmpeg","Video-Audio-Import","Tag-Editor"}){Call(c,"SwitchLibraryMode","Ordner");Call(c,"OpenStudioModule",audioPage);if(audioPage=="Video-Audio-Import"){Wait(()=>v.ModuleHost.Visible&&!v.Songs.Visible&&!v.Groups.Visible);Check(v.LibraryMode=="Titel","Video-Audio-Import ohne sichtbare Listen");continue;}Wait(()=>v.Songs.Visible);Check(v.LibraryMode=="Titel"&&!v.Groups.Visible,audioPage+" ausschliesslich Titelansicht");}
 foreach(var size in new[]{new Size(1000,680),new Size(1700,1000)}){v.ClientSize=size;Call(c,"OpenStudioModule","FFmpeg");Application.DoEvents();var table=(Control)Field(v,"studioLibrary");Check(!table.Bounds.IntersectsWith(v.ModuleHost.Bounds),"Werkzeug und Liste überlappen nicht "+size);var frame=(StudioScrollFrame)v.Songs.Parent;frame.RefreshRange();Check(v.Songs.ClientSize.Height>v.Songs.ColumnHeadersHeight+v.Songs.RowTemplate.Height,"Mindestens eine vollständige Titelzeile bleibt sichtbar "+size);Check(frame.Vertical.Maximum>0&&frame.Horizontal.Maximum>0,"Beide eigenen Scrollrichtungen vorhanden "+size);int target=Math.Min(frame.Vertical.Maximum,30);frame.Vertical.Value=target;Console.WriteLine("Scrollgriff: Zeile="+v.Songs.FirstDisplayedScrollingRowIndex+" Ziel="+target+" Griff="+frame.Vertical.Value+" Grid="+v.Songs.ClientSize+" Rahmen="+frame.Size);Check(v.Songs.FirstDisplayedScrollingRowIndex==target,"Eigener vertikaler Griff bewegt echte Zeilen");frame.Horizontal.Value=Math.Min(frame.Horizontal.Maximum,100);Check(v.Songs.HorizontalScrollingOffset==frame.Horizontal.Value,"Eigener horizontaler Griff bewegt echte Spalten");Check(v.Songs.ScrollBars==ScrollBars.None,"Native Grid-Scrollleisten ausgeschaltet");}
 TestSharedToolbarLayout(v,c);
 TestFolderCover(v,c,p,root,blue);
 TestOptionalFolderNumber(v,c,root,blue);
 foreach(Control control in All(v).Where(x=>x is DataGridView||x is ListBox||x is ListView||x is TextBoxBase)){if(control.IsHandleCreated)Check((Style(control.Handle,-16)&StudioScrollbars.NativeStyles)==0,"Keine nativen Scrollbar-Stile: "+control.GetType().Name);}
 ((ProjectHistory)Field(c,"history")).MarkSaved();typeof(Controller).GetField("dirty",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(c,false);v.Close();}
 Console.WriteLine("BESTANDEN: "+count+" echte UI-Prüfungen auf dem ausführenden Windows-PC. Keine Mikrofonaufnahme.");return 0;}catch(Exception e){Console.Error.WriteLine(e);return 1;}finally{try{Directory.Delete(root,true);}catch{}}}
}
