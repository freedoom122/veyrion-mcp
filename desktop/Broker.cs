using System;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Diagnostics;
using System.Collections.Generic;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Veyrion {
 sealed class Broker:IDisposable {
  internal static readonly string Name="Veyrion.Desktop.4."+WindowsIdentity.GetCurrent().User.Value+"."+Process.GetCurrentProcess().SessionId;
  static readonly UTF8Encoding Utf=new UTF8Encoding(false);
  readonly object gate=new object();
  readonly Action<Dictionary<string,object>> deliver;
  Process node;
  NamedPipeServerStream pipe;
  StreamWriter input,output;
  volatile bool stopping;
  public volatile bool Attached;
  internal Broker(Action<Dictionary<string,object>> sink){deliver=sink;}
  internal static string Json(object value){return new JavaScriptSerializer().Serialize(value);}
  internal static ProcessStartInfo Runtime(string args){
   string dir=AppDomain.CurrentDomain.BaseDirectory;
   var info=new ProcessStartInfo(Path.Combine(dir,"node.exe"),args){
    UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=dir,
    RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,
    StandardOutputEncoding=Utf,StandardErrorEncoding=Utf};
   info.EnvironmentVariables.Remove("NODE_OPTIONS");
   info.EnvironmentVariables.Remove("NODE_PATH");
   info.EnvironmentVariables.Remove("CONTROL_PLANE_API_KEY");
   info.EnvironmentVariables.Remove("OPENAI_ADMIN_KEY");
   return info;
  }
  internal void Start(int route,string model,int width){
   var info=Runtime("Veyrion.mjs --desktop");
   info.EnvironmentVariables["VEYRION_LANES"]=width.ToString();
   info.EnvironmentVariables["VEYRION_LOCAL"]=route>0?"1":"0";
   if(route>0){
    info.EnvironmentVariables.Remove("OMNIROUTE_API_KEY");
    info.EnvironmentVariables["OMNIROUTE_BASE_URL"]=route==1?"http://127.0.0.1:11434":"http://127.0.0.1:1234";
   }
   if(!string.IsNullOrWhiteSpace(model))info.EnvironmentVariables["OMNIROUTE_MODEL"]=model;
   node=new Process{StartInfo=info,EnableRaisingEvents=true};
   node.Exited+=delegate{if(!stopping)Emit("offline");};
   node.ErrorDataReceived+=delegate(object s,DataReceivedEventArgs e){
    if(e.Data==null||!e.Data.StartsWith("{")||stopping)return;
    try{deliver(new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(e.Data));}catch(Exception){}
   };
   node.OutputDataReceived+=delegate(object s,DataReceivedEventArgs e){
    if(e.Data==null||stopping)return;
    try{var writer=output;if(writer!=null)writer.WriteLine(e.Data);}catch(IOException){}catch(ObjectDisposedException){}
   };
   node.Start();input=new StreamWriter(node.StandardInput.BaseStream,Utf){AutoFlush=true};
   node.BeginErrorReadLine();node.BeginOutputReadLine();
   var th=new Thread(Listen){IsBackground=true,Name="Veyrion local MCP"};th.Start();
  }
  void Emit(string kind){if(!stopping)deliver(new Dictionary<string,object>{{"type",kind}});}
  static NamedPipeServerStream CreatePipe(){
   var sec=new PipeSecurity();
   sec.SetAccessRuleProtection(true,false);
   sec.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid,null),PipeAccessRights.FullControl,AccessControlType.Deny));
   sec.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User,PipeAccessRights.FullControl,AccessControlType.Allow));
   return new NamedPipeServerStream(Name,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,65536,65536,sec);
  }
  void Listen(){
   try{
    using(var channel=CreatePipe()){
     pipe=channel;
     if(stopping)return;
     Emit("listening");channel.WaitForConnection();
     if(stopping)return;
     Attached=true;output=new StreamWriter(channel,Utf,16384,true){AutoFlush=true};Emit("attached");
     using(var reader=new StreamReader(channel,Utf,false,16384,true)){
      while(!stopping){
       var line=reader.ReadLine();if(line==null||line.Length>131072)break;
       // The control channel uses @. A client can only forward JSON objects.
       if(!line.TrimStart().StartsWith("{",StringComparison.Ordinal))break;
       Send(line);
      }
     }
    }
   }catch(Exception){if(!stopping&&!Attached){Emit("pipeError");return;}}
   finally{pipe=null;output=null;}
   if(!stopping){Attached=false;Emit("detached");}
  }
  void Send(string line){lock(gate){if(!stopping&&input!=null)input.WriteLine(line);}}
  internal void Control(object msg){try{Send("@"+Json(msg));}catch(IOException){}catch(ObjectDisposedException){}}
  internal void Op(string op){Control(new{op=op});}
  public void Dispose(){
   if(stopping)return;
   stopping=true;
   try{if(pipe!=null)pipe.Dispose();}catch(Exception){}
   try{
    if(node!=null&&!node.HasExited){
     lock(gate){if(input!=null)input.Close();}
     if(!node.WaitForExit(1600))node.Kill();
    }
   }catch(Exception){try{node.Kill();}catch(Exception){}}
   if(node!=null)node.Dispose();
  }
  internal static int Relay(bool allowStart){
   try{
    using(var c=new NamedPipeClientStream(".",Name,PipeDirection.InOut,PipeOptions.Asynchronous,TokenImpersonationLevel.Identification)){
     try{c.Connect(500);}catch(TimeoutException){
      if(!allowStart)return 1;
      bool created;using(var m=new Mutex(false,@"Local\"+Name,out created)){if(created)Product.Open(System.Windows.Forms.Application.ExecutablePath);}
      c.Connect(7000);
     }
     var source=Console.OpenStandardInput();var dest=Console.OpenStandardOutput();
     var fromClient=Task.Run(async delegate{await source.CopyToAsync(c);});
     var fromHost=Task.Run(async delegate{
      byte[] data=new byte[32768];int n;
      while((n=await c.ReadAsync(data,0,data.Length))>0){await dest.WriteAsync(data,0,n);await dest.FlushAsync();}
     });
     Task.WaitAny(fromClient,fromHost);
    }
    return 0;
   }catch(Exception){return 1;}
  }
 }
}
