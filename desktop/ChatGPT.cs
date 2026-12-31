using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Diagnostics;

namespace Veyrion {
 sealed class LinkDialog:Surface {
  readonly TextBox id,key;
  readonly CheckBox remember;
  readonly Label feedback;
  internal Pairing Selection;
  internal bool Remember {get{return remember.Checked;}}
  internal bool Forgotten;
  internal static TextBox Entry(Control c,int y,bool mask=false){
   var field=new TextBox{Bounds=new Rectangle(28,y,536,32),Font=Ink.Face(16),BackColor=Ink.Box,ForeColor=Ink.Snow,
    BorderStyle=BorderStyle.FixedSingle,UseSystemPasswordChar=mask,MaxLength=mask?1024:120};
   c.Controls.Add(field);return field;
  }
  internal LinkDialog(Pairing initial,bool save):base("Veyrion  /  ChatGPT",594,559){
   Ink.L(this,"Connect ChatGPT",27,16,534,47,28,true);
   Ink.L(this,"Use a private OpenAI tunnel linked to your ChatGPT workspace. Access to this PC still requires local approval.",29,64,530,48,14,false,Ink.Dim);
   Ink.L(this,"1    Tunnel ID",28,123,271,27,15,true);
   id=Entry(this,157);id.Text=initial.Id??"";id.AccessibleName="OpenAI tunnel ID";
   Ink.B(this,"Tunnel settings",28,197,156,35,()=>Product.Open(Tunnel.Settings));
   Ink.B(this,"Create automatically",195,197,195,35,()=>{
    using(var wizard=new Provision()){
     if(wizard.ShowDialog(this)==DialogResult.OK){id.Text=wizard.Id;feedback.Text="Created. Allow 30 seconds for OpenAI to activate the tunnel.";}
    }
   });
   Ink.B(this,"Copy ID",402,197,162,35,()=>{if(id.Text.Length>0)Clipboard.SetText(id.Text.Trim());});
   Ink.L(this,"2    Runtime API key",28,251,282,27,15,true);
   Ink.B(this,"Open API keys",402,245,162,34,()=>Product.Open(Tunnel.Keys));
   key=Entry(this,292,true);key.Text=initial.Key??"";key.AccessibleName="Tunnel runtime key";
   Ink.L(this,"Use a restricted key with Tunnels Read + Use. Never paste it into chat.",28,320,538,32,13,false,Ink.Dim);
   remember=new CheckBox{Bounds=new Rectangle(28,357,535,32),Checked=save,Text="Remember on this PC with Windows account encryption"};
   Controls.Add(remember);
   feedback=Ink.L(this,"When the tunnel is ready, add Veyrion in ChatGPT Plugins. Choose Add custom MCP server, then Tunnel.",28,393,530,61,14,false,Ink.Mint);
   Ink.B(this,"Forget",28,484,103,43,()=>{
    if(MessageBox.Show("Remove the saved credentials from this PC? This does not revoke the key or delete your OpenAI tunnel.","Veyrion",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
    File.Delete(Pairing.FileName);Forgotten=true;Close();
   });
   Ink.B(this,"Cancel",282,484,102,43,Close);
   Ink.B(this,"Connect",395,484,169,43,()=>{
    var data=new Pairing{Id=id.Text.Trim(),Key=key.Text.Trim(),Paired=initial.Paired&&initial.Id==id.Text.Trim()};
    if(!Pairing.ValidId(data.Id)){feedback.Text="Copy the full tunnel_… ID from OpenAI tunnel settings.";return;}
    if(!data.Complete){feedback.Text="Enter a runtime key. Admin keys cannot run a tunnel.";return;}
    if(remember.Checked)data.Save(Pairing.FileName);else File.Delete(Pairing.FileName);
    Selection=data;DialogResult=DialogResult.OK;Close();
   },true);
  }
 }
 sealed class Provision:Surface {
  internal string Id;
  readonly TextBox workspace,org,admin;
  readonly Button create;
  readonly Label message;
  bool pending;
  internal Provision():base("Create a private OpenAI tunnel",594,515){
   Ink.L(this,"Create a workspace tunnel",27,14,546,47,25,true);
   Ink.L(this,"For Platform admins with Tunnels Read + Manage. This creates a tunnel named Veyrion in the specified workspace. You can also use Platform directly.",28,64,535,61,14,false,Ink.Dim);
   Ink.L(this,"Workspace ID",28,135,530,26,14,true);workspace=LinkDialog.Entry(this,165);
   Ink.L(this,"Platform organization ID  (optional)",28,200,530,26,14,true);org=LinkDialog.Entry(this,230);
   Ink.L(this,"One-time Platform admin key  (never saved)",28,266,530,26,14,true);
   admin=LinkDialog.Entry(this,297,true);
   message=Ink.L(this,"Only the official OpenAI client receives this key for creation. For a lower-privilege setup, use Tunnel settings instead.",28,333,530,70,14,false,Ink.Dim);
   Ink.B(this,"Tunnel settings",28,440,162,43,()=>Product.Open(Tunnel.Settings));
   create=Ink.B(this,"Create tunnel",378,440,186,43,CreateNow,true);
   FormClosing+=delegate(object s,FormClosingEventArgs e){e.Cancel=pending&&e.CloseReason==CloseReason.UserClosing;};
  }
  async void CreateNow(){
   if(pending)return;
   pending=true;create.Enabled=false;message.Text="Creating the tunnel with OpenAI…";
   try{
    var t=Tunnel.Create(workspace.Text.Trim(),org.Text.Trim(),admin.Text.Trim());
    admin.Clear();Id=await t;
    pending=false;DialogResult=DialogResult.OK;Close();
   }catch(Exception e){pending=false;create.Enabled=true;message.Text=e.Message;}
  }
 }
 sealed partial class Home {
  Tunnel tunnel;
  Pairing pair=new Pairing();
  bool rememberPair,opening,seenRequest;
  Button chat,options,copyId;
  Label tunnelState;
  void LinkControls(Panel parent){
   chat=Ink.B(parent,"Connect ChatGPT",18,85,191,41,ToggleTunnel,true);
   options=Ink.B(parent,"Setup",218,85,82,41,Configure);options.BackColor=Ink.Stroke;
   copyId=Ink.B(pages[0],"Copy tunnel ID",542,535,143,41,()=>{
    Clipboard.SetText(pair.Id);last.Text="Tunnel ID copied. Select Tunnel in ChatGPT Plugins.";
   });
   copyId.Visible=false;
   tunnelState=Ink.L(pages[0],"",33,525,497,62,13,false,Ink.Dim);
   tunnelState.Text="ChatGPT is off. Open Connections to use another MCP client.";
  }
  void LoadPairing(){
   try{
    rememberPair=File.Exists(Pairing.FileName);
    if(rememberPair)pair=Pairing.Load(Pairing.FileName);
    else pair=new Pairing{Id=Environment.GetEnvironmentVariable("CONTROL_PLANE_TUNNEL_ID"),Key=Environment.GetEnvironmentVariable("CONTROL_PLANE_API_KEY")};
    if(pair.Complete)tunnelState.Text="Tunnel configured. Connect when you want to use ChatGPT.";
   }catch{pair=new Pairing();tunnelState.Text="Saved credentials unavailable. Choose Setup to link again.";}
   Environment.SetEnvironmentVariable("CONTROL_PLANE_API_KEY",null);
   Environment.SetEnvironmentVariable("OPENAI_ADMIN_KEY",null);
  }
  void ToggleTunnel(){
   if(tunnel!=null){StopTunnel("ChatGPT tunnel disconnected.");RefreshView();return;}
   if(!pair.Complete){Configure();return;}
   Connect();
  }
  void Configure(){
   if(tunnel!=null){Product.Open(Tunnel.Plugins);return;}
   if(host==null||host.Attached||locked){MessageBox.Show("Disconnect the other client and unlock Veyrion first.","Veyrion");return;}
   using(var dialog=new LinkDialog(pair,rememberPair||!pair.Complete)){
    if(dialog.ShowDialog(this)==DialogResult.OK){
     pair=dialog.Selection;rememberPair=dialog.Remember;
     SelectPage(0);Connect();
    }else if(dialog.Forgotten){
     pair=new Pairing();rememberPair=false;tunnelState.Text="Saved credentials removed.";
    }
   }
  }
  void StopTunnel(string reason){
   var old=tunnel;tunnel=null;seenRequest=false;opening=false;
   if(old!=null)old.Dispose();
   if(tunnelState!=null)tunnelState.Text=reason;
  }
  void ShowTunnel(){
   bool on=tunnel!=null;copyId.Visible=on;
   chat.Text=on?"Disconnect":"Connect ChatGPT";
   chat.Enabled=on||(online&&!locked&&!host.Attached);
   options.Text=on?"Plugins":"Setup";options.Enabled=on||(online&&!locked&&!host.Attached);
   if(on){
    client.Text=seenRequest?"MCP request received":"OpenAI Secure MCP Tunnel";
    status.Text=locked?"Session locked":busy||frame?"In use":seenRequest?"Client active":"ChatGPT tunnel";
    sub.Text="Managed by Veyrion. Disconnect here or close the app to stop.";
   }
  }
  async void Connect(){
   if(locked||closing||!online||tunnel!=null||host.Attached)return;
   var session=tunnel=new Tunnel();seenRequest=false;opening=false;
   tunnelState.Text="Starting OpenAI Secure MCP Tunnel…";
   RefreshView();
   try{
    session.Start(pair);
    var watch=Stopwatch.StartNew();
    while(!closing&&session==tunnel){
     await Task.Delay(watch.Elapsed.TotalSeconds<35?1200:5000);
     if(session!=tunnel||closing)return;
     if(!session.Running){StopTunnel("Tunnel stopped. Check Setup, your network and the OpenAI permissions.");break;}
     var state=await Task.Run(()=>session.Health());
     if(session!=tunnel||closing)return;
     if(state=="Ready"&&host.Attached){
      tunnelState.Text=seenRequest?"Tunnel online. An MCP request reached Veyrion.":pair.Paired?"Tunnel ready. Use the Veyrion plugin in a new ChatGPT chat.":"Tunnel ready. In ChatGPT Plugins, add a custom MCP server and select this tunnel.";
      if(!opening&&!pair.Paired&&!seenRequest){
       opening=true;
       try{Product.Open(Tunnel.Plugins);}catch{tunnelState.Text="Open ChatGPT Plugins in your browser and choose Tunnel.";}
      }
     }else if(state=="Access denied")tunnelState.Text="OpenAI denied access. Disconnect and check the key and Tunnels Read + Use permissions.";
     else if(state=="Tunnel missing")tunnelState.Text="Tunnel unavailable. Check your workspace link. A new tunnel can take 30 seconds.";
     else tunnelState.Text=watch.Elapsed.TotalSeconds<35?"Waiting for OpenAI to accept the first poll…":"Reconnecting. Check your internet connection and the tunnel ID in Setup.";
     RefreshView();
    }
   }catch(Exception){if(tunnel==session)StopTunnel("Unable to start the tunnel. Reinstall the complete Windows package and check Setup.");}
   if(!closing)RefreshView();
  }
  void Received(){
   if(tunnel==null||seenRequest)return;
   seenRequest=true;pair.Paired=true;
   if(rememberPair)try{pair.Save(Pairing.FileName);}catch{tunnelState.Text="Connected. Could not save pairing status.";}
  }
 }
}
