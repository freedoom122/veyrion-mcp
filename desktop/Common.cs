using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Diagnostics;
using System.Text;
using Microsoft.Win32;

[assembly: AssemblyTitle("Veyrion Desktop")]
[assembly: AssemblyCompany("Veyrion Studios")]
[assembly: AssemblyProduct("Veyrion")]
[assembly: AssemblyVersion("4.0.0.0")]
[assembly: AssemblyFileVersion("4.0.0.0")]

namespace Veyrion {
 static class Product {
  internal const string Version="4.0.0";
  internal const string RegistryKey=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\VeyrionDesktop";
  internal static readonly string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Veyrion Desktop");
  internal static string Executable {get{return Path.Combine(Root,"Veyrion.exe");}}
  internal static string Link(Environment.SpecialFolder f){return Path.Combine(Environment.GetFolderPath(f),"Veyrion Desktop.lnk");}
  internal static string Quote(string s){return "\""+s+"\"";}
  internal static void Open(string file){Process.Start(new ProcessStartInfo(file){UseShellExecute=true});}
  internal static string[] Files={"Veyrion.exe","node.exe","Veyrion.mjs","NODE-LICENSE.txt","README.md","tunnel-client.exe","TUNNEL-NOTICES.txt","TUNNEL-LICENSE.txt"};
  internal static void CheckRoot(){
   if(Directory.Exists(Root)&&(File.GetAttributes(Root)&FileAttributes.ReparsePoint)!=0)
    throw new IOException("Please remove the directory link at the destination before continuing.");
  }
 }
 static class Ink {
  internal static Color Bg=Color.FromArgb(17,19,23), Rail=Color.FromArgb(12,14,17),
   Box=Color.FromArgb(27,30,36), Stroke=Color.FromArgb(49,54,62), Snow=Color.FromArgb(239,243,243),
   Dim=Color.FromArgb(164,172,184), Mint=Color.FromArgb(144,245,197), Rose=Color.FromArgb(255,154,144),
   Blue=Color.FromArgb(151,192,255);
  internal static Font Face(float size,bool bold=false){return new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);}
  internal static Label L(Control p,string s,int x,int y,int w,int h,int size=14,bool bold=false,Color? c=null){
   var q=new Label{Text=s,Bounds=new Rectangle(x,y,w,h),ForeColor=c??Snow,Font=Face(size,bold),BackColor=Color.Transparent,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false,AutoEllipsis=true};
   p.Controls.Add(q);return q;
  }
  internal static Button B(Control p,string s,int x,int y,int w,int h,Action fn,bool mint=false){
   var b=new Button{Text=s,Bounds=new Rectangle(x,y,w,h),FlatStyle=FlatStyle.Flat,UseVisualStyleBackColor=false,BackColor=mint?Mint:Box,ForeColor=mint?Rail:Snow,Font=Face(14,true),Cursor=Cursors.Hand};
   b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=mint?Color.FromArgb(189,255,220):Stroke;
   b.Click+=delegate{try{fn();}catch(Exception e){MessageBox.Show(e.Message,"Veyrion",MessageBoxButtons.OK,MessageBoxIcon.Warning);}};p.Controls.Add(b);return b;
  }
  internal static Panel P(Control parent,int x,int y,int w,int h,Color c){
   var p=new Panel{Bounds=new Rectangle(x,y,w,h),BackColor=c};parent.Controls.Add(p);return p;
  }
  internal static void Logo(Graphics g,float x,float y,float size){
   GraphicsState save=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;g.TranslateTransform(x,y);g.ScaleTransform(size/40,size/40);
   using(var b=new SolidBrush(Mint))g.FillPolygon(b,new Point[]{new Point(0,3),new Point(10,3),new Point(20,21),new Point(30,3),new Point(40,3),new Point(20,38)});
   using(var b=new SolidBrush(Color.FromArgb(85,165,143)))g.FillPolygon(b,new Point[]{new Point(14,3),new Point(26,3),new Point(20,14)});
   g.Restore(save);
  }
  internal static void Wave(Graphics g,int x,int y,int w,int h,int lines){
   var state=g.Save();g.SetClip(new Rectangle(x,y,w,h));g.SmoothingMode=SmoothingMode.AntiAlias;
   for(int i=0;i<lines;i++){
    float t=i/(float)lines;
    using(var pen=new Pen(Color.FromArgb(70+(int)(110*t),81+(int)(56*t),177+(int)(68*t),184+(int)(20*t)),1.15f)){
     g.DrawBezier(pen,x-20,y+h*(.6f+t*.47f),x+w*.43f,y+h*(.89f-t*.85f),x+w*.46f,y+h*(1.15f-t*.12f),x+w+12,y+h*(t*.68f-.13f));
    }
   }
   g.Restore(state);
  }
 }
 class Surface:Form {
  internal Surface(string title,int width,int height){
   Text=title;BackColor=Ink.Bg;ForeColor=Ink.Snow;Font=Ink.Face(14);
   StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;
   MaximizeBox=false;DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(width,height);
   Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  }
  protected override void OnLoad(EventArgs e){
   using(var g=CreateGraphics()){
    var area=Screen.FromControl(this).WorkingArea;
    float factor=Math.Min(g.DpiX/96f,Math.Min((area.Width-16)/(float)Width,(area.Height-40)/(float)Height));
    if(factor>0.5f&&Math.Abs(factor-1f)>.04f){Scale(new SizeF(factor,factor));ScaleFonts(this,factor);CenterToScreen();}
   }
   base.OnLoad(e);
  }
  static void ScaleFonts(Control c,float f){foreach(Control q in c.Controls){q.Font=new Font(q.Font.FontFamily,q.Font.Size*f,q.Font.Style,GraphicsUnit.Pixel);ScaleFonts(q,f);}}
 }
}
