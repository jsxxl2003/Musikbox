using System;using System.Linq;using System.Drawing;using System.Windows.Forms;
namespace Musikbox {
 public sealed class IphonePreparationView:ModernForm {
  public readonly CheckBox Loudness=new CheckBox{Text="Lautstärke eingestellt?",AutoSize=true},Favorites=new CheckBox{Text="Gewünschte Favoritensterne gesetzt?",AutoSize=true},Covers=new CheckBox{Text="Cover hinzugefügt?",AutoSize=true};
  public readonly Button EditLoudness=MainView.StudioButton("Lautstärke einstellen",()=>{}),EditFavorites=MainView.StudioButton("Favoriten bearbeiten",()=>{}),EditCovers=MainView.StudioButton("Cover hinzufügen",()=>{}),Continue=MainView.StudioButton("Weiter zum Senden",()=>{},true),Cancel=MainView.StudioButton("Schließen",()=>{});
  public IphonePreparationView(int count){
   Text="Vor dem Senden ans iPhone";ClientSize=new Size(780,310);MinimumSize=new Size(740,340);StartPosition=FormStartPosition.CenterParent;
   var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=4,Padding=new Padding(14)};layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,65));layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,35));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));for(int i=0;i<3;i++)layout.RowStyles.Add(new RowStyle(SizeType.Percent,100f/3));
   var heading=new Label{Text=count+" ausgewählte Titel · Bitte die drei Punkte prüfen und bestätigen.",AutoSize=true,Dock=DockStyle.Fill,Padding=new Padding(0,0,0,14)};layout.Controls.Add(heading,0,0);layout.SetColumnSpan(heading,2);
   var checks=new[]{Loudness,Favorites,Covers};var buttons=new[]{EditLoudness,EditFavorites,EditCovers};for(int i=0;i<3;i++){checks[i].Dock=DockStyle.Fill;checks[i].Margin=new Padding(4,8,4,8);buttons[i].Dock=DockStyle.Fill;buttons[i].Margin=new Padding(6,6,6,6);layout.Controls.Add(checks[i],0,i+1);layout.Controls.Add(buttons[i],1,i+1);checks[i].CheckedChanged+=(s,e)=>Continue.Enabled=Loudness.Checked&&Favorites.Checked&&Covers.Checked;}
   var actions=new FlowLayoutPanel{Dock=DockStyle.Bottom,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Padding=new Padding(14),WrapContents=true};actions.Controls.Add(Continue);actions.Controls.Add(Cancel);Continue.Enabled=false;Cancel.Click+=(s,e)=>Close();Controls.Add(layout);Controls.Add(actions);ModernTheme.Apply(this);
  }
 }
 public partial class Controller {
  IphonePreparationView iphonePreparation;string iphonePreparationKey;readonly bool[] iphonePreparationChecks=new bool[3];
  void SendToIphone(){
   if(iphoneDialog!=null&&!iphoneDialog.IsDisposed){iphoneDialog.Show(v);iphoneDialog.Activate();return;}if(iphonePreparation!=null&&!iphonePreparation.IsDisposed){iphonePreparation.Show(v);iphonePreparation.Activate();return;}if(busy||iphoneSending)return;v.Songs.EndEdit();var songs=SelectedSongs();if(songs.Count==0){AppMessage.Show(v,"Bitte zuerst die gewünschten MP3-Titel markieren.");return;}
   string key=String.Join("|",songs.ConvertAll(s=>System.IO.Path.GetFullPath(s.Source)).OrderBy(s=>s,StringComparer.OrdinalIgnoreCase));if(key!=iphonePreparationKey){Array.Clear(iphonePreparationChecks,0,3);iphonePreparationKey=key;}
   var dialog=new IphonePreparationView(songs.Count);iphonePreparation=dialog;var checks=new[]{dialog.Loudness,dialog.Favorites,dialog.Covers};for(int i=0;i<3;i++)checks[i].Checked=iphonePreparationChecks[i];
   dialog.FormClosed+=(s,e)=>{for(int i=0;i<3;i++)iphonePreparationChecks[i]=checks[i].Checked;iphonePreparation=null;};
   Action<int,string> edit=(index,page)=>{checks[index].Checked=false;dialog.Close();bool previous=refresh;refresh=true;try{foreach(DataGridViewRow row in v.Songs.Rows)row.Selected=songs.Contains(row.Tag as Song);}finally{refresh=previous;}OpenStudioModule(page);if(index==1){v.Songs.Columns["Favorit"].Visible=true;v.Songs.Focus();}};
   dialog.EditLoudness.Click+=(s,e)=>edit(0,"MP3Gain");dialog.EditFavorites.Click+=(s,e)=>edit(1,"Tag-Editor");dialog.EditCovers.Click+=(s,e)=>edit(2,"Cover zuweisen / exportieren");
   dialog.Continue.Click+=(s,e)=>{if(!checks.All(c=>c.Checked)||busy||iphoneSending)return;var selected=SelectedSongs();if(selected.Count!=songs.Count||selected.Except(songs).Any()){dialog.Close();SendToIphone();return;}dialog.Close();SendToIphoneCore(songs);};dialog.Show(v);
  }
 }
}
