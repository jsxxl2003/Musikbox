using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Drawing;using System.Reflection;using System.Threading.Tasks;using System.Diagnostics;using System.Runtime.InteropServices;using System.Windows.Forms;using Musikbox;using MusikboxTests;
static class IphoneUi23 {
 sealed class WaitingWorker:IIphoneTransferWorker {
  internal int Calls;internal readonly TaskCompletionSource<FavoriteTransferResult> Completion=new TaskCompletionSource<FavoriteTransferResult>(TaskCreationOptions.RunContinuationsAsynchronously);
  public bool Available{get{return true;}}
  public Task<FavoriteTransferResult> RunAsync(IphoneTransferJob job){Calls++;File.WriteAllText(Path.Combine(job.Root,"Protokoll.txt"),"Synchronisationsdienst meldet Abschluss. Ergebnis wird jetzt zurückgelesen.\r\n");return Completion.Task;}
  internal void Finish(){Completion.TrySetResult(new FavoriteTransferResult{Success=true,Completed=true,Message="Simulierter vollständiger Abschluss",Items=new List<FavoriteTransferStatus>()});}
 }
 sealed class SilentInput:IVoiceInput {public event Action<byte[],int> DataAvailable;public event Action<Exception> Stopped;public void Start(){}public void Dispose(){}}
 [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int message,IntPtr wp,IntPtr lp);
 [DllImport("user32.dll")]static extern bool GetKeyboardState(byte[] state);
 [DllImport("user32.dll")]static extern bool SetKeyboardState(byte[] state);
 static Exception uiError;static int count;
 static object Field(object target,string name)=>target.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(target);
 static object Call(object target,string name,params object[] args)=>target.GetType().GetMethod(name,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(target,args);
 static IEnumerable<Control> All(Control c){yield return c;foreach(Control child in c.Controls)foreach(var x in All(child))yield return x;}
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);Console.WriteLine("PASS "+message);count++;}
 static void Pump(){Application.DoEvents();if(uiError!=null)throw new Exception("Windows-UI-Fehler",uiError);}
 static void Wait(Func<bool> ready){var time=Stopwatch.StartNew();while(time.ElapsedMilliseconds<12000){Pump();if(ready())return;System.Threading.Thread.Sleep(10);}throw new Exception("UI-Zeitlimit");}
 static void ClickRow(DataGridView grid,int row,bool control){var rect=grid.GetCellDisplayRectangle(grid.Columns["Titel"].Index,row,true);var point=new IntPtr((rect.Left+Math.Min(30,rect.Width/2))|((rect.Top+rect.Height/2)<<16));var saved=new byte[256];GetKeyboardState(saved);var keys=(byte[])saved.Clone();keys[17]=control?(byte)128:(byte)0;SetKeyboardState(keys);try{SendMessage(grid.Handle,0x201,new IntPtr(control?9:1),point);SendMessage(grid.Handle,0x202,new IntPtr(control?8:0),point);}finally{SetKeyboardState(saved);}Pump();}
 static void CheckHeader(DataGridView grid){
  var style=new DataGridViewCellStyle();var formatting=new DataGridViewCellFormattingEventArgs(-1,0,null,typeof(string),style);typeof(DataGridView).GetMethod("OnCellFormatting",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(grid,new object[]{formatting});Check(!formatting.FormattingApplied,"Favoritenformatter ignoriert Zeilenkopfindex -1 aus echtem Fehlerprotokoll");
  grid.Rows[0].ErrorText="Testfehler für Zeilenkopf-Symbol";var rect=grid.GetCellDisplayRectangle(-1,0,true);var p=new IntPtr((rect.Left+Math.Max(1,rect.Width-7))|((rect.Top+rect.Height/2)<<16));SendMessage(grid.Handle,0x200,IntPtr.Zero,p);Pump();grid.Rows[0].ErrorText="";Check(uiError==null,"Mausbewegung über Zeilenkopf mit Fehlersymbol wirft keinen Indexfehler");
 }
 [STAThread]static int Main(){Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.ThreadException+=(s,e)=>uiError=e.Exception;int result=1;using(var host=new Form{Opacity=0,ShowInTaskbar=false,Size=new Size(1,1)}){host.Shown+=(s,e)=>host.BeginInvoke((Action)(()=>{result=Run();host.Close();}));Application.Run(host);}return result;}
 static int Run(){string root=Path.Combine(Path.GetTempPath(),"MW-iPhone-UI23-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);var worker=new WaitingWorker();try{
  using(var view=new MainView(Path.Combine(root,"layout.json"))){var voice=new VoiceService(()=>new SilentInput(),(bytes,prompt,token)=>Task.FromResult(""),false);var controller=new Controller(view,Path.Combine(root,"backups"),new Playback(new PlaybackTestDevice()),voice,worker);var project=new Project();var folder=new BoxFolder{Name="000 Test",Theme="Testalbum",SourceDirectory=root};project.Folders.Add(folder);
   var originals=new Dictionary<string,byte[]>();for(int i=0;i<8;i++){string path=Path.Combine(root,"Test "+i+".mp3");using(var file=File.Create(path))for(int n=0;n<100;n++){var frame=new byte[417];frame[0]=255;frame[1]=251;frame[2]=144;frame[3]=100;file.Write(frame,0,frame.Length);}using(var tag=TagLib.File.Create(path)){tag.Tag.Title="Titel "+i;tag.Tag.Performers=new[]{"Interpret "+i};tag.Tag.Album="Testalbum";tag.Save();}originals[path]=File.ReadAllBytes(path);var song=MediaMetadata.Read(path);song.Favorite=i==0?(bool?)true:null;folder.Songs.Add(song);}
   Call(controller,"ReplaceProject",project,null,true);view.Show();view.WindowState=FormWindowState.Normal;view.ClientSize=new Size(1600,950);Wait(()=>view.Songs.Rows.Count==8);view.Songs.ClearSelection();view.Songs.CurrentCell=view.Songs.Rows[0].Cells["Titel"];view.Songs.Rows[0].Selected=true;Pump();CheckHeader(view.Songs);
   Call(controller,"SendToIphone");var dialog=Application.OpenForms.OfType<IphoneTransferView>().Single();dialog.Files.Checked=false;dialog.Covers.Checked=false;dialog.Favorites.Checked=true;dialog.StartTransfer.PerformClick();Wait(()=>worker.Calls==1);Check(!(bool)Field(controller,"busy")&&(bool)Field(controller,"iphoneSending"),"Produktiver iPhone-Controller verwendet eigene Sitzung statt globaler App-Sperre");Wait(()=>!dialog.Visible);
   var nav=(Dictionary<string,StudioActionButton>)Field(view,"studioNav");foreach(string page in new[]{"Statistiken","Export","Bibliothek"}){Check(nav[page].Enabled,"Kategorie "+page+" bleibt während Nachprüfung aktiviert");nav[page].PerformClick();Pump();Check((string)Field(view,"studioPage")==page,"Kategorie "+page+" öffnet sich tatsächlich während wartender iPhone-Sitzung");}
   Check(view.Songs.Enabled&&view.TagEditor.Enabled,"Titelliste und Metadaten bleiben während iPhone-Prüfung bedienbar");ClickRow(view.Songs,1,false);ClickRow(view.Songs,2,true);Check(view.Songs.SelectedRows.Count==2,"Echte Strg-Mausklicks markieren mehrere Titel während laufender Nachprüfung");CheckHeader(view.Songs);
   Call(controller,"SendToIphone");Pump();Check(worker.Calls==1&&Application.OpenForms.OfType<IphoneTransferView>().Count()==1,"Erneuter Übernahmeaufruf öffnet Status statt parallelen Gerätezugriff zu starten");dialog.Hide();worker.Finish();Wait(()=>!(bool)Field(controller,"iphoneSending")&&dialog.IsDisposed);Check(view.Songs.SelectedRows.Count==2&&view.Songs.Rows.Count==8,"Übertragungsabschluss erhält inzwischen geänderte Auswahl und vollständige Bibliothek");Check(originals.All(p=>File.ReadAllBytes(p.Key).SequenceEqual(p.Value)),"Navigation und parallele Auswahl ändern keine Musikdatei");
   view.Close();Pump();
  }
  Console.WriteLine("BESTANDEN: "+count+" Windows-Interaktionen mit absichtlich wartendem Geräteprozess; kein echtes iPhone.");return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}finally{worker.Finish();try{Directory.Delete(root,true);}catch{}}
 }
}
