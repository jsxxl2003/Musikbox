using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Musikbox;
public static class WishReceiver {
 delegate void Reply(IntPtr service,uint flags,uint index,int error,IntPtr name,IntPtr host,ushort port,ushort len,IntPtr txt,IntPtr context);
 delegate void Answer(IntPtr service,uint flags,uint index,int error,IntPtr name,ushort type,ushort cls,ushort len,IntPtr data,uint ttl,IntPtr context);
 [DllImport("dnssd.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 static extern int DNSServiceResolve(out IntPtr service,uint flags,uint index,string name,string type,string domain,Reply callback,IntPtr context);
 [DllImport("dnssd.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 static extern int DNSServiceQueryRecord(out IntPtr service,uint flags,uint index,[MarshalAs(UnmanagedType.LPUTF8Str)]string host,ushort type,ushort cls,Answer callback,IntPtr context);
 [DllImport("dnssd.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 static extern int DNSServiceRefSockFD(IntPtr service);
 [DllImport("dnssd.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 static extern int DNSServiceProcessResult(IntPtr service);
 [DllImport("dnssd.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 static extern void DNSServiceRefDeallocate(IntPtr service);
 struct Poll { public IntPtr fd; public short events,revents; }
 [DllImport("ws2_32.dll")]
 static extern int WSAPoll(ref Poll poll,uint count,int timeout);
 static void Wait(IntPtr service,Delegate callback){
  try{
   var p=new Poll{fd=(IntPtr)DNSServiceRefSockFD(service),events=0x300};
   if(WSAPoll(ref p,1,2000)>0)DNSServiceProcessResult(service);
  }finally{DNSServiceRefDeallocate(service);GC.KeepAlive(callback);}
 }
 public static string Name(byte[] key)=>"MW-"+Convert.ToHexString(SHA256.HashData(key),0,8).ToLowerInvariant();
 public static IPEndPoint Find(byte[] key){
  string target=null;int port=0;uint iface=0;
  Reply reply=(s,f,i,e,n,h,p,l,t,c)=>{
   if(e!=0)return;
   target=Marshal.PtrToStringUTF8(h);port=(ushort)IPAddress.NetworkToHostOrder((short)p);iface=i;
  };
  if(DNSServiceResolve(out var service,0,0,Name(key),"_hmwish._tcp","local.",reply,0)!=0)return null;
  Wait(service,reply);
  if(target==null||!target.EndsWith(".local.",StringComparison.OrdinalIgnoreCase)||port==0)return null;
  IPEndPoint endpoint=null;
  Answer answer=(s,f,i,e,n,t,cl,l,d,ttl,c)=>{
   if(e!=0||l!=4||t!=1||d==IntPtr.Zero)return;
   byte[] b=new byte[4]; Marshal.Copy(d,b,0,4);
   if(b[0]==10||b[0]==192&&b[1]==168||b[0]==172&&b[1]>=16&&b[1]<=31||b[0]==169&&b[1]==254)
    endpoint=new IPEndPoint(new IPAddress(b),port);
  };
  if(DNSServiceQueryRecord(out service,0,iface,target,1,1,answer,0)==0)Wait(service,answer);
  return endpoint;
 }
 public static async Task Transfer(Stream stream,byte[] key,Action<WishList> save,CancellationToken ct){
  byte[] challenge=new byte[32],header=new byte[4];
  await stream.ReadExactlyAsync(challenge,ct);
  await stream.WriteAsync(HMACSHA256.HashData(key,(byte[])[.. "PC"u8,..challenge]),ct);
  await stream.ReadExactlyAsync(header,ct);
  int size=System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(header);
  if(size<29||size>16000028)throw new InvalidDataException();
  byte[] data=new byte[size],plain=new byte[size-28];
  await stream.ReadExactlyAsync(data,ct);
  using(var aes=new AesGcm(key,16))
   aes.Decrypt(data.AsSpan(0,12),data.AsSpan(12,plain.Length),data.AsSpan(size-16),plain,challenge);
  using var doc=JsonDocument.Parse(plain);
  if(doc.RootElement.GetProperty("format").GetString()!="mw.wishes.v1")throw new InvalidDataException();
  var list=doc.RootElement.GetProperty("tracks").Deserialize<System.Collections.Generic.List<Wish>>();
  if(list==null||list.Count is 0 or >20000||list.Any(w=>w==null||!w.Valid()||w.note!=null))throw new InvalidDataException();
  ct.ThrowIfCancellationRequested();
  save(new WishList{tracks=list});
  await stream.WriteAsync(HMACSHA256.HashData(key,(byte[])[.. "OK"u8,..challenge,..data]),ct);
 }
 public static void Start(Form owner,Action<WishList> save,Action<string> message){
  var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Musikbox-Werkstatt","HalloMikro.key");
  if(!File.Exists(path))return;
  byte[] key;
  try{key=ProtectedData.Unprotect(File.ReadAllBytes(path),null,DataProtectionScope.CurrentUser);}
  catch{message("Hallo Mikro · Kopplung nicht lesbar");return;}
  var timer=new System.Windows.Forms.Timer{Interval=4000};
  owner.FormClosed+=(s,e)=>timer.Dispose();
  timer.Tick+=async(s,e)=>{
   timer.Stop();
   try{
    var ep=await Task.Run(()=>Find(key));
    if(ep==null||owner.IsDisposed)return;
    using var timeout=new CancellationTokenSource(15000);
    using var client=new TcpClient();
    await client.ConnectAsync(ep,timeout.Token);
    await Transfer(client.GetStream(),key,w=>{if(owner.IsDisposed)throw new OperationCanceledException();save(w);},timeout.Token);
   }catch(DllNotFoundException){timer.Dispose();message("Hallo Mikro · Bonjour fehlt");return;}
   catch(Exception ex){if(!owner.IsDisposed)message("Hallo Mikro · Empfang wird wiederholt ("+ex.GetType().Name+")");}
   if(!owner.IsDisposed)timer.Start();
  };
  timer.Start();
 }
}
