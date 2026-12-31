using System;
using System.IO;
using System.IO.Pipes;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Diagnostics;
using System.Text;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace Veyrion {
 sealed class Review:Surface {
  public string Id;
  internal Review(string id,string client,string name,string details):base("Veyrion  /  Approval required",680,484){
   Id=id;TopMost=true;
   Ink.L(this,"Review "+name,24,16,625,40,25,true);
   Ink.L(this,"Reported client: "+client+"    /    Current Windows account",25,58,615,25,14,false,Ink.Mint);
   var body=new TextBox{ReadOnly=true,Multiline=true,WordWrap=true,ScrollBars=ScrollBars.Vertical,
    Bounds=new Rectangle(25,101,630,283),Font=new Font("Consolas",14,GraphicsUnit.Pixel),
    Text=details,BackColor=Ink.Box,ForeColor=Ink.Snow,BorderStyle=BorderStyle.FixedSingle};
   Controls.Add(body);
   Ink.L(this,"Expires after 90 seconds",25,410,274,42,13,false,Ink.Dim);
   var reject=Ink.B(this,"Deny",361,408,125,44,()=>{DialogResult=DialogResult.Cancel;Close();});
   Ink.B(this,"Allow once",500,408,155,44,()=>{DialogResult=DialogResult.OK;Close();},true);
   CancelButton=reject;Shown+=delegate{reject.Focus();};
  }
 }
 sealed partial class Home:Surface {
  [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr hwnd,int id,uint modifiers,uint key);
  [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr hwnd,int id);
  const int Hotkey=4401;
  readonly Panel[] pages=new Panel[3];readonly Button[] tabs=new Button[3];
  readonly Overlay overlay=new Overlay();
  readonly string settings=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Veyrion","preferences.json");
  Broker host;Review review;
  Label status,sub,client,share,last,memory,jobs,roles,probe,warning,hot;
  Button lockButton,panelButton,run,cancel,apply;
  ComboBox route,workers,mode;TextBox model,task,answer,config;
  bool locked,busy,frame,closing,online,sharing;string who="MCP client";
  string[] names=new string[0];bool local;
  internal Home():base("Veyrion Desktop",914,602){
   var rail=Ink.P(this,0,0,196,602,Ink.Rail);
   rail.Paint+=delegate(object s,PaintEventArgs e){float f=rail.Width/196f;Ink.Logo(e.Graphics,20*f,28*f,34*f);};
   Ink.L(rail,"Veyrion",61,20,131,49,22,true);
   Ink.L(rail,"WORKSPACE",22,109,160,20,11,true,Ink.Dim);
   string[] titles={"Overview","Swarm","Connections"};
   for(int i=0;i<3;i++){
    int j=i;tabs[i]=Ink.B(rail,"   "+titles[i],12,142+49*i,172,43,()=>SelectPage(j));
    tabs[i].TextAlign=ContentAlignment.MiddleLeft;
    pages[i]=Ink.P(this,196,0,718,602,Ink.Bg);
   }
   lockButton=Ink.B(rail,"Lock session",16,451,164,45,ToggleLock);lockButton.ForeColor=Ink.Rose;
   hot=Ink.L(rail,"Ctrl + Alt + F9",22,501,162,28,12,false,Ink.Dim);
   Ink.L(rail,"Desktop   /   "+Product.Version,22,555,161,23,12,false,Ink.Dim);
   Overview();Swarm();Connections();SelectPage(0);
   Shown+=delegate{
    if(!RegisterHotKey(Handle,Hotkey,0x4003,(uint)Keys.F9))hot.Text="Use the lock button";
    LoadPairing();Start();
   };
   FormClosing+=delegate{closing=true;StopTunnel("");UnregisterHotKey(Handle,Hotkey);if(review!=null)review.Close();overlay.Dispose();if(host!=null)host.Dispose();};
  }
  protected override void WndProc(ref Message m){
   if(m.Msg==0x312&&m.WParam.ToInt32()==Hotkey){LockNow();return;}
   base.WndProc(ref m);
  }
  void SelectPage(int selected){
   for(int i=0;i<3;i++){pages[i].Visible=i==selected;tabs[i].BackColor=i==selected?Ink.Box:Ink.Rail;tabs[i].ForeColor=i==selected?Ink.Mint:Ink.Dim;}
  }
  void Overview(){
   var p=pages[0];
   Ink.L(p,"Overview",32,21,440,48,29,true);
   memory=Ink.L(p,"",499,29,185,34,13,false,Ink.Dim);memory.TextAlign=ContentAlignment.MiddleRight;
   var hero=Ink.P(p,32,89,654,170,Color.FromArgb(19,36,35));
   hero.Paint+=delegate(object o,PaintEventArgs e){float k=hero.Width/654f;e.Graphics.ScaleTransform(k,k);Ink.Wave(e.Graphics,390,0,264,170,27);};
   Ink.L(hero,"LOCAL SESSION",24,20,349,25,12,true,Ink.Mint);
   status=Ink.L(hero,"Starting…",22,48,364,55,30,true);
   sub=Ink.L(hero,"Opening the local runtime.",24,106,354,44,14,false,Ink.Dim);
   var left=Ink.P(p,32,278,318,146,Ink.Box);
   var right=Ink.P(p,368,278,318,146,Ink.Box);
   Ink.L(left,"Screen sharing",17,10,285,30,17,true);
   share=Ink.L(left,"Off",18,43,284,29,14,false,Ink.Dim);
   panelButton=Ink.B(left,"Open Live panel",18,85,195,41,OpenLive,true);
   Ink.L(right,"MCP client",17,10,285,30,17,true);
   client=Ink.L(right,"Waiting for a connection",18,43,282,29,14,false,Ink.Dim);
   LinkControls(right);
   Ink.L(p,"LATEST ACTIVITY",33,452,295,23,12,true,Ink.Mint);
   last=Ink.L(p,"No requests yet",33,480,651,35,17);

  }
  TextBox Box(Panel p,int x,int y,int w,int h,bool multi=false){
   var b=new TextBox{Multiline=multi,Bounds=new Rectangle(x,y,w,h),ForeColor=Ink.Snow,BackColor=Ink.Box,Font=Ink.Face(15),BorderStyle=BorderStyle.FixedSingle,ScrollBars=multi?ScrollBars.Vertical:ScrollBars.None};
   p.Controls.Add(b);return b;
  }
  ComboBox Choice(Panel p,int x,int y,int w,string[] options){
   var q=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,Font=Ink.Face(15),Bounds=new Rectangle(x,y,w,34),BackColor=Ink.Box,ForeColor=Ink.Snow};
   q.Items.AddRange(options);q.SelectedIndex=0;p.Controls.Add(q);return q;
  }
  void Swarm(){
   var p=pages[1];
   Ink.L(p,"Swarm",32,19,420,48,29,true);
   warning=Ink.L(p,"",33,68,651,40,14,false,Ink.Dim);
   task=Box(p,33,117,651,100,true);task.MaxLength=8192;task.AccessibleName="Task for the team";
   mode=Choice(p,33,236,215,new[]{"Quick  /  3 roles","Full  /  6 roles"});
   cancel=Ink.B(p,"Cancel",396,229,105,41,()=>host.Op("cancel"));
   run=Ink.B(p,"Run Swarm",514,229,170,41,()=>{
    if(string.IsNullOrWhiteSpace(task.Text))return;
    answer.Clear();host.Control(new{op="run",task=task.Text,full=mode.SelectedIndex==1});
   },true);
   jobs=Ink.L(p,"Idle",33,283,645,27,15,true,Ink.Mint);
   roles=Ink.L(p,"No agents running",33,312,645,27,14,false,Ink.Dim);
   answer=Box(p,33,353,651,214,true);answer.ReadOnly=true;answer.AccessibleName="Swarm output";
  }
  void Connections(){
   var p=pages[2];
   Ink.L(p,"Connections",32,18,490,48,29,true);
   Ink.L(p,"Paste this entry into your MCP client's server configuration.",33,72,654,29,14,false,Ink.Dim);
   config=Box(p,33,110,651,76,true);config.ReadOnly=true;config.Font=new Font("Consolas",13,GraphicsUnit.Pixel);
   config.Text=Broker.Json(new{mcpServers=new{veyrion=new{command=Application.ExecutablePath,args=new[]{"--mcp"}}}});
   Ink.B(p,"Copy JSON",33,200,143,39,()=>{Clipboard.SetText(config.Text);probe.Text="MCP entry copied.";});
   Ink.B(p,"Copy command",187,200,155,39,()=>{Clipboard.SetText(Product.Quote(Application.ExecutablePath)+" --mcp");probe.Text="Stdio command copied.";});
   Ink.B(p,"Open guide",353,200,131,39,()=>Process.Start(Path.Combine(Environment.SystemDirectory,"notepad.exe"),Product.Quote(Path.Combine(Application.StartupPath,"README.md"))));
   Ink.L(p,"Swarm provider",33,261,535,32,19,true);
   Ink.L(p,"Gateway",33,308,216,24,13,true,Ink.Dim);
   Ink.L(p,"Model or route",259,308,245,24,13,true,Ink.Dim);
   Ink.L(p,"Parallel requests",537,308,148,24,13,true,Ink.Dim);
   route=Choice(p,33,337,214,new[]{"OmniRoute","Ollama  /  local","LM Studio  /  local"});
   model=Box(p,259,337,264,29);model.Text=Environment.GetEnvironmentVariable("OMNIROUTE_MODEL")??"auto";model.MaxLength=120;
   workers=Choice(p,537,337,147,new[]{"1","2","3","4"});workers.SelectedIndex=1;
   try{
    if(File.Exists(settings)){
     var saved=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(File.ReadAllText(settings));
     route.SelectedIndex=Math.Max(0,Math.Min(2,Convert.ToInt32(saved["route"])));
     model.Text=saved["model"].ToString();
     workers.SelectedIndex=Math.Max(0,Math.Min(3,Convert.ToInt32(saved["lanes"])-1));
    }
   }catch(Exception){}
   route.SelectedIndexChanged+=delegate{model.Text=route.SelectedIndex==0?"auto":"";workers.SelectedIndex=route.SelectedIndex==0?1:0;};
   Ink.L(p,"Local providers need an installed model and a running gateway. Applying settings restarts the server and disconnects any active client.",33,382,645,52,14,false,Ink.Dim);
   apply=Ink.B(p,"Apply & restart",33,451,171,42,Apply,true);
   Ink.B(p,"Test active provider",216,451,197,42,()=>{probe.Text="Checking the gateway…";if(host!=null)host.Op("probe");});
   probe=Ink.L(p,"No provider calls until you run a task or test the connection.",33,504,652,70,14,false,Ink.Mint);
  }
  int currentRoute=0,currentLanes=2;string currentModel="";
  void Apply(){
   if(string.IsNullOrWhiteSpace(model.Text)||model.Text.Any(char.IsControl)){probe.Text="Enter an installed model or route.";return;}
   if(host!=null&&host.Attached&&MessageBox.Show("Restart and disconnect the attached client?","Veyrion",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
   Directory.CreateDirectory(Path.GetDirectoryName(settings));
   File.WriteAllText(settings,Broker.Json(new{route=route.SelectedIndex,model=model.Text.Trim(),lanes=workers.SelectedIndex+1}));
   Start();probe.Text="Saved. Reconnect your MCP client.";
  }
  void Start(bool reconnect=false){
   if(tunnel!=null)StopTunnel("Tunnel stopped with the previous client. Connect again when ready.");
   online=false;busy=false;frame=false;sharing=false;names=new string[0];who="MCP client";overlay.Hide();
   if(review!=null)review.Close();
   if(host!=null)host.Dispose();
   if(!reconnect){currentRoute=route.SelectedIndex;currentLanes=workers.SelectedIndex+1;currentModel=model.Text.Trim();}
   warning.Text=currentRoute==0?"OmniRoute may send the text below to external providers and incur charges.":"Using a local gateway. Choose a locally hosted model to keep prompts on this PC.";
   Broker b=null;
   b=new Broker(m=>{
    if(closing||!IsHandleCreated)return;
    try{BeginInvoke((Action)delegate{if(!closing&&b==host)OnEvent(m);});}catch(InvalidOperationException){}
   });
   host=b;
   try{host.Start(currentRoute,currentModel,currentLanes);if(locked)host.Op("lock");}
   catch(Exception ex){last.Text=ex.Message;}
   RefreshView();
  }
  void OpenLive(){
   if(sharing)host.Op("stop");
   else if(!host.Attached)MessageBox.Show("Connect your MCP client first. Open Connections to copy the configuration.","Veyrion");
   else host.Op("panel");
  }
  void LockNow(){
   locked=true;if(tunnel!=null)StopTunnel("Tunnel stopped. Unlock to reconnect.");overlay.Hide();if(host!=null)host.Op("lock");if(review!=null)review.Close();RefreshView();
  }
  void ToggleLock(){if(locked){host.Op("resume");}else LockNow();}
  void OnEvent(Dictionary<string,object> ev){
   string type=ev["type"].ToString();
   switch(type){
    case "ready":online=true;break;
    case "request":Received();break;
    case "pipeError":last.Text="Local bridge unavailable. Close other copies and restart.";break;
    case "offline":if(tunnel!=null)StopTunnel("Local runtime stopped.");online=false;overlay.Hide();last.Text="Runtime stopped. Restart from Connections.";break;
    case "detached":Start(true);last.Text="Client disconnected. Previous session cleared.";return;
    case "panel":
     Uri u;
     if(Uri.TryCreate(ev["url"].ToString(),UriKind.Absolute,out u)&&u.Scheme=="http"&&u.Host=="127.0.0.1"){
      try{Product.Open(u.AbsoluteUri);}catch(Exception ex){last.Text=ex.Message;}
     }break;
    case "notice":answer.Text=last.Text=ev["text"].ToString();break;
    case "result":answer.Text=ev["text"].ToString();break;
    case "probe":probe.Text=ev["text"].ToString();break;
    case "dismiss":if(review!=null&&review.Id==ev["id"].ToString())review.Close();break;
    case "review":{
     string id=ev["id"].ToString();
     if(locked||review!=null){host.Control(new{op="decision",id=id,allow=false});break;}
     var origin=host;
     using(var dialog=new Review(id,who,ev["name"].ToString(),ev["details"].ToString())){
      review=dialog;
      bool ok=dialog.ShowDialog()==DialogResult.OK;
      review=null;
      if(host==origin&&!closing)host.Control(new{op="decision",id=id,allow=ok&&!locked});
     }break;
    }
    case "frame":frame=(bool)ev["show"];break;
    case "state":
     locked=(bool)ev["locked"];if(locked&&tunnel!=null)StopTunnel("Session locked. The ChatGPT tunnel is off.");who=ev["operator"].ToString();sharing=(bool)ev["sharing"];
     busy=ev["tool"].ToString().Length>0;local=(bool)ev["local"];
     names=((System.Collections.IEnumerable)ev["activeRoles"]).Cast<object>().Select(n=>n.ToString()).ToArray();
     jobs.Text=ev["jobState"].ToString()=="idle"?"Idle":ev["jobState"]+"   /   "+ev["completed"]+" of "+ev["total"]+" roles";
     roles.Text=names.Length==0?"No agents running":string.Join("    ·    ",names);
     last.Text=ev["last"].ToString();
     memory.Text="Runtime   "+ev["rss"]+" MiB";break;
   }
   RefreshView();
  }
  void RefreshView(){
   bool attached=host!=null&&host.Attached;
   status.Text=!online?"Starting runtime":locked?"Session locked":busy||frame?"In use":attached?"Connected":"Ready";
   sub.Text=locked?"Unlock here to accept requests.":attached?"Local approval required for desktop actions.":"Connect ChatGPT here or use Connections for other clients.";
   client.Text=attached?"Reported as "+who:"Waiting for a connection";
   share.Text=sharing?"Sharing a selected source":"Off";share.ForeColor=sharing?Ink.Mint:Ink.Dim;
   panelButton.Text=sharing?"Stop sharing":"Open Live panel";
   lockButton.Text=locked?"Unlock session":"Lock session";lockButton.Enabled=online;panelButton.Enabled=online&&!locked;
   run.Enabled=online&&!locked&&names.Length==0;cancel.Enabled=online&&names.Length>0;
   apply.Enabled=!busy&&names.Length==0;
   ShowTunnel();
   overlay.Update(who,busy||frame,names,local,locked||!online);
  }
 }
}
