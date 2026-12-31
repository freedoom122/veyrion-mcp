using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Veyrion {
 // These windows are non-activating and transparent to input. Use narrow
 // edge strips rather than a full-screen continuously repainted bitmap.
 sealed class Glass:Form {
  internal Glass(Rectangle area){
   FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
   StartPosition=FormStartPosition.Manual;Bounds=area;AutoScaleMode=AutoScaleMode.None;
   DoubleBuffered=true;BackColor=Color.Fuchsia;TransparencyKey=BackColor;
  }
  protected override bool ShowWithoutActivation{get{return true;}}
  protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.ExStyle|=0x080800A0;return cp;}}
  protected override void WndProc(ref Message m){if(m.Msg==0x84){m.Result=new IntPtr(-1);return;}base.WndProc(ref m);}
 }
 sealed class Overlay:IDisposable {
  readonly List<Glass> edges=new List<Glass>();
  readonly Timer tick=new Timer{Interval=45};
  readonly Font label=Ink.Face(14,true),small=Ink.Face(12,true);
  internal static readonly Color[] Colors={Ink.Mint,Ink.Blue,Color.FromArgb(240,175,255),Color.FromArgb(255,201,135)};
  Glass badge,pointer;string[] roles=new string[0];string message="";
  bool active;DateTime until=DateTime.MinValue;int phase=0;
  internal Overlay(){tick.Tick+=delegate{PaintTick();};}
  static void Arrow(Graphics g,int x,int y,float scale,Color color){
   var saved=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;g.TranslateTransform(x,y);g.ScaleTransform(scale,scale);
   Point[] points={new Point(0,0),new Point(6,23),new Point(10,14),new Point(20,12)};
   using(var b=new SolidBrush(color))using(var pen=new Pen(Ink.Rail,1.8f)){g.FillPolygon(b,points);g.DrawPolygon(pen,points);}
   g.Restore(saved);
  }
  void Edge(Rectangle r,int direction){
   var q=new Glass(r);q.Opacity=.87;
   q.Paint+=delegate(object s,PaintEventArgs e){
    Color end=Color.FromArgb(18,45,58);
    using(var brush=new LinearGradientBrush(q.ClientRectangle,Ink.Mint,end,(float)direction))e.Graphics.FillRectangle(brush,q.ClientRectangle);
    using(var pen=new Pen(Ink.Mint,2)){
     if(direction==90||direction==270){int y=direction==90?0:q.Height-1;e.Graphics.DrawLine(pen,0,y,q.Width,y);}
     else{int x=direction==0?0:q.Width-1;e.Graphics.DrawLine(pen,x,0,x,q.Height);}
    }
   };edges.Add(q);q.Show();
  }
  void Create(){
   foreach(var screen in Screen.AllScreens){
    Rectangle r=screen.Bounds;
    Edge(new Rectangle(r.Left,r.Top,r.Width,6),90);Edge(new Rectangle(r.Left,r.Bottom-6,r.Width,6),270);
    Edge(new Rectangle(r.Left,r.Top+6,6,r.Height-12),0);Edge(new Rectangle(r.Right-6,r.Top+6,6,r.Height-12),180);
   }
   Rectangle b=Screen.PrimaryScreen.Bounds;
   badge=new Glass(new Rectangle(b.Left+(b.Width-472)/2,b.Top+10,472,78));
   badge.Paint+=DrawBadge;badge.Show();
   pointer=new Glass(new Rectangle(-300,-300,40,44));
   pointer.Paint+=delegate(object sender,PaintEventArgs e){Arrow(e.Graphics,3,3,1.34f,Ink.Mint);};
  }
  void DrawBadge(object sender,PaintEventArgs e){
   Graphics g=e.Graphics;var rect=new Rectangle(0,0,471,roles.Length>0?74:40);
   using(var bg=new SolidBrush(Ink.Rail))using(var pen=new Pen(Color.FromArgb(76,127,116))){g.FillRectangle(bg,rect);g.DrawRectangle(pen,rect);}
   Ink.Logo(g,13,10,22);
   TextRenderer.DrawText(g,message,label,new Rectangle(45,0,325,41),Ink.Snow,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
   TextRenderer.DrawText(g,"VEYRION",small,new Rectangle(375,0,90,41),Ink.Mint,TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter);
   for(int i=0;i<roles.Length&&i<4;i++){
    int x=13+114*i;
    Arrow(g,x+(int)(3*Math.Sin(.15*phase+i)),46+(int)(2*Math.Cos(.15*phase+i)),.73f,Colors[i]);
    TextRenderer.DrawText(g,roles[i],small,new Rectangle(x+20,39,92,32),Colors[i],TextFormatFlags.VerticalCenter|TextFormatFlags.Left);
   }
  }
  internal void Update(string client,bool busy,string[] workers,bool local,bool locked){
   if(locked){Hide();return;}
   if(busy)until=DateTime.UtcNow.AddMilliseconds(1200);
   active=busy;roles=workers;
   message=busy||workers.Length==0?client+" is using your Computer":(local?"Local Swarm":client+" · Swarm")+"  /  "+workers.Length+" working";
   if(!active&&roles.Length==0&&DateTime.UtcNow>=until){Hide();return;}
   if(badge==null)Create();
   badge.Invalidate();if(!tick.Enabled)tick.Start();PaintTick();
  }
  void PaintTick(){
   if(!active&&roles.Length==0&&DateTime.UtcNow>=until){Hide();return;}
   phase++;
   bool show=active||DateTime.UtcNow<until;
   if(show){
    var p=Cursor.Position;pointer.Location=new Point(p.X+8,p.Y+10);
    if(!pointer.Visible)pointer.Show();
   }else if(pointer.Visible)pointer.Hide();
   if(roles.Length>0)badge.Invalidate();
  }
  internal void Hide(){
   tick.Stop();until=DateTime.MinValue;
   if(badge!=null){badge.Dispose();pointer.Dispose();badge=null;pointer=null;}
   foreach(var e in edges)e.Dispose();edges.Clear();
  }
  public void Dispose(){Hide();tick.Dispose();label.Dispose();small.Dispose();}
 }
}
