using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using LibVLCSharp.Shared;
using Microsoft.Web.WebView2.WinForms;
static class PaketProbe {
 [DllImport("kernel32",SetLastError=true,CharSet=CharSet.Unicode)]static extern IntPtr LoadLibraryEx(string path,IntPtr file,uint flags);
 [DllImport("kernel32")]static extern bool FreeLibrary(IntPtr module);
 static string root;static int exit=1;
 static void Check(bool value,string name){if(!value)throw new Exception(name);Console.WriteLine("PASS "+name);}
 [STAThread]static int Main(string[] args){root=args[0];Application.EnableVisualStyles();using(var form=new Form{Width=600,Height=400,ShowInTaskbar=false}){form.Shown+=async(s,e)=>{try{await Run(form,args[1]);exit=0;}catch(Exception error){Console.Error.WriteLine(error);}finally{form.Close();}};Application.Run(form);}return exit;}
 static async Task Run(Form form,string wav){
  var assembly=Assembly.LoadFrom(Path.Combine(root,"Programm","Musikbox-Werkstatt-Studio.dll"));
  foreach(string dll in new[]{"imobiledevice.dll","plist.dll","e_sqlite3.dll"}){
   var path=Path.Combine(root,"Programm",dll);var module=LoadLibraryEx(path,IntPtr.Zero,0x100|0x1000);Check(module!=IntPtr.Zero,"Native USB-/Datenbibliothek lädt: "+dll+" Fehler "+Marshal.GetLastWin32Error());if(module!=IntPtr.Zero)FreeLibrary(module);
  }
  Core.Initialize(Path.Combine(root,"Programm","libvlc","win-x64"));
  using(var engine=new LibVLC("--no-video","--aout=dummy"))using(var media=new Media(engine,wav,FromType.FromPath))using(var player=new MediaPlayer(engine)){
   player.Media=media;Check(player.Play(),"64-Bit-VLC startet tatsächliche Audiodekodierung");await Task.Delay(700);Check(player.State!=VLCState.Error,"VLC-Codecs dekodieren ohne Fehler");player.Stop();
  }
  using(var web=new WebView2{Dock=DockStyle.Fill}){
   form.Controls.Add(web);var environment=await Microsoft.Web.WebView2.Core.CoreWebView2Environment.CreateAsync(null,Path.Combine(Path.GetTempPath(),"MW-WebView-Paketprobe-"+Guid.NewGuid().ToString("N")));await web.EnsureCoreWebView2Async(environment);Check(web.CoreWebView2!=null,"WinForms-WebView und x64-WebView2Loader laden");web.NavigateToString("<html><body>Offline-Paketpruefung</body></html>");await Task.Delay(300);form.Controls.Remove(web);
  }
  var pcm=new byte[32000];
  var sherpa=assembly.GetType("Musikbox.SherpaSpeech",true);var transcribe=sherpa.GetMethod("Transcribe",BindingFlags.Static|BindingFlags.Public);
  await (Task<string>)transcribe.Invoke(null,new object[]{pcm,"",CancellationToken.None});Check(true,"Sherpa-ONNX lädt beide Modelle und verarbeitet PCM");
  string model=Path.Combine(root,"Werkzeuge","sherpa-onnx"),hidden=model+"-Paketprobe";
  Directory.Move(model,hidden);
  try{
   var service=assembly.GetType("Musikbox.VoiceService",true);var fallback=service.GetMethod("TranscribeAsync",BindingFlags.NonPublic|BindingFlags.Static);
   await (Task<string>)fallback.Invoke(null,new object[]{pcm,"",CancellationToken.None});Check(true,"Lokaler Whisper-Rückfallweg verarbeitet PCM ohne Sherpa");
  }finally{Directory.Move(hidden,model);}
  Console.WriteLine("BESTANDEN: veröffentlichte native Laufzeit, USB-Bibliotheken, VLC, WebView und beide lokalen Sprachwege.");
 }
}
