using System;
using System.IO;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;

namespace Veyrion {
 sealed class Pairing {
  public string Id {get;set;}
  public string Key {get;set;}
  public bool Paired {get;set;}
  public static bool ValidId(string id){return Regex.IsMatch(id??"",@"\Atunnel_(?:[a-z0-9]{4}_)?[a-z0-9]{32}\z");}
  public static bool ValidKey(string key){return !string.IsNullOrEmpty(key)&&key.Length>=12&&key.Length<=1024&&!Regex.IsMatch(key,@"\s")&&!key.StartsWith("sk-admin-",StringComparison.OrdinalIgnoreCase);}
  public bool Complete {get{return ValidId(Id)&&ValidKey(Key);}}
  static readonly byte[] Entropy=Encoding.UTF8.GetBytes("Veyrion Desktop / OpenAI tunnel v1");
  internal static readonly string FileName=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Veyrion","chatgpt.bin");
  internal static Pairing Load(string file){
   var bytes=ProtectedData.Unprotect(File.ReadAllBytes(file),Entropy,DataProtectionScope.CurrentUser);
   try{return new JavaScriptSerializer().Deserialize<Pairing>(Encoding.UTF8.GetString(bytes));}
   finally{Array.Clear(bytes,0,bytes.Length);}
  }
  internal void Save(string file){
   Directory.CreateDirectory(Path.GetDirectoryName(file));
   var bytes=Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(new{Id=Id,Key=Key,Paired=Paired}));
   var tmp=file+"."+Guid.NewGuid().ToString("N");
   try{
    File.WriteAllBytes(tmp,ProtectedData.Protect(bytes,Entropy,DataProtectionScope.CurrentUser));
    if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
   }finally{Array.Clear(bytes,0,bytes.Length);if(File.Exists(tmp))File.Delete(tmp);}
  }
 }
 // The launcher alone owns the tunnel. It never uses a shell, inherited proxy,
 // custom profile, or caller-provided endpoint for real credentials.
 sealed class Tunnel:IDisposable {
  internal const string Plugins="https://chatgpt.com/plugins";
  internal const string Settings="https://platform.openai.com/settings/organization/tunnels";
  internal const string Keys="https://platform.openai.com/settings/organization/api-keys";
  const string Api="https://api.openai.com";
  const string FixtureId="tunnel_0123456789abcdef0123456789abcdef";
  const string MockKey="mock-runtime-only-123456";
  Process process;
  string healthFile;
  IntPtr group;
  internal bool Running {get{return process!=null&&!process.HasExited;}}
  [StructLayout(LayoutKind.Sequential)]struct Limits {
   public long ProcessTime,JobTime;
   public uint Flags;
   public UIntPtr MinWS,MaxWS;
   public uint Processes;
   public UIntPtr Affinity;
   public uint Priority,Scheduling;
   public ulong Read,Write,Other,ReadBytes,WriteBytes,OtherBytes;
   public UIntPtr ProcessMemory,JobMemory,PeakProcess,PeakJob;
  }
  [DllImport("kernel32.dll")]static extern IntPtr CreateJobObject(IntPtr attrs,string name);
  [DllImport("kernel32.dll")]static extern bool SetInformationJobObject(IntPtr job,int type,ref Limits info,uint size);
  [DllImport("kernel32.dll")]static extern bool AssignProcessToJobObject(IntPtr job,IntPtr process);
  [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
  static ProcessStartInfo Command(string args){
   var dir=Application.StartupPath;
   var info=new ProcessStartInfo(Path.Combine(dir,"tunnel-client.exe"),args){
    UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=dir,
    RedirectStandardError=true,RedirectStandardOutput=true
   };
   var env=info.EnvironmentVariables;env.Clear();
   foreach(string k in new[]{"SystemRoot","WINDIR","TEMP","TMP","LOCALAPPDATA","APPDATA","USERPROFILE","ProgramData","SystemDrive","USERNAME"}){
    string v=Environment.GetEnvironmentVariable(k);if(!string.IsNullOrEmpty(v))env[k]=v;
   }
   env["PATH"]=Environment.SystemDirectory;
   env["CONTROL_PLANE_BASE_URL"]=Api;
   return info;
  }
  internal static Task<string> Create(string workspace,string org,string admin){
   return Provision(workspace,org,admin,0);
  }
  static async Task<string> Provision(string workspace,string org,string admin,int port){
   if(!Regex.IsMatch(workspace??"",@"\A[A-Za-z0-9][A-Za-z0-9_-]{2,100}\z")||
      (org!=""&&!Regex.IsMatch(org,@"\A[A-Za-z0-9][A-Za-z0-9_-]{2,100}\z")))
    throw new ArgumentException("Enter a workspace ID and an optional organization ID.");
   if(string.IsNullOrWhiteSpace(admin))throw new ArgumentException("Automatic creation requires Platform tunnel management access.");
   var info=Command("admin --json tunnels create --name Veyrion --description \"Private Veyrion Desktop connection\" --workspace-id "+workspace+(org==""?"":" --organization-id "+org));
   if(port>0){
    if(admin!="mock-admin-only")throw new InvalidOperationException();
    info.EnvironmentVariables["CONTROL_PLANE_BASE_URL"]="http://127.0.0.1:"+port;
   }
   info.EnvironmentVariables["OPENAI_ADMIN_KEY"]=admin;
   using(var p=Process.Start(info)){
    info.EnvironmentVariables.Remove("OPENAI_ADMIN_KEY");
    var output=p.StandardOutput.ReadToEndAsync();p.BeginErrorReadLine();
    if(!await Task.Run(()=>p.WaitForExit(38000))){try{p.Kill();}catch{}throw new TimeoutException("Check Platform for Veyrion before trying again. Creation timed out.");}
    string id="";
    try{var data=Parse(await output);id=Get(data,"id");}catch{}
    if(p.ExitCode!=0||!Pairing.ValidId(id))throw new InvalidOperationException("Creation unconfirmed. Check Platform for Veyrion before retrying. Verify your workspace and management permissions.");
    return id;
   }
  }
  internal void Start(Pairing pair){Launch(pair,0);}
  void Launch(Pairing pair,int fixturePort){
   if(!pair.Complete||process!=null)throw new InvalidOperationException("Check the tunnel ID and runtime key.");
   var info=Command("run");
   var env=info.EnvironmentVariables;
   if(fixturePort!=0){
    if(pair.Key!=MockKey||pair.Id!=FixtureId)throw new InvalidOperationException();
    env["CONTROL_PLANE_BASE_URL"]="http://127.0.0.1:"+fixturePort;
   }
   healthFile=Path.Combine(Path.GetTempPath(),"veyrion-health-"+Guid.NewGuid().ToString("N")+".url");
   env["CONTROL_PLANE_API_KEY"]=pair.Key;
   env["CONTROL_PLANE_TUNNEL_ID"]=pair.Id;
   env["CONTROL_PLANE_POLL_CHANNELS"]="main";
   env["MCP_COMMAND"]=Product.Quote(Application.ExecutablePath.Replace('\\','/'))+" --mcp-tunnel";
   env["MCP_STDIO_FAILURE_POLICY"]="exit";
   env["HEALTH_LISTEN_ADDR"]="127.0.0.1:0";
   env["HEALTH_URL_FILE"]=healthFile;
   group=CreateJobObject(IntPtr.Zero,null);
   var limits=new Limits{Flags=0x2000};
   try{
    if(group==IntPtr.Zero||!SetInformationJobObject(group,9,ref limits,(uint)Marshal.SizeOf(typeof(Limits))))throw new IOException("Windows cannot supervise this tunnel.");
    process=Process.Start(info);env.Remove("CONTROL_PLANE_API_KEY");
    if(!AssignProcessToJobObject(group,process.Handle))throw new IOException("Windows cannot bind the tunnel to this session.");
    process.BeginOutputReadLine();process.BeginErrorReadLine();
   }catch{Dispose();throw;}
  }
  static Dictionary<string,object> Parse(string text){return new JavaScriptSerializer{MaxJsonLength=131072}.Deserialize<Dictionary<string,object>>(text);}
  static string Get(Dictionary<string,object> d,string name){
   object v;return d!=null&&d.TryGetValue(name,out v)&&v!=null?v.ToString():"";
  }
  internal static string Inspect(string json){
   var s=Parse(json);
   if(!String.Equals(Get(s,"ready"),"true",StringComparison.OrdinalIgnoreCase))return "Starting";
   var components=(Dictionary<string,object>)s["components"];
   var cp=(Dictionary<string,object>)components["control-plane"];
   if(!cp.ContainsKey("details"))return "Waiting";
   var d=(Dictionary<string,object>)cp["details"];
   var status=Get(d,"http_status");
   if(status=="401"||status=="403")return "Access denied";
   if(status=="404")return "Tunnel missing";
   if(Get(d,"consecutive_failures")!="0"&&Get(d,"consecutive_failures")!="")return "Retrying";
   return Get(d,"last_success")==""?"Waiting":"Ready";
  }
  internal string Health(){
   try{
    var location=File.ReadAllText(healthFile).Trim().TrimEnd('/');
    if(!Regex.IsMatch(location,@"\Ahttp://127\.0\.0\.1:[0-9]{1,5}\z"))return "Starting";
    var req=(HttpWebRequest)WebRequest.Create(location+"/health?details=true");
    req.Proxy=null;req.AllowAutoRedirect=false;req.Timeout=1500;req.ReadWriteTimeout=1500;
    using(var r=(HttpWebResponse)req.GetResponse())using(var rd=new StreamReader(r.GetResponseStream()))return Inspect(rd.ReadToEnd());
   }catch{return "Starting";}
  }
  public void Dispose(){
   if(group!=IntPtr.Zero){CloseHandle(group);group=IntPtr.Zero;}
   if(process!=null){
    try{if(!process.WaitForExit(1200))process.Kill();}catch{}
    process.Dispose();process=null;
   }
   try{if(healthFile!=null)File.Delete(healthFile);}catch{}
  }
  // Offline integration check. Only dummy credentials can reach the fixture.
  static string Envelope(int index){
   object msg;
   if(index==1)msg=new{jsonrpc="2.0",id=1,method="initialize",@params=new{protocolVersion="2025-11-25",capabilities=new{},clientInfo=new{name="VeyrionTest",version="1"}}};
   else if(index==2)msg=new{jsonrpc="2.0",method="notifications/initialized",@params=new{}};
   else msg=new{jsonrpc="2.0",id=3,method="tools/list",@params=new{}};
   var request=new{request_id="req_"+index,shard_token="fixture",command_type="jsonrpc",channel="main",created_at=DateTime.UtcNow.ToString("o"),response_timeout="10s",jsonrpc=msg};
   return Broker.Json(new{commands=new[]{request}});
  }
  internal static void Verify(){
   var pair=new Pairing{Id=FixtureId,Key=MockKey};
   var tmp=Path.Combine(Application.StartupPath,"test-pairing.bin");
   try{
    pair.Save(tmp);
    if(Encoding.UTF8.GetString(File.ReadAllBytes(tmp)).Contains(MockKey)||Pairing.Load(tmp).Key!=MockKey)throw new IOException("Credential storage test failed");
   }finally{File.Delete(tmp);}
   var listener=new TcpListener(IPAddress.Loopback,0);listener.Start();
   int polls=0,delivered=0,posts=0;
   var serve=Task.Run(async delegate{
    try{
     while(true){
      using(var client=await listener.AcceptTcpClientAsync())
      using(var stream=client.GetStream())
      using(var reader=new StreamReader(stream,Encoding.ASCII)){
       string first=await reader.ReadLineAsync(),line;bool auth=false,management=false;
       int length=0;
       while(!String.IsNullOrEmpty(line=await reader.ReadLineAsync())){
        if(line.IndexOf(MockKey,StringComparison.Ordinal)>=0)auth=true;
        if(line.Contains("mock-admin-only"))management=true;
        if(line.StartsWith("Content-Length:",StringComparison.OrdinalIgnoreCase))length=int.Parse(line.Substring(15).Trim());
       }
       if(length>1048576||first==null)continue;
       var content=new char[length];
       if(length>0)await reader.ReadBlockAsync(content,0,length);
       string body=new string(content),reply="";
       if(first.StartsWith("POST /v1/tunnels ")&&management&&body.Contains("ws_fixture"))reply=Broker.Json(new{id=FixtureId,name="Veyrion",description="Test",workspace_ids=new[]{"ws_fixture"}});
       else if(first.Contains(FixtureId+"/poll")&&auth){
        int n=Interlocked.Increment(ref polls);
        await Task.Delay(240);
        if(n==1||n==4||n==7)reply=Envelope(n==1?1:n==4?2:3);
       }else if(first.Contains(FixtureId+"/response")&&auth){
        Interlocked.Increment(ref posts);
        if(body.Contains("read_many")&&body.Contains("live_open"))Interlocked.Exchange(ref delivered,1);
        reply="{}";
       }
       string headers=reply.Length==0?"204 No Content":"200 OK\r\nContent-Type: application/json";
       var data=Encoding.ASCII.GetBytes("HTTP/1.1 "+headers+"\r\nContent-Length: "+reply.Length+"\r\nConnection: close\r\n\r\n"+reply);
       await stream.WriteAsync(data,0,data.Length);
      }
     }
    }catch{}
   });
   try{
    int port=((IPEndPoint)listener.LocalEndpoint).Port;
    if(Task.Run(()=>Provision("ws_fixture","","mock-admin-only",port)).GetAwaiter().GetResult()!=FixtureId)throw new IOException("Tunnel creation failed");
    using(var listening=new ManualResetEvent(false))
    using(var broker=new Broker(m=>{if(m["type"].ToString()=="listening")listening.Set();}))
    using(var runner=new Tunnel()){
     broker.Start(0,"auto",1);
     if(!listening.WaitOne(4000))throw new IOException("No local MCP listener");
     runner.Launch(pair,((IPEndPoint)listener.LocalEndpoint).Port);
     string state="Starting";
     for(int i=0;i<60;i++){
      Thread.Sleep(210);
      if(!runner.Running)throw new IOException("Tunnel client ended early with code "+runner.process.ExitCode);
      state=runner.Health();
      if(broker.Attached&&delivered==1&&state=="Ready")return;
     }
     throw new IOException("Offline tunnel check. Bridge="+broker.Attached+", polls="+polls+", replies="+posts+", health="+state);
    }
   }finally{listener.Stop();serve.Wait(1200);}
  }
 }
}
