using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Forms;
namespace Musikbox {
 public partial class MainView {
  bool audioExpanded,coverExpanded;
  bool studioInstalled,restoringStudio,studioBatch,settingsPage,studioColumnsReady;
  public void BeginLibraryUpdate(){studioBatch=true;(StudioScrollbars.Surface(Songs) as StudioScrollFrame)?.SuspendUpdates();(StudioScrollbars.Surface(Groups) as StudioScrollFrame)?.SuspendUpdates();Songs.SuspendLayout();}
  public void EndLibraryUpdate(){Songs.ResumeLayout();studioBatch=false;RefreshStudioLibrary();RefreshStudioNow();(StudioScrollbars.Surface(Songs) as StudioScrollFrame)?.ResumeUpdates();(StudioScrollbars.Surface(Groups) as StudioScrollFrame)?.ResumeUpdates();}
 Panel studioLibrary,studioCenter,studioRight;StudioScrollPanel studioNavigation;Label studioSummary;readonly Dictionary<string,Button> studioNav=new Dictionary<string,Button>();
  StudioPanel studioHeader,libraryCard,tableCard;Panel studioRows;StudioScrollPanel rightScroll;StudioPanel nowCard;StudioArt nowArt;Label nowTitle,nowArtist,nowAlbum,libraryFooter,tableTitle,tableHint;readonly ToolTip studioTips=new StudioToolTip();StudioActionButton sortButton;readonly Dictionary<string,StudioActionButton> modeButtons=new Dictionary<string,StudioActionButton>();readonly Dictionary<string,StudioActionButton> workModeButtons=new Dictionary<string,StudioActionButton>();
  public readonly Label VoiceStatus=new StudioLabel{TextPixels=11,ForeColor=ModernTheme.Muted,AutoEllipsis=true,Visible=false,Tag="StudioExact"};
  public readonly TextBox SearchBox=new StudioTextBox{BorderStyle=BorderStyle.None,Font=StudioDrawing.Font(16),BackColor=StudioDrawing.Hex("#222035"),ForeColor=Color.White,Tag="StudioExact"};
  public readonly Button Microphone=new StudioActionButton{Symbol="Mic",Transparent=true,AccessibleName="Sprachsteuerung starten"};
  public readonly DataGridView Groups=new StudioSongGrid{ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,Visible=false};
  public readonly Panel ModuleHost=new StudioBufferedPanel{Visible=false,BackColor=ModernTheme.Background,Tag="StudioExact"};
  public event Action VoiceStopRequested;
  public event Action<Song> CurrentCoverSearchRequested;
  public event Action<string> StudioAction,LibraryModeChanged,SearchChanged;public event Action<string> ProjectPathRequested;
  public string LibraryMode="Titel";float StudioScale {get{
#if NET8_0_OR_GREATER
   return DeviceDpi/96f;
#else
   return 1;
#endif
  }}
  int Px(float value){return (int)Math.Round(value*StudioScale);}
  static Label TextLabel(string text,float pixels,bool bold=false){return new StudioLabel{Text=text,TextPixels=pixels,Bold=bold,Font=StudioDrawing.Font(pixels,bold),ForeColor=ModernTheme.Ink,BackColor=Color.Transparent,Tag="StudioExact",AutoEllipsis=true};}
  public void OpenProjectPath(string file){if(ProjectPathRequested!=null)ProjectPathRequested(file);}
  public static Button StudioButton(string text,Action action,bool primary=false){var b=new StudioActionButton{Text=text,Primary=primary,AutoSize=false,Height=32,Width=Math.Max(68,StudioActionButton.CaptionWidth(text,1)),MinimumSize=new Size(35,30),Margin=new Padding(0,0,4,0),Font=StudioDrawing.Font(14)};b.Click+=(s,e)=>action();return b;}
  void InstallStudioLayout(){
   SuspendLayout();studioInstalled=true;Controls.Clear();Text=AppIdentity.WindowTitle;Font=StudioDrawing.Font(16);BackColor=ModernTheme.Background;MinimumSize=new Size(1000,680);FormBorderStyle=FormBorderStyle.Sizable;WindowState=FormWindowState.Maximized;
   studioHeader=new StudioPanel{Radius=0,Fill=ModernTheme.ChromeDark,End=ModernTheme.ChromeDark,Gradient=false,Border=Color.Transparent,Tag="StudioExact"};Controls.Add(studioHeader);
   var disc=new StudioArt{Disc=true,Name="StudioLogo"};disc.SetBounds(20,20,40,40);studioHeader.Controls.Add(disc);var logo=TextLabel("Musikbox-Werkstatt",20,true);logo.Name="StudioName";logo.SetBounds(72,18,290,27);studioHeader.Controls.Add(logo);var version=TextLabel(AppIdentity.Version+" · STUDIO",12,true);version.Name="StudioVersion";version.ForeColor=ModernTheme.Muted;version.SetBounds(72,46,230,17);studioHeader.Controls.Add(version);
   var search=new StudioPanel{Name="Suchleiste",Radius=14,Fill=StudioDrawing.Hex("#222035"),Gradient=false,Border=StudioDrawing.Hex("#494063")};var go=new StudioActionButton{Symbol="Search",Transparent=true,AccessibleName="Musik suchen"};var clear=new StudioActionButton{Symbol="Clear",Transparent=true,AccessibleName="Suche löschen"};clear.Click+=(s,e)=>{if(VoiceStopRequested!=null)VoiceStopRequested();SearchBox.Clear();SearchBox.Focus();};clear.AccessibleName="Suche löschen und Mikrofon ausschalten";go.Click+=(s,e)=>{PresentSearchResults();if(SearchChanged!=null)SearchChanged(SearchBox.Text);SearchBox.Focus();};search.Controls.Add(go);search.Controls.Add(SearchBox);search.Controls.Add(clear);search.Controls.Add(Microphone);studioHeader.Controls.Add(search);studioHeader.Controls.Add(VoiceStatus);search.Enter+=(s,e)=>{search.Border=StudioDrawing.Hex("#b155f7");search.Invalidate();};search.Leave+=(s,e)=>{search.Border=StudioDrawing.Hex("#494063");search.Invalidate();};
   studioNavigation=new StudioScrollPanel{Radius=14,Fill=StudioDrawing.Hex("#1e1b2d"),End=StudioDrawing.Hex("#161522"),Border=Color.Transparent};Controls.Add(studioNavigation);string[] pages={"Bibliothek","Cover-Studio","Audio-Werkzeuge","Musikerkennung","Export","Statistiken","Wiedergabelisten","Einstellungen"};string[] icons={"♫","▧","⚒","◎","⇧","▥","☷","⚙"};for(int i=0;i<pages.Length;i++){string name=pages[i];var button=new StudioActionButton{Text=name,Symbol=icons[i],Navigation=true,Radius=10};button.Click+=(s,e)=>{if(name=="Audio-Werkzeuge"){audioExpanded=!audioExpanded;LayoutStudio();return;}if(name=="Cover-Studio"){coverExpanded=!coverExpanded;LayoutStudio();return;}if(StudioAction!=null)StudioAction(name);else SelectStudioPage(name);};studioNavigation.Controls.Add(button);studioNav.Add(name,button);}foreach(string name in new[]{"Tag-Editor","MP3Gain","fre:ac","FFmpeg","Video-Audio-Import","Coversuche","Coverbearbeitung","Covergestaltung","Cover zuweisen / exportieren","Single-Cover entfernen"}){string child=name;string display=name=="MP3Gain"?"Lautstärkeanpassung":name=="Tag-Editor"?"MP3-Tag-Editierung":name=="fre:ac"?"Musik schneiden":name=="FFmpeg"?"Audio-Bearbeitung":name;var button=new StudioActionButton{Text=display,Navigation=true,Radius=8};button.Click+=(s,e)=>{if(StudioAction!=null)StudioAction(child);else SelectStudioPage(child);};studioNavigation.Controls.Add(button);studioNav.Add(name,button);}var separator=new Panel{Name="Navigationstrenner",BackColor=StudioDrawing.Hex("#393348"),Tag="StudioExact"};studioNavigation.Controls.Add(separator);libraryFooter=TextLabel("MUSIKVERZEICHNIS\n\nLokale Musikdateien\n0 Titel geladen",12);libraryFooter.ForeColor=ModernTheme.Muted;studioNavigation.Controls.Add(libraryFooter);
   studioCenter=new StudioBufferedPanel{BackColor=ModernTheme.Background,Tag="StudioExact"};studioLibrary=new StudioBufferedPanel{Dock=DockStyle.Fill,BackColor=ModernTheme.Background,Tag="StudioExact"};Controls.Add(studioCenter);studioCenter.Controls.Add(studioLibrary);studioCenter.Controls.Add(ModuleHost);ModuleHost.Dock=DockStyle.Fill;InstallListDivider();
   libraryCard=new StudioPanel{Name="Bibliothekskarte"};studioLibrary.Controls.Add(libraryCard);studioSummary=TextLabel("0 Titel   |   0 Alben   |   0 Interpreten",13);studioSummary.ForeColor=ModernTheme.Muted;libraryCard.Controls.Add(studioSummary);studioSummary.Visible=false;counterTitles.AccessibleName="Titelanzahl";counterAlbums.AccessibleName="Albenanzahl";counterArtists.AccessibleName="Interpretenanzahl";counterSelected.AccessibleName="Markierte Titel";counterFavorites.AccessibleName="Favoritenanzahl";foreach(var counter in new[]{counterTitles,counterAlbums,counterArtists,counterSelected,counterFavorites}){counter.ForeColor=ModernTheme.Accent;counter.BackColor=ModernTheme.Background;studioCenter.Controls.Add(counter);}
   foreach(string mode in new[]{"Alben","Titel","Interpreten","Ordner"}){string m=mode;var tab=new StudioActionButton{Text=mode=="Titel"?"Titelliste":mode};tab.Click+=(s,e)=>{if(LibraryModeChanged!=null)LibraryModeChanged(m);else LibraryMode=m;RefreshStudioLibrary();};modeButtons.Add(mode,tab);libraryCard.Controls.Add(tab);}
   tableCard=new StudioPanel{Name="Titelkarte"};studioLibrary.Controls.Add(tableCard);tableTitle=TextLabel("Titelliste",18,true);tableHint=TextLabel("Strg/Shift: Mehrfachauswahl · Doppelklick: Wiedergabe",12);tableHint.ForeColor=ModernTheme.Muted;tableHint.TextAlign=ContentAlignment.MiddleRight;tableCard.Controls.Add(tableTitle);tableCard.Controls.Add(tableHint);studioRows=new Panel{BackColor=ModernTheme.Navy,Tag="StudioExact"};tableCard.Controls.Add(studioRows);
   SongPane.UseStudioSurface();SongPane.Parent=null;SongPane.Dock=DockStyle.Fill;Details.Visible=false;studioRows.Controls.Add(SongPane);Groups.Dock=DockStyle.Fill;studioRows.Controls.Add(Groups);
   studioRight=new Panel{Tag="StudioExact",BackColor=ModernTheme.Background};Controls.Add(studioRight);rightScroll=new StudioScrollPanel{Dock=DockStyle.Fill,Gradient=false,Fill=ModernTheme.Background,End=ModernTheme.Background,Radius=0,Border=Color.Transparent,BackColor=ModernTheme.Background,Tag="StudioExact"};studioRight.Controls.Add(rightScroll);
   nowCard=new StudioPanel{Name="Aktueller-Titel-Karte"};rightScroll.Controls.Add(nowCard);InitializeFolderEditor();var nowHeading=TextLabel("Aktueller Titel",17,true);nowHeading.Name="NowHeading";nowHeading.SetBounds(16,20,250,25);nowCard.Controls.Add(nowHeading);nowArt=new StudioArt{TextPixels=14};nowArt.MouseDoubleClick+=(s,e)=>{if(e.Button==MouseButtons.Left&&LibraryMode!="Ordner"&&LibraryMode!="Alben"&&displayedSong!=null)CurrentCoverSearchRequested?.Invoke(displayedSong);};nowCard.Controls.Add(nowArt);nowTitle=TextLabel("Kein Titel",17,true);nowArtist=TextLabel("Musikbox-Werkstatt",13);nowArtist.ForeColor=ModernTheme.Muted;nowAlbum=TextLabel("",13);nowAlbum.ForeColor=ModernTheme.Muted;nowCard.Controls.Add(nowTitle);nowCard.Controls.Add(nowArtist);nowCard.Controls.Add(nowAlbum);
   TagPane.UseStudioSurface();TagPane.Parent=null;TagPane.Dock=DockStyle.None;TagEditor.Dock=DockStyle.Fill;rightScroll.Controls.Add(TagPane);ArtworkPane.UseStudioSurface();ArtworkPane.Parent=null;
   PlayerPane.UseStudioSurface();PlayerPane.Parent=null;PlayerPane.Dock=DockStyle.None;Player.Visible=true;PlayerPane.ShowPane();Controls.Add(PlayerPane);
   Counts.Visible=Status.Visible=BackupStatus.Visible=Tools.Visible=false;
   SearchBox.TextChanged+=(s,e)=>{if(SearchChanged!=null)SearchChanged(SearchBox.Text);RefreshStudioLibrary();};SearchBox.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){if(SearchChanged!=null)SearchChanged(SearchBox.Text);e.SuppressKeyPress=true;}else if(e.KeyCode==Keys.Escape){SearchBox.Clear();e.SuppressKeyPress=true;}};
#if NET8_0_OR_GREATER
   SearchBox.PlaceholderText="Musik suchen ...";
#endif
   SearchBox.AccessibleName="Musik suchen";SearchBox.Tag="StudioExact";
   Songs.Sorted+=(s,e)=>RefreshSortButton();Groups.Sorted+=(s,e)=>RefreshSortButton();Songs.CellDoubleClick+=(s,e)=>{if(e.RowIndex<0)return;if(e.ColumnIndex>=0&&Songs.Columns[e.ColumnIndex].Name=="Favorit")return;if(e.ColumnIndex>=0&&Songs.Columns[e.ColumnIndex].Name=="Quelle")Songs.BeginEdit(true);else InvokeCommand("Abspielen");};Songs.RowsAdded+=(s,e)=>RefreshStudioLibrary();Songs.RowsRemoved+=(s,e)=>RefreshStudioLibrary();Songs.SelectionChanged+=(s,e)=>RefreshStudioNow();
   Songs.CellPainting+=(s,e)=>{if(e.ColumnIndex==-1){Color back=e.RowIndex<0?StudioDrawing.Hex("#242237"):e.RowIndex>=0&&Songs.Rows[e.RowIndex].Selected?ModernTheme.Selection:ModernTheme.Navy;using(var brush=new SolidBrush(back))e.Graphics.FillRectangle(brush,e.CellBounds);string mark=e.RowIndex<0||Songs.Rows[e.RowIndex].Selected?"✓":"▫";using(var font=StudioDrawing.Font(14*StudioScale))TextRenderer.DrawText(e.Graphics,mark,font,e.CellBounds,ModernTheme.Ink,TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter|TextFormatFlags.PreserveGraphicsClipping);e.Handled=true;}};

   FormClosed+=(s,e)=>{SaveStudioColumns();SaveModuleHeights();if(toolbarReference!=null)toolbarReference.Dispose();studioTips.Dispose();selectedFolderArtwork?.Dispose();selectedAlbumArtwork?.Dispose();};Songs.ColumnWidthChanged+=(s,e)=>{if(!restoringStudio&&IsHandleCreated)QueueStudioColumnsSave();};Songs.ColumnDisplayIndexChanged+=(s,e)=>{if(!restoringStudio&&IsHandleCreated)QueueStudioColumnsSave();};Songs.ColumnStateChanged+=(s,e)=>{if(e.StateChanged==DataGridViewElementStates.Visible&&!restoringStudio&&IsHandleCreated)QueueStudioColumnsSave();};
   ConfigureGroupColumns();InstallLibraryDragging();restoringStudio=true;try{SetReferenceColumns();TagColumns.Standard(Songs);LoadStudioColumns();}finally{restoringStudio=false;studioColumnsReady=true;}Resize+=(s,e)=>LayoutStudio();Shown+=(s,e)=>{WindowState=FormWindowState.Maximized;StyleStudioGrid(Songs);StyleStudioGrid(Groups);TrackColumns.Load(Songs);LayoutStudio();if(StudioAction!=null)StudioAction("Tag-Editor");else SelectStudioPage("Tag-Editor");};
   var projectMenu=new ContextMenuStrip();projectMenu.Opening+=(s,e)=>{projectMenu.Items.Clear();foreach(var item in menus){var root=new ToolStripMenuItem(item.Key);foreach(ToolStripItem source in item.Value.DropDownItems){var command=source as ToolStripMenuItem;if(command==null)continue;var original=command;var clone=new ToolStripMenuItem(original.Text){Enabled=original.Enabled};clone.Click+=(a,b)=>original.PerformClick();root.DropDownItems.Add(clone);}projectMenu.Items.Add(root);}};logo.ContextMenuStrip=disc.ContextMenuStrip=projectMenu;
   ResumeLayout(true);LayoutStudio();
  }
  public event Action<string[]> TagPathsDropped;
  public static DragDropEffects ExternalDragEffects{get{return DragDropEffects.Copy;}}
  bool libraryDragActive;
  void InstallLibraryDragging(){foreach(var grid in new[]{Songs,Groups}){Point start=Point.Empty;bool pending=false;
   grid.MouseDown+=(s,e)=>{pending=e.Button==MouseButtons.Left&&(ModifierKeys&(Keys.Control|Keys.Shift))==Keys.None&&grid.HitTest(e.X,e.Y).RowIndex>=0;start=e.Location;};
   grid.MouseUp+=(s,e)=>pending=false;
   grid.MouseMove+=(s,e)=>{if(!pending||e.Button!=MouseButtons.Left)return;var size=SystemInformation.DragSize;if(new Rectangle(start.X-size.Width/2,start.Y-size.Height/2,size.Width,size.Height).Contains(e.Location))return;pending=false;
    var paths=grid==Songs?Songs.SelectedRows.Cast<DataGridViewRow>().Select(x=>x.Tag as Song).Where(x=>x!=null).Select(x=>x.Source).ToArray():Groups.SelectedRows.Cast<DataGridViewRow>().Where(x=>x.Cells.Count>2).Select(x=>Convert.ToString(x.Cells[2].Value)).Where(Directory.Exists).ToArray();
    paths=paths.Where(x=>File.Exists(x)||Directory.Exists(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();if(paths.Length>0){libraryDragActive=true;try{grid.DoDragDrop(new DataObject(DataFormats.FileDrop,paths),ExternalDragEffects);}finally{libraryDragActive=false;}}
   };
  }Groups.MultiSelect=true;Groups.AllowUserToOrderColumns=true;}
  bool groupColumnsLoading;string groupSort="Name";ListSortDirection groupDirection=ListSortDirection.Ascending;
  string GroupColumnsPath{get{return Path.Combine(PortablePaths.Data,"Spalten-Ordner.tsv");}}
  void ConfigureGroupColumns(){
   groupColumnsLoading=true;Groups.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.None;
   Groups.RowHeadersVisible=false;Groups.DefaultCellStyle.Padding=new Padding(8,0,4,0);Groups.Columns.Add("Name","Ordner");Groups.Columns.Add("Anzahl","Titel");Groups.Columns.Add("Info","Pfad");Groups.Columns["Anzahl"].ValueType=typeof(int);Groups.Columns["Name"].MinimumWidth=180;Groups.Columns["Info"].MinimumWidth=200;
   int[] widths={340,100,450};int n=0;foreach(DataGridViewColumn column in Groups.Columns){column.Width=widths[n++];column.MinimumWidth=50;column.SortMode=DataGridViewColumnSortMode.Automatic;}
   try{if(File.Exists(GroupColumnsPath))foreach(string line in File.ReadAllLines(GroupColumnsPath)){var a=line.Split('\t');if(a.Length!=4||!Groups.Columns.Contains(a[0]))continue;var column=Groups.Columns[a[0]];int index,width;bool visible;if(Int32.TryParse(a[1],out index))column.DisplayIndex=Math.Max(0,Math.Min(2,index));if(Int32.TryParse(a[2],out width))column.Width=Math.Max(50,Math.Min(1500,width));if(Boolean.TryParse(a[3],out visible))column.Visible=visible;}}catch{}
   if(!Groups.Columns.Cast<DataGridViewColumn>().Any(c=>c.Visible))Groups.Columns[0].Visible=true;
   groupColumnsLoading=false;var menu=new ContextMenuStrip();menu.Opening+=(s,e)=>{menu.Items.Clear();foreach(DataGridViewColumn c in Groups.Columns){var column=c;var item=new ToolStripMenuItem(c.HeaderText){Checked=c.Visible};item.Click+=(a,b)=>{if(column.Visible&&Groups.Columns.Cast<DataGridViewColumn>().Count(x=>x.Visible)==1)return;column.Visible=!column.Visible;SaveGroupColumns();};menu.Items.Add(item);}ModernTheme.Apply(menu);};
   foreach(DataGridViewColumn c in Groups.Columns)c.HeaderCell.ContextMenuStrip=menu;
   Groups.Disposed+=(s,e)=>menu.Dispose();Groups.ColumnWidthChanged+=(s,e)=>SaveGroupColumns();Groups.ColumnDisplayIndexChanged+=(s,e)=>SaveGroupColumns();Groups.ColumnStateChanged+=(s,e)=>{if(e.StateChanged==DataGridViewElementStates.Visible)SaveGroupColumns();};Groups.Sorted+=(s,e)=>{if(Groups.SortedColumn!=null){groupSort=Groups.SortedColumn.Name;groupDirection=Groups.SortOrder==SortOrder.Descending?ListSortDirection.Descending:ListSortDirection.Ascending;}};
  }
  void SaveGroupColumns(){if(groupColumnsLoading)return;try{Directory.CreateDirectory(PortablePaths.Data);File.WriteAllLines(GroupColumnsPath,Groups.Columns.Cast<DataGridViewColumn>().Select(c=>c.Name+"\t"+c.DisplayIndex+"\t"+c.Width+"\t"+c.Visible));}catch{}}
  public void RestoreGroupSort(){if(Groups.Columns.Contains(groupSort))Groups.Sort(Groups.Columns[groupSort],groupDirection);}
  readonly Label counterTitles=TextLabel("Titel: 0",13),counterAlbums=TextLabel("Alben: 0",13),counterArtists=TextLabel("Interpreten: 0",13),counterSelected=TextLabel("Markiert: 0",13),counterFavorites=TextLabel("Favoriten: 0",13);
  public void PresentSearchResults(bool navigate=true){LibraryMode="Titel";if(navigate)SelectStudioPage("Bibliothek");Groups.Visible=false;Songs.Visible=true;SongPane.ShowPane();SongPane.BringToFront();RefreshStudioLibrary();}
  bool operationVisible;
  public void ShowOperation(bool active){operationVisible=active;Status.Dock=Progress.Dock=DockStyle.None;Status.AutoSize=false;Status.AutoEllipsis=true;Status.Visible=Progress.Visible=active;Status.BringToFront();Progress.BringToFront();LayoutStudio();}
  public void SetLibraryCounters(LibraryCountSnapshot counts){counterTitles.Text="Titel: "+counts.Titles.ToString("N0");counterAlbums.Text="Alben: "+counts.Albums.ToString("N0");counterArtists.Text="Interpreten: "+counts.Artists.ToString("N0");}
  public void SetSelectionCounters(int selected,int favorites){string selection="Markiert: "+selected.ToString("N0"),stars="Favoriten: "+favorites.ToString("N0");if(counterSelected.Text==selection&&counterFavorites.Text==stars)return;counterSelected.Text=selection;counterFavorites.Text=stars;}
  void SetReferenceColumns(){restoringStudio=true;try{var wanted=new[]{"Interpret","Titel","Album","Jahr","Genre","Dauer"};var widths=new[]{180,290,190,90,110,85};foreach(DataGridViewColumn c in Songs.Columns)c.Visible=wanted.Contains(c.Name);for(int i=0;i<wanted.Length;i++){var c=Songs.Columns[wanted[i]];c.Width=widths[i];c.DisplayIndex=i;}foreach(string name in wanted.Reverse())Songs.Columns[name].DisplayIndex=0;}finally{restoringStudio=false;}}
  void StyleStudioGrid(DataGridView grid){grid.EnableHeadersVisualStyles=false;grid.Font=StudioDrawing.Font(13*StudioScale);grid.DefaultCellStyle.Font=grid.Font;grid.RowsDefaultCellStyle.Font=grid.Font;grid.AlternatingRowsDefaultCellStyle.Font=grid.Font;grid.ColumnHeadersHeight=Px(34);grid.ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing;grid.RowTemplate.Height=22;foreach(DataGridViewRow r in grid.Rows)r.Height=22;grid.ColumnHeadersDefaultCellStyle.Font=StudioDrawing.Font(13*StudioScale);grid.ColumnHeadersDefaultCellStyle.Padding=new Padding(12,0,8,0);grid.DefaultCellStyle.Padding=new Padding(12,0,8,0);grid.BackgroundColor=ModernTheme.Navy;grid.BorderStyle=BorderStyle.None;grid.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;grid.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;grid.ColumnHeadersDefaultCellStyle.BackColor=StudioDrawing.Hex("#242237");grid.ColumnHeadersDefaultCellStyle.ForeColor=StudioDrawing.Hex("#bbb4cc");grid.DefaultCellStyle.BackColor=ModernTheme.Navy;grid.AlternatingRowsDefaultCellStyle.BackColor=ModernTheme.Navy;grid.GridColor=StudioDrawing.Hex("#2b293b");grid.RowHeadersVisible=grid==Songs;grid.RowHeadersWidth=Px(42);grid.RowHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;grid.AllowUserToResizeRows=false;}
  bool studioLayingOut;
  void LayoutStudio(){if(studioLayingOut)return;studioLayingOut=true;try{LayoutStudioCore();}finally{studioLayingOut=false;}}
  void LayoutStudioCore(){if(studioSwitchDepth>0&&!studioCommitting)return;if(IsDisposed||Disposing||studioHeader==null||studioHeader.IsDisposed||ClientSize.Width<1)return;float w=ClientSize.Width/StudioScale,h=ClientSize.Height/StudioScale;bool full=w>1100;float left=full?226:185,right=!settingsPage?(full?315:270):0,centerX=left+10,centerW=w-centerX-10-(right>0?right+10:0),bodyHeight=h-166-(operationVisible?28:0);Status.SetBounds(Px(centerX),Px(h-114),Px(centerW),Px(20));Progress.SetBounds(Px(centerX),Px(h-92),Px(centerW),Px(6));studioHeader.SetBounds(0,0,Px(w-10),Px(64));studioHeader.Controls["StudioLogo"].SetBounds(Px(20),Px(12),Px(40),Px(40));studioHeader.Controls["StudioName"].SetBounds(Px(72),Px(10),Px(290),Px(27));studioHeader.Controls["StudioVersion"].SetBounds(Px(72),Px(37),Px(230),Px(17));var search=studioHeader.Controls.OfType<StudioPanel>().FirstOrDefault();if(search==null)return;float sw=full?Math.Min(440,w*.46f):250;search.SetBounds(Px(w-30-sw),Px(VoiceStatus.Visible?2:10),Px(sw),Px(44));VoiceStatus.SetBounds(search.Left,Px(47),search.Width,Px(16));search.Controls[0].SetBounds(Px(9),Px(5),Px(32),Px(34));if(Math.Abs(SearchBox.Font.Size-16*StudioScale)>.1)SearchBox.Font=StudioDrawing.Font(16*StudioScale);SearchBox.SetBounds(Px(48),Px(11),Px(sw-48-74),Px(24));search.Controls[2].SetBounds(Px(sw-72),Px(5),Px(32),Px(34));Microphone.SetBounds(Px(sw-37),Px(5),Px(32),Px(34));studioNavigation.SetBounds(0,Px(74),Px(left),Px(bodyHeight));LayoutStudioNavigation(left);
   int i=0;
   bool wrapTools=centerW<790;float rw=Math.Max(240,right-17);float th=22,ah=String.IsNullOrEmpty(nowAlbum.Text)?0:18,block=th+6+19+(ah>0?6+ah:0),nh=wrapTools?170:126,rowHeight=nh-56,textY=44+(rowHeight-block)/2;int toolbarTop=Px(32),toolbarHeight=SharedToolbarHeight(Px(centerW));
   toolbarHeight=AdjustableToolbarHeight(Px(centerW),toolbarHeight,Px(bodyHeight));
   int listTop=toolbarTop+toolbarHeight+Px(8);
   studioCenter.SetBounds(Px(centerX),Px(74),Px(centerW),Px(bodyHeight));studioRight.Visible=!settingsPage;studioRight.SetBounds(Px(w-10-right),Px(74),Px(right),Px(bodyHeight));libraryCard.SetBounds(0,0,Px(centerW),toolbarTop+toolbarHeight);studioSummary.SetBounds(Px(16),Px(52),Px(centerW-32),Px(18));int counterX=Px(16);foreach(var label in new[]{counterTitles,counterAlbums,counterArtists,counterSelected,counterFavorites}){Control counterParent=studioPage=="Bibliothek"?(Control)libraryCard:studioCenter;if(label.Parent!=counterParent)label.Parent=counterParent;label.BackColor=studioPage=="Bibliothek"?Color.Transparent:ModernTheme.Background;int width=TextRenderer.MeasureText(label.Text.Split(':')[0]+": 999.999",label.Font).Width;label.SetBounds(counterX,Px(8),width,Px(18));counterX+=width+Px(20);label.BringToFront();}float tx=16;int[] tabWidths={75,90,113,84};i=0;foreach(var tab in modeButtons.Values){tab.SetBounds(Px(tx),Px(32),Px(tabWidths[i]),Px(36));tx+=tabWidths[i++]+5;}
   if(studioPage=="Bibliothek")tableCard.SetBounds(0,listTop,Px(centerW),Math.Max(1,studioCenter.Height-listTop));tableTitle.Text=LibraryMode=="Titel"?"Titelliste":LibraryMode=="Ordner"?"Ordnerliste":LibraryMode;tableTitle.SetBounds(Px(16),Px(12),Px(122),Px(26));tableTitle.Visible=false;tableHint.Visible=false;tableHint.SetBounds(Px(335),Px(14),Px(Math.Max(40,centerW-351)),Px(24));
   nowCard.SetBounds(0,-rightScroll.ScrollOffset,Px(rw),Px(nh));nowCard.Controls["NowHeading"].SetBounds(Px(16),Px(12),Px(rw-32),Px(24));nowArt.SetBounds(Px(16),Px(44+(rowHeight-64)/2),Px(64),Px(64));nowTitle.SetBounds(Px(96),Px(textY),Px(rw-112),Px(th));nowArtist.SetBounds(Px(96),Px(textY+th+6),Px(rw-112),Px(19));nowAlbum.SetBounds(Px(96),Px(textY+th+6+19+6),Px(rw-112),Px(ah));bool folderMode=LibraryMode=="Ordner";TagPane.Visible=!folderMode;folderEditPanel.Visible=folderMode;
   TagPane.SetBounds(0,Px(nh+10)-rightScroll.ScrollOffset,Px(rw),Math.Max(TagEditor.MinimumSize.Height,Px(Math.Max(220,bodyHeight-nh-10))));
   folderEditPanel.SetBounds(0,Px(nh+10)-rightScroll.ScrollOffset,Px(rw),Px(228));
   folderEditNameLabel.SetBounds(Px(16),Px(12),Px(rw-32),Px(20));folderEditName.SetBounds(Px(16),Px(35),Px(rw-32),Px(34));
   folderEditNumberLabel.SetBounds(Px(16),Px(81),Px(rw-32),Px(20));folderEditNumber.SetBounds(Px(16),Px(104),Px(rw-32),Px(34));folderSaveButton.SetBounds(Px(16),Px(157),Px(rw-32),Px(42));
   rightScroll.ContentHeight=Px(nh+10)+(folderMode?folderEditPanel.Height:TagPane.Height);PlayerPane.SetBounds(Px(10),Px(h-82),Px(w-20),Px(72));Player.Height=Px(72);bool module=studioPage!="Bibliothek";
   studioLibrary.Dock=DockStyle.None;ModuleHost.Dock=DockStyle.None;libraryCard.Visible=!module;
   if(module&&(settingsPage||studioPage=="Video-Audio-Import")){
    ModuleHost.SetBounds(0,toolbarTop,Px(centerW),Math.Max(1,studioCenter.Height-toolbarTop));studioLibrary.Visible=false;
   }else if(module){
    ModuleHost.SetBounds(0,toolbarTop,Px(centerW),toolbarHeight);
    studioLibrary.SetBounds(0,listTop,Px(centerW),Math.Max(1,studioCenter.Height-listTop));
    tableCard.SetBounds(0,0,studioLibrary.Width,studioLibrary.Height);
   }else studioLibrary.SetBounds(0,0,Px(centerW),studioCenter.Height);
   if(listDivider!=null){listDivider.Visible=module&&AdjustableList;listDivider.SetBounds(0,toolbarTop+toolbarHeight,Px(centerW),Px(8));if(listDivider.Visible)listDivider.BringToFront();}
   studioRows.SetBounds(Px(16),Px(8),Math.Max(1,tableCard.Width-Px(32)),Math.Max(1,tableCard.Height-Px(20)));
   foreach(var label in new[]{counterTitles,counterAlbums,counterArtists,counterSelected,counterFavorites})label.BringToFront();}
  void LayoutStudioNavigation(float width){
   int y=Px(12);
   studioNavigation.SuspendLayout();
   try{
    foreach(string key in new[]{"Bibliothek","Cover-Studio","Coversuche","Coverbearbeitung","Covergestaltung","Cover zuweisen / exportieren","Single-Cover entfernen","Audio-Werkzeuge","Tag-Editor","MP3Gain","fre:ac","FFmpeg","Video-Audio-Import","Musikerkennung","Export","Statistiken","Wiedergabelisten","Einstellungen"}){
     var button=(StudioActionButton)studioNav[key];
     bool child=String.IsNullOrEmpty(button.Symbol);
     bool audio=key=="Tag-Editor"||key=="MP3Gain"||key=="fre:ac"||key=="FFmpeg"||key=="Video-Audio-Import";
     bool show=!child||(audio?audioExpanded:coverExpanded);
     button.Visible=show;
     if(!show)continue;
     int x=Px(child?30:12);
     int buttonWidth=Math.Max(Px(50),Px(width)-x-Px(4)-studioNavigation.RailWidth);
     int height=Math.Max(Px(child?38:46),button.NavigationHeight(buttonWidth,StudioScale));
     button.SetBounds(x,y-studioNavigation.ScrollOffset,buttonWidth,height);
     y+=height+Px(4);
    }
    studioNavigation.Controls["Navigationstrenner"].Visible=false;
    libraryFooter.Visible=false;
    studioNavigation.ContentHeight=y+Px(8);
   }finally{studioNavigation.ResumeLayout();}
  }
  void ShowStudioImport(Control anchor){var menu=new ContextMenuStrip();menu.Items.Add("♫ Dateien auswählen",null,(s,e)=>{using(var d=new AppOpenFileDialog{Filter="Audiodateien|*.mp3;*.flac;*.wav;*.m4a;*.aac;*.ogg;*.opus;*.wma;*.aif;*.aiff;*.mp4;*.mkv;*.mov;*.avi;*.webm",Multiselect=true})if(d.ShowDialog(this)==DialogResult.OK&&PathsDropped!=null)PathsDropped(d.FileNames,-1);});menu.Items.Add("▤ Ordner auswählen",null,(s,e)=>InvokeCommand("Ordner laden"));menu.Show(anchor,new Point(0,anchor.Height));}
  void SortStudio(string name,bool flip){var grid=LibraryMode=="Titel"?Songs:Groups;if(!grid.Columns.Contains(name))return;bool descending=grid.SortOrder==SortOrder.Descending;if(flip&&grid.SortedColumn==grid.Columns[name])descending=!descending;grid.Sort(grid.Columns[name],descending?ListSortDirection.Descending:ListSortDirection.Ascending);RefreshSortButton();}
  void RefreshSortButton(){}
  public void InvokeCommand(string text){ToolStripMenuItem item;if(commands.TryGetValue(text,out item)&&item.Enabled)item.PerformClick();}
  public void SetStudioSummary(int tracks,int albums,int artists){studioSummary.Text=tracks.ToString("N0")+" Titel   |   "+albums+" Alben   |   "+artists+" Interpreten";libraryFooter.Text="MUSIKVERZEICHNIS\n\nLokale Musikdateien\n"+tracks+" Titel geladen";}
  public void SetVoiceState(bool active,string message){VoiceStatus.Text=message;VoiceStatus.Visible=active||!message.StartsWith("Mikrofon ausgeschaltet",StringComparison.Ordinal);LayoutStudio();if(studioSummary!=null)studioSummary.Text=message;var button=Microphone as StudioActionButton;if(button!=null){button.Active=active;button.Invalidate();}Microphone.AccessibleName=active?"Sprachsteuerung beenden":"Sprachsteuerung starten";studioTips.SetToolTip(Microphone,message);
#if NET8_0_OR_GREATER
   SearchBox.PlaceholderText=active?message:"Musik suchen ...";
#endif
  }
  public void RefreshStudioLibrary(){RefreshStudioNow();if(IsDisposed||Disposing||studioBatch||!studioInstalled||modeButtons.Count==0)return;RefreshSortButton();foreach(var pair in modeButtons){pair.Value.Active=pair.Key==LibraryMode;pair.Value.Invalidate();}LayoutStudio();}
  public event Action<string,string,string> FolderSaveRequested;
  StudioPanel folderEditPanel;StudioTextBox folderEditName,folderEditNumber;Label folderEditNameLabel,folderEditNumberLabel;StudioActionButton folderSaveButton;bool loadingFolderEditor;
  void InitializeFolderEditor(){
   folderEditPanel=new StudioPanel{Name="Ordnerbearbeitung",Tag="StudioExact"};folderEditName=new StudioTextBox{Tag="StudioExact",BorderStyle=BorderStyle.FixedSingle,BackColor=StudioDrawing.Hex("#29263B"),ForeColor=Color.White,Font=StudioDrawing.Font(14)};folderEditNumber=new StudioTextBox{Tag="StudioExact",BorderStyle=BorderStyle.FixedSingle,BackColor=StudioDrawing.Hex("#29263B"),ForeColor=Color.White,Font=StudioDrawing.Font(14)};folderEditNameLabel=TextLabel("Ordnername",12);folderEditNumberLabel=TextLabel("Ordnernummer (optional)",12);folderEditName.AccessibleName="Ordnername";folderEditNumber.AccessibleName="Ordnernummer";
   folderSaveButton=new StudioActionButton{Text="Ordner speichern",Primary=true};
   folderEditPanel.Controls.Add(folderEditNameLabel);folderEditPanel.Controls.Add(folderEditNumberLabel);folderEditPanel.Controls.Add(folderEditName);folderEditPanel.Controls.Add(folderEditNumber);folderEditPanel.Controls.Add(folderSaveButton);
   folderSaveButton.Click+=(sender,args)=>{if(!loadingFolderEditor&&FolderSaveRequested!=null)FolderSaveRequested(selectedFolderPath,folderEditName.Text,folderEditNumber.Text);};
   rightScroll.Controls.Add(folderEditPanel);
  }
  void UpdateFolderEditor(){
   if(folderEditPanel==null)return;loadingFolderEditor=true;try{
    string name=selectedFolderName??"";var match=System.Text.RegularExpressions.Regex.Match(name,@"^(\d{3})\s+(.+)$");
    folderEditNumber.Text=match.Success?match.Groups[1].Value:"";
    folderEditName.Text=match.Success?match.Groups[2].Value:name;
   }finally{loadingFolderEditor=false;}
  }
  string selectedFolderName,selectedFolderPath;Image selectedFolderArtwork;
  public void SetCurrentFolder(string name,string path,Image artwork=null){
   var next=artwork==null?null:new Bitmap(artwork);
   selectedFolderArtwork?.Dispose();selectedFolderArtwork=next;
   if(!String.Equals(selectedFolderName,name,StringComparison.Ordinal)||!String.Equals(selectedFolderPath,path,StringComparison.OrdinalIgnoreCase)){
    selectedFolderName=name;selectedFolderPath=path;UpdateFolderEditor();
   }
   RefreshStudioNow();
  }
  string selectedAlbumName;Image selectedAlbumArtwork;
  internal void SetCurrentAlbum(string name,Image artwork){
   selectedAlbumArtwork?.Dispose();selectedAlbumArtwork=artwork;selectedAlbumName=name;
   RefreshStudioNow();
  }
  Song displayedSong;Image displayedArtwork;public Song DisplayedSong{get{return displayedSong;}}
  public void SetCurrentSong(Song song,Image artwork){displayedSong=song;displayedArtwork=artwork;RefreshStudioNow();}
  public void RefreshStudioNow(){
   if(studioBatch||IsDisposed||Disposing||nowTitle==null||nowTitle.IsDisposed)return;
   var song=displayedSong;
   bool titleMode=LibraryMode!="Ordner"&&LibraryMode!="Alben";
   nowArt.Cursor=titleMode&&song!=null?Cursors.Hand:Cursors.Default;
   studioTips.SetToolTip(nowArt,titleMode&&song!=null?"Doppelklick: Cover suchen":"");
   if(LibraryMode=="Ordner"){
    nowCard.Controls["NowHeading"].Text="Aktueller Ordner";nowTitle.Text=selectedFolderName??"Kein Ordner";nowArtist.Text=selectedFolderPath??"";nowAlbum.Text="";
    nowArt.Initials="▤";nowArt.Artwork=selectedFolderArtwork;nowArt.PaletteIndex=0;
   }else if(LibraryMode=="Alben"){
    nowCard.Controls["NowHeading"].Text="Aktuelles Album";nowTitle.Text=selectedAlbumName??"Kein Album";nowArtist.Text="";nowAlbum.Text="";
    nowArt.Initials="♫";nowArt.Artwork=selectedAlbumArtwork;nowArt.PaletteIndex=0;
   }else{
    nowCard.Controls["NowHeading"].Text="Aktueller Titel";nowTitle.Text=song==null?"Kein Titel":song.Title;nowArtist.Text=song==null?"Musikbox-Werkstatt":song.Artist;nowAlbum.Text=song==null?"":song.Album;
    nowArt.Initials=song==null?"♫":song.Artist;nowArt.Artwork=displayedArtwork;nowArt.PaletteIndex=song==null?0:song.StudioColorIndex;
   }
   nowArt.Invalidate();
   studioTips.SetToolTip(nowTitle,nowTitle.Text);studioTips.SetToolTip(nowArtist,nowArtist.Text);studioTips.SetToolTip(nowAlbum,nowAlbum.Text);
   LayoutStudio();
  }
  int studioSwitchDepth;bool studioCommitting;string studioPage="Bibliothek",pendingStudioPage;StudioRedrawScope studioRedraw;Control pendingModule;
  internal bool IsTagEditorPage => studioPage=="Tag-Editor"||studioPage=="Tag-Konvertierung";
  sealed class PageChange:IDisposable {MainView view;public PageChange(MainView view){this.view=view;}public void Dispose(){if(view!=null){var old=view;view=null;old.EndStudioPageChange();}}}
  public IDisposable BeginStudioPageChange(string page){if(studioSwitchDepth++==0){studioRedraw=new StudioRedrawScope(studioCenter);pendingStudioPage=page;}return new PageChange(this);}
  void EndStudioPageChange(){if(--studioSwitchDepth>0)return;studioCommitting=true;try{ApplyStudioPage(pendingStudioPage??studioPage);LayoutStudio();}finally{studioCommitting=false;pendingStudioPage=null;if(studioRedraw!=null){studioRedraw.Dispose();studioRedraw=null;}RevealModule();}}
  public void SelectStudioPage(string page){if(studioSwitchDepth>0){pendingStudioPage=page;return;}if(studioPage==page)return;using(BeginStudioPageChange(page)){} }
  void ApplyStudioPage(string page){studioPage=page;foreach(var pair in studioNav){var b=(StudioActionButton)pair.Value;bool active=pair.Key==page;if(b.Active!=active){b.Active=active;b.Invalidate();}}settingsPage=new[]{"Export","Statistiken","Wiedergabelisten","Einstellungen"}.Contains(page);bool library=page=="Bibliothek";studioLibrary.Visible=!settingsPage&&studioPage!="Video-Audio-Import";ModuleHost.Visible=!library;}
  Action<string[]> moduleFilesDropped;
  void RevealModule(){var next=pendingModule;pendingModule=null;if(next!=null&&!next.IsDisposed){next.Visible=true;next.BringToFront();}}
  public void ShowModule(Control content,Action<string[]> filesDropped=null){
   content.Visible=false;ModernTheme.Apply(content);var next=new StudioModuleScroll(content){Visible=false,Dock=DockStyle.Fill};ModernTheme.Apply(next);
   ModuleHost.SuspendLayout();try{
    moduleFilesDropped=filesDropped;
    foreach(var previous in ModuleHost.Controls.Cast<Control>().ToArray()){previous.Visible=false;ModuleHost.Controls.Remove(previous);previous.Dispose();}
    pendingModule=next;ModuleHost.Controls.Add(next);content.Visible=true;
   }finally{ModuleHost.ResumeLayout(true);}
   if(studioSwitchDepth==0){ModuleHost.Visible=true;studioLibrary.Visible=!settingsPage;LayoutStudio();RevealModule();}
  }
  void UpdateStudioPanes(){if(nowCard==null)return;SongPane.Visible=!SongPane.IsHidden&&LibraryMode=="Titel";TagPane.Visible=!TagPane.IsHidden;PlayerPane.Visible=!PlayerPane.IsHidden;foreach(var item in paneItems)item.Value.Checked=!item.Key.IsHidden;}
  void RestoreStudioLayout(){foreach(var pane in Panes){pane.DockBack();pane.ShowPane();}LayoutStudio();}
  string StudioColumnsFile{get{return customLayoutFile?layoutFile+".Spalten.tsv":Path.Combine(PortablePaths.Data,"Spalten-Studio.tsv");}}
  string SharedStudioColumnsFile{get{return customLayoutFile?null:Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Musikbox-Werkstatt","Spalten-Studio.tsv");}}
  bool studioColumnSaveQueued;
  void QueueStudioColumnsSave(){
   if(studioColumnSaveQueued||!studioColumnsReady||restoringStudio||!IsHandleCreated||IsDisposed)return;
   studioColumnSaveQueued=true;
   BeginInvoke((Action)(()=>{studioColumnSaveQueued=false;if(!IsDisposed&&!Disposing)SaveStudioColumns();}));
  }
  void SaveStudioColumns(){if(!studioColumnsReady||restoringStudio)return;try{StudioColumnLayout.Save(Songs,StudioColumnsFile,SharedStudioColumnsFile);}catch(IOException){}catch(UnauthorizedAccessException){}}
  void LoadStudioColumns(){bool before=restoringStudio;restoringStudio=true;try{StudioColumnLayout.Load(Songs,StudioColumnsFile,SharedStudioColumnsFile);}finally{restoringStudio=before;}}

 }
}
