using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Linq;
using System.Threading;
using System.Diagnostics;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace Veyrion {
 static class Program {
  static int Verify(){
   try{
    using(var window=new Home())using(var dial=new Review("test","MCP client","read","Demo only")){
     using(var render=new System.Drawing.Bitmap(window.Width,window.Height))window.DrawToBitmap(render,window.ClientRectangle);
     if(window.ClientSize.Width<700||dial.ClientSize.Width<500)throw new IOException("Unexpected UI dimensions");
    }
    using(var ready=new ManualResetEvent(false))
    using(var reviewed=new ManualResetEvent(false)){
     string id="",requested="";
     using(var b=new Broker(m=>{
      if(m["type"].ToString()=="listening")ready.Set();
      if(m["type"].ToString()=="review"){id=m["id"].ToString();requested=m["name"].ToString();reviewed.Set();}
     })){
      b.Start(0,"auto",2);
      if(!ready.WaitOne(8000))throw new TimeoutException("Local pipe was not created");
      var info=Broker.Runtime("--mcp");info.FileName=Application.ExecutablePath;
      using(var p=Process.Start(info)){
       try{
        var writer=new StreamWriter(p.StandardInput.BaseStream,new UTF8Encoding(false)){AutoFlush=true};
        writer.WriteLine(Broker.Json(new{jsonrpc="2.0",id=1,method="tools/list"}));
        var read=p.StandardOutput.ReadLineAsync();
        if(!read.Wait(10000)||read.Result==null||!read.Result.Contains("read_many"))throw new IOException("No MCP discovery response from Windows app");
        writer.WriteLine(Broker.Json(new{jsonrpc="2.0",id=2,method="tools/call",@params=new{name="read",arguments=new{path=Path.Combine(Application.StartupPath,"README.md")}}}));
        if(!reviewed.WaitOne(8000))throw new IOException("Missing review request");
        b.Control(new{op="decision",id=id,allow=false});
        read=p.StandardOutput.ReadLineAsync();
        if(!read.Wait(8000)||read.Result==null||!read.Result.Contains("Denied"))throw new IOException("Missing denial");
        reviewed.Reset();
        string fixture=Path.Combine(Path.GetTempPath(),"Veyrion check "+Guid.NewGuid().ToString("N")+".txt");
        File.WriteAllText(fixture,"Veyrion Desktop approval fixture",new UTF8Encoding(false));
        try{
        writer.WriteLine(Broker.Json(new{jsonrpc="2.0",id=4,method="tools/call",@params=new{name="read_many",arguments=new{paths=new[]{fixture}}}}));
        if(!reviewed.WaitOne(8000)||requested!="read_many")throw new IOException("Missing batch review");
        b.Control(new{op="decision",id=id,allow=true});
        read=p.StandardOutput.ReadLineAsync();
        if(!read.Wait(5000)||read.Result==null||!read.Result.Contains("Veyrion Desktop approval fixture"))throw new IOException("Batch approval did not deliver the fixture");
        }finally{File.Delete(fixture);}
        b.Op("lock");
        writer.WriteLine(Broker.Json(new{jsonrpc="2.0",id=3,method="tools/call",@params=new{name="live_status"}}));
        read=p.StandardOutput.ReadLineAsync();
        if(!read.Wait(5000)||read.Result==null||!read.Result.Contains("true"))throw new IOException("Lock did not propagate");
       }finally{if(!p.HasExited){p.StandardInput.Close();if(!p.WaitForExit(1500))p.Kill();}}
      }
     }
    }
    using(var dlg=new LinkDialog(new Pairing(),true))
    using(var form=new Provision())
    using(var bitmap=new System.Drawing.Bitmap(dlg.Width,dlg.Height)){
     dlg.DrawToBitmap(bitmap,dlg.ClientRectangle);
     form.DrawToBitmap(bitmap,form.ClientRectangle);
    }
    Tunnel.Verify();
    return 0;
   }catch(Exception e){File.WriteAllText("desktop-check.txt",e.ToString());return 2;}
  }
  static int Remove(){
   if(MessageBox.Show("Remove Veyrion Desktop and its shortcuts? The saved tunnel key will be removed. Preferences and logs will be kept.","Remove Veyrion",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return 0;
   Product.CheckRoot();
   string temp=Path.Combine(Path.GetTempPath(),"Veyrion-remove-"+Guid.NewGuid().ToString("N")+".exe");
   File.Copy(Application.ExecutablePath,temp);
   Process.Start(new ProcessStartInfo(temp,"--finish-remove"){UseShellExecute=true,WorkingDirectory=Path.GetTempPath()});
   return 0;
  }
  static int FinishRemove(){
   if(!Path.GetFileName(Application.ExecutablePath).StartsWith("Veyrion-remove-")||Path.GetDirectoryName(Application.ExecutablePath)!=Path.GetFullPath(Path.GetTempPath()).TrimEnd('\\'))return 1;
   Product.CheckRoot();
   for(int i=0;i<30&&File.Exists(Product.Executable);i++){
    try{File.Delete(Product.Executable);}catch(IOException){Thread.Sleep(120);}catch(UnauthorizedAccessException){Thread.Sleep(120);}
   }
   if(File.Exists(Product.Executable))throw new IOException("Close Veyrion before uninstalling.");
   foreach(var f in Product.Files)File.Delete(Path.Combine(Product.Root,f));
   foreach(var f in new[]{Environment.SpecialFolder.Programs,Environment.SpecialFolder.DesktopDirectory})File.Delete(Product.Link(f));
   if(File.Exists(Pairing.FileName))File.Delete(Pairing.FileName);
   Registry.CurrentUser.DeleteSubKeyTree(Product.RegistryKey,false);
   if(Directory.Exists(Product.Root)&&!Directory.EnumerateFileSystemEntries(Product.Root).Any())Directory.Delete(Product.Root);
   MessageBox.Show("Veyrion Desktop has been removed.","Veyrion");
   return 0;
  }
  [STAThread] static int Main(string[] args){
   string mode=args.Length==1?args[0]:"";
   if(mode=="--mcp-tunnel"||mode=="--mcp"){
    Environment.SetEnvironmentVariable("CONTROL_PLANE_API_KEY",null);
    Environment.SetEnvironmentVariable("OPENAI_ADMIN_KEY",null);
    return Broker.Relay(mode=="--mcp");
   }
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   if(mode=="--verify")return Verify();
   try{
    if(mode=="--finish-remove")Thread.Sleep(750);
    bool created;
    using(var guard=new Mutex(true,@"Local\"+Broker.Name,out created)){
     if(!created){MessageBox.Show("Veyrion Desktop is already open. Close it before uninstalling.","Veyrion");return 1;}
     if(mode=="--remove")return Remove();
     if(mode=="--finish-remove")return FinishRemove();
     Application.Run(new Home());
    }
    return 0;
   }catch(Exception e){MessageBox.Show(e.Message,"Veyrion Desktop",MessageBoxButtons.OK,MessageBoxIcon.Error);return 1;}
  }
 }
}
