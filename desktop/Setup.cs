using System;
using System.IO;
using System.IO.Compression;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace Veyrion {
 sealed class Setup:Surface {
  CheckBox shortcut;Button action;Label status;Panel fill;bool busy,done;
  public Setup():base("Install Veyrion Desktop",740,446){
   var side=Ink.P(this,0,0,244,446,Ink.Rail);
   side.Paint+=delegate(object s,PaintEventArgs e){float k=side.Width/244f;e.Graphics.ScaleTransform(k,k);Ink.Wave(e.Graphics,0,114,244,225,34);Ink.Logo(e.Graphics,24,27,34);};
   Ink.L(side,"Veyrion",67,21,160,44,22,true);
   Ink.L(side,"DESKTOP   /   4.1",25,371,190,20,12,true,Ink.Mint);
   Ink.L(side,"Windows  ·  x64",25,392,190,22,13,false,Ink.Dim);
   Ink.L(this,"Veyrion Desktop",279,26,430,51,31,true);
   Ink.L(this,"Connect your AI tools to this PC. Choose what to share and review requests before they run.",280,80,415,56,15,false,Ink.Dim);
   Ink.L(this,"INSTALL FOR THIS ACCOUNT",280,161,415,20,12,true,Ink.Mint);
   Ink.L(this,Product.Root,280,185,414,47,14);
   shortcut=new CheckBox{Bounds=new Rectangle(280,244,420,32),Checked=true,Text="Create a desktop shortcut",ForeColor=Ink.Snow};Controls.Add(shortcut);
   status=Ink.L(this,"Includes Node.js and the OpenAI tunnel client.",280,293,420,42,13,false,Ink.Dim);
   var line=Ink.P(this,280,346,425,3,Ink.Stroke);
   fill=Ink.P(line,0,0,0,3,Ink.Mint);
   Ink.B(this,"Close",280,372,104,43,Close);
   action=Ink.B(this,File.Exists(Product.Executable)?"Update Veyrion":"Install Veyrion",508,372,197,43,Start,true);
   FormClosing+=delegate(object s,FormClosingEventArgs e){e.Cancel=busy;};
  }
  async void Start(){
   if(done){try{Product.Open(Product.Executable);Close();}catch(Exception ex){status.Text=ex.Message;}return;}
   busy=true;action.Enabled=false;shortcut.Enabled=false;
   try{
    if(Process.GetProcessesByName("Veyrion").Length!=0)throw new IOException("Close Veyrion Desktop before installing.");
    status.Text="Installing the desktop app and local runtime…";
    fill.Width=fill.Parent.Width/5;
    await Task.Run(()=>Install(Product.Root));
    fill.Width=fill.Parent.Width*4/5;
    CreateShortcut(Environment.SpecialFolder.Programs);
    if(shortcut.Checked)CreateShortcut(Environment.SpecialFolder.DesktopDirectory);
    using(var k=Registry.CurrentUser.CreateSubKey(Product.RegistryKey)){
     k.SetValue("DisplayName","Veyrion Desktop");k.SetValue("DisplayVersion",Product.Version);k.SetValue("Publisher","Veyrion Studios");
     k.SetValue("DisplayIcon",Product.Executable);k.SetValue("InstallLocation",Product.Root);
     k.SetValue("UninstallString",Product.Quote(Product.Executable)+" --remove");
    }
    fill.Width=fill.Parent.Width;status.Text="Installed. Open the app to set up your first connection.";
    status.ForeColor=Ink.Mint;action.Text="Open Veyrion";done=true;
   }catch(Exception e){status.ForeColor=Ink.Rose;status.Text=e.Message;shortcut.Enabled=true;}
   finally{action.Enabled=true;busy=false;}
  }
  static void CreateShortcut(Environment.SpecialFolder f){
   dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
   dynamic link=shell.CreateShortcut(Product.Link(f));
   link.TargetPath=Product.Executable;link.WorkingDirectory=Product.Root;link.IconLocation=Product.Executable+",0";link.Save();
  }
  static void Install(string root){
   Product.CheckRoot();
   string staging=root+".stage-"+Guid.NewGuid().ToString("N");
   Directory.CreateDirectory(staging);
   try{
    using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("payload"))
    using(var zip=new ZipArchive(input,ZipArchiveMode.Read)){
     foreach(string f in Product.Files){
      var entry=zip.GetEntry(f);if(entry==null||entry.Length==0)throw new IOException("Missing package file: "+f);
      using(var src=entry.Open())using(var dst=File.Create(Path.Combine(staging,f)))src.CopyTo(dst);
     }
    }
    var info=new ProcessStartInfo(Path.Combine(staging,"node.exe"),"--check Veyrion.mjs"){WorkingDirectory=staging,UseShellExecute=false,CreateNoWindow=true};
    using(var p=Process.Start(info)){
     if(!p.WaitForExit(20000)){p.Kill();throw new IOException("Runtime check timed out.");}
     if(p.ExitCode!=0)throw new IOException("Runtime check failed.");
    }
    Directory.CreateDirectory(root);
    var moved=new System.Collections.Generic.List<string>();
    try{
     foreach(string name in Product.Files){
      string target=Path.Combine(root,name),src=Path.Combine(staging,name);
      if(File.Exists(target)){
       if((File.GetAttributes(target)&FileAttributes.ReparsePoint)!=0)throw new IOException("Unexpected file link: "+name);
       File.Replace(src,target,src+".old");
      }else File.Move(src,target);
      moved.Add(name);
     }
    }catch{
     moved.Reverse();
     foreach(string name in moved){
      string target=Path.Combine(root,name),backup=Path.Combine(staging,name+".old");
      if(File.Exists(backup))File.Replace(backup,target,null);else File.Delete(target);
     }
     throw;
    }
   }finally{Directory.Delete(staging,true);}
  }
  [STAThread] static int Main(string[] args){
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   if(!Environment.Is64BitOperatingSystem)return 2;
   if(args.Length==1&&args[0]=="--verify"){
    var tmp=Path.Combine(Path.GetTempPath(),"Veyrion Desktop check "+Guid.NewGuid().ToString("N"));
    try{
     using(var setup=new Setup())using(var bmp=new Bitmap(setup.Width,setup.Height))setup.DrawToBitmap(bmp,setup.ClientRectangle);
     Install(tmp);Install(tmp);
     using(var p=Process.Start(new ProcessStartInfo(Path.Combine(tmp,"Veyrion.exe"),"--verify"){UseShellExecute=false,WorkingDirectory=tmp})){
      if(!p.WaitForExit(45000)){p.Kill();return 5;}
      string error=Path.Combine(tmp,"desktop-check.txt");
      if(File.Exists(error))File.Copy(error,"setup-check.txt",true);
      return p.ExitCode;
     }
    }catch(Exception e){File.WriteAllText("setup-check.txt",e.ToString());return 1;}
    finally{if(Directory.Exists(tmp))Directory.Delete(tmp,true);}
   }
   Application.Run(new Setup());return 0;
  }
 }
}
