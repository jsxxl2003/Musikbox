using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Musikbox;
class Check {
 [DllImport("dnssd.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 static extern int DNSServiceRegister(out IntPtr s,uint flags,uint i,string name,string type,string domain,string host,ushort port,ushort len,IntPtr txt,IntPtr callback,IntPtr context);
 [DllImport("dnssd.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 static extern void DNSServiceRefDeallocate(IntPtr s);
 static async Task Main(){
  var key=RandomNumberGenerator.GetBytes(32);
  using var server=new TcpListener(IPAddress.Any,0);
  server.Start();
  int port=((IPEndPoint)server.LocalEndpoint).Port;
  int err=DNSServiceRegister(out var service,0,0,WishReceiver.Name(key),"_hmwish._tcp","local.",null,(ushort)IPAddress.HostToNetworkOrder((short)port),0,0,0,0);
  if(err!=0)throw new Exception("Register "+err);
  await Task.Delay(1800);
  var ep=WishReceiver.Find(key);
  DNSServiceRefDeallocate(service);
  Console.WriteLine("Bonjour "+(ep?.Port==port));
  var saved=new WishList{tracks={new Wish{artist="Artist",title="Song",note="keep"}}};
  using var timer=new CancellationTokenSource(10000);
  var ct=timer.Token;
  for(int round=0;round<3;round++){
   using var pc=new TcpClient();
   await pc.ConnectAsync(ep??new IPEndPoint(IPAddress.Loopback,port),ct);
   using var phone=await server.AcceptTcpClientAsync(ct);
   var rx=WishReceiver.Transfer(pc.GetStream(),key,w=>saved=saved.Merge(w.tracks),ct);
   var stream=phone.GetStream();
   byte[] challenge=RandomNumberGenerator.GetBytes(32),proof=new byte[32];
   await stream.WriteAsync(challenge,ct);
   await stream.ReadExactlyAsync(proof,ct);
   if(!proof.SequenceEqual(HMACSHA256.HashData(key,"PC"u8.ToArray().Concat(challenge).ToArray())))throw new Exception();
   byte[] plain="""{"format":"mw.wishes.v1","tracks":[{"artist":"Artist","title":"Song"},{"artist":"B","title":"Test"}]}"""u8.ToArray();
   byte[] data=RandomNumberGenerator.GetBytes(plain.Length+28);
   using(var aes=new AesGcm(key,16))aes.Encrypt(data.AsSpan(0,12),plain,data.AsSpan(12,plain.Length),data.AsSpan(data.Length-16),challenge);
   if(round==0)data[12]^=1;
   await stream.WriteAsync(BitConverter.GetBytes(IPAddress.HostToNetworkOrder(data.Length)),ct);
   await stream.WriteAsync(data,ct);
   if(round==0){try{await rx;throw new Exception();}catch(CryptographicException){if(saved.tracks.Count!=1)throw;}continue;}
   await rx;
   await stream.ReadExactlyAsync(proof,ct);
   if(!proof.SequenceEqual(HMACSHA256.HashData(key,"OK"u8.ToArray().Concat(challenge).Concat(data).ToArray()))||saved.tracks.Count!=2||saved.tracks[0].note!="keep")throw new Exception();
  }
  Console.WriteLine("Transfer, tampering, acknowledgement, duplicates, notes OK");
  if(ep?.Port!=port)throw new Exception("Bonjour");
 }
}
