using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing;

namespace Musikbox {
 public partial class Controller {
  void OpenIphoneVlcExport(){
   var songs=SelectedSongs();
   if(songs.Count==0&&v.LibraryMode=="Titel")songs=v.Songs.Rows.Cast<DataGridViewRow>().Select(row=>row.Tag as Song).Where(song=>song!=null).ToList();
   songs=songs.Where(s=>!String.IsNullOrWhiteSpace(s.Source)&&File.Exists(s.Source)).ToList();
   if(songs.Count==0){AppMessage.Show(v,"Bitte zuerst die gewünschten Musiktitel in der Titelliste markieren.");return;}
   using(var dialog=new Form{Text="iPhone – VLC-Musikexport",StartPosition=FormStartPosition.CenterParent,Width=700,Height=410,BackColor=Color.FromArgb(26,24,39),ForeColor=Color.White,Font=StudioDrawing.Font(15),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
    dialog.Text="iPhone – USB-Musikexport";
    dialog.Height=300;
    var help=new Label{Left=20,Top=18,Width=640,Height=75,ForeColor=Color.White,Text="USB: iPhone anschließen und entsperren.\r\nCopyTrans und der aktuelle Musikordner werden direkt geöffnet. Titel hinzufügen und in CopyTrans auf Aktualisieren klicken."};
    var status=new Label{Left=20,Top=108,Width=640,Height=48,ForeColor=Color.White,Text=songs.Count+" Titel · "+String.Join("; ",CopyTransExport.SourceFolders(songs))};
    var usb=MainView.StudioButton("CopyTrans + Musikordner öffnen",()=>{});usb.SetBounds(20,175,420,42);
    var cancel=MainView.StudioButton("Schließen",()=>{});cancel.SetBounds(450,175,210,42);
    dialog.Controls.AddRange(new Control[]{help,status,usb,cancel});
    usb.Click+=(s,e)=>{
     try{
      var candidates=new[]{
       Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"CopyTransManager.exe"),
       Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"CopyTrans Manager","CopyTransManager.exe"),
       Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"CopyTrans Manager","CopyTransManager.exe")
      };
      var folders=CopyTransExport.SourceFolders(songs);
      CopyTransExport.OpenSourceFolders(songs,info=>System.Diagnostics.Process.Start(info));
      var installed=candidates.FirstOrDefault(File.Exists);
      if(installed!=null)System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(installed){UseShellExecute=true});
      else AppMessage.Show(dialog,"CopyTrans Manager bitte über die vorhandene Desktop-Verknüpfung starten.");
      status.Text=songs.Count+" Titel · geöffnet: "+String.Join("; ",folders)+"\r\nIn CopyTrans hinzufügen und Aktualisieren drücken.";
     }catch(Exception ex){AppMessage.Show(dialog,ex.Message);}
    };
    cancel.Click+=(s,e)=>dialog.Close();
    dialog.ShowDialog(v);
   }
  }
 }
}