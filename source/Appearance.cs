using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Linq;
static class Theme{
 public static readonly Icon AppIcon=Icon.ExtractAssociatedIcon(typeof(Theme).Assembly.Location);
 public static readonly Color Navy=Color.FromArgb(20,42,60),Ink=Color.FromArgb(31,53,72),Muted=Color.FromArgb(83,104,122),Line=Color.FromArgb(219,228,234),Accent=Color.FromArgb(0,113,104),Soft=Color.FromArgb(242,247,249),Paper=Color.FromArgb(230,237,241);
 public static GraphicsPath Round(Rectangle r,int radius){
  var p=new GraphicsPath();int d=radius*2;
  p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
 }
 public static void Box(Graphics g,Rectangle r,Color color,int radius){
  using(var p=Round(r,radius))using(var brush=new SolidBrush(color))g.FillPath(brush,p);
 }
 public static void Center(Graphics g,string text,Font f,Color color,Rectangle rect){
  TextRenderer.DrawText(g,text,f,rect,color,TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
 }
}
sealed class StudioButton:Button{
 bool hot,down;
 public StudioButton(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;DoubleBuffered=true;UseVisualStyleBackColor=false;}
 protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hot=true;Invalidate();}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hot=down=false;Invalidate();}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);down=true;Invalidate();}
 protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);down=false;Invalidate();}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.Clear(Parent==null?Color.White:Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
  var fill=BackColor;bool dark=fill.GetBrightness()<.5f;
  if(!Enabled)fill=Theme.Soft;
  else if(down)fill=ControlPaint.Dark(fill,.08f);
  else if(hot)fill=dark?ControlPaint.Light(fill,.1f):Color.FromArgb(219,236,237);
  var rect=new Rectangle(0,0,Width-1,Height-1);
  Theme.Box(g,rect,fill,6);
  if(!dark&&fill!=Parent.BackColor)using(var p=Theme.Round(rect,6))using(var pen=new Pen(hot?Theme.Accent:Theme.Line))g.DrawPath(pen,p);
  if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(4,4,Width-8,Height-8));
  Theme.Center(g,Text,Font,Enabled?ForeColor:Color.Gray,ClientRectangle);
 }
}
sealed class StudioGrid:DataGridView{
 public StudioGrid(){DoubleBuffered=true;}
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);
  if(RowCount!=0||Height<140)return;
  var g=e.Graphics;int y=Height/2;
  using(var f=new Font(Font,FontStyle.Bold))Theme.Center(g,"还没有小问",f,Theme.Ink,new Rectangle(0,y-11,Width,25));
  Theme.Center(g,"填写上方题量，或打开已保存的方案",Font,Theme.Muted,new Rectangle(0,y+16,Width,25));
 }
}
partial class Desk{
 void Brand(FlowLayoutPanel bar){
  bar.BackColor=Theme.Navy;bar.Padding=new Padding(16,10,14,0);
  var logo=new Panel{Width=196,Height=40,Margin=new Padding(0,0,8,0)};
  logo.Paint+=(s,e)=>{
   var d=e.Graphics;d.SmoothingMode=SmoothingMode.AntiAlias;
   d.DrawIcon(Theme.AppIcon,new Rectangle(2,4,32,32));
   using(var f=new Font(Font.FontFamily,13,FontStyle.Bold))Theme.Center(d,"答题卡工坊",f,Color.White,new Rectangle(40,0,102,40));
   Theme.Box(d,new Rectangle(148,9,39,22),Color.FromArgb(35,75,86),6);
   using(var f=new Font("Segoe UI",9,FontStyle.Bold))Theme.Center(d,"2.0",f,Color.FromArgb(137,232,212),new Rectangle(148,9,39,22));
  };bar.Controls.Add(logo);
 }
 void FinishTop(FlowLayoutPanel bar){
  var first=bar.Controls.OfType<Button>().First(v=>v.Text=="打开方案");
  Action align=()=>{int width=bar.Controls.Cast<Control>().Sum(c=>c.Width+c.Margin.Horizontal)-first.Margin.Left;
   var gap=Math.Max(10,bar.ClientSize.Width-bar.Padding.Horizontal-width-2);
   if(first.Margin.Left!=gap)first.Margin=new Padding(gap,3,3,3);
  };
  bar.SizeChanged+=(s,e)=>align();align();
 }
 void StyleGrid(){
  g.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;
  g.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;
  g.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(229,238,242);
  g.ColumnHeadersDefaultCellStyle.ForeColor=ink;
  g.ColumnHeadersDefaultCellStyle.Font=new Font(Font.FontFamily,9,FontStyle.Bold);
  g.ColumnHeadersDefaultCellStyle.SelectionBackColor=g.ColumnHeadersDefaultCellStyle.BackColor;
  g.ColumnHeadersDefaultCellStyle.SelectionForeColor=ink;
  g.ColumnHeadersHeight=37;g.GridColor=Color.FromArgb(230,236,240);
  g.DefaultCellStyle.ForeColor=ink;g.DefaultCellStyle.SelectionBackColor=Color.FromArgb(210,242,235);
  g.DefaultCellStyle.SelectionForeColor=Color.FromArgb(0,78,75);
  g.AlternatingRowsDefaultCellStyle.BackColor=Color.FromArgb(249,251,252);
  g.Columns[0].DefaultCellStyle.Font=new Font("Segoe UI",10,FontStyle.Bold);
  for(int i=0;i<6;i++){
   var col=g.Columns[i];var a=i==0||i==2?DataGridViewContentAlignment.MiddleLeft:DataGridViewContentAlignment.MiddleCenter;
   col.HeaderCell.Style.Alignment=col.DefaultCellStyle.Alignment=a;
   if(i==0||i==2)col.HeaderCell.Style.Padding=col.DefaultCellStyle.Padding=new Padding(i==0?14:8,0,0,0);
  }
  g.RowPostPaint+=(s,e)=>{if(e.RowIndex==Id)using(var brush=new SolidBrush(teal))e.Graphics.FillRectangle(brush,0,e.RowBounds.Y,4,e.RowBounds.Height-1);};
  g.SelectionChanged+=(s,e)=>g.Invalidate();
 }
 void BlankPreview(Graphics d){
  int w=canvas.Width,h=canvas.Height;
  var state=d.Save();d.SmoothingMode=SmoothingMode.AntiAlias;
  int x=w/2-59,y=Math.Max(8,(h-204)/2);
  if(h>205){
   Theme.Box(d,new Rectangle(x+5,y+5,118,100),Color.FromArgb(207,219,226),7);
   Theme.Box(d,new Rectangle(x,y,118,100),Color.White,7);
   Theme.Box(d,new Rectangle(x+12,y+13,52,5),teal,2);
   using(var p=new Pen(Color.FromArgb(171,193,201),1.3f)){
    d.DrawRectangle(p,x+12,y+28,94,59);d.DrawLine(p,x+29,y+28,x+29,y+87);
    d.DrawLine(p,x+12,y+47,x+106,y+47);d.DrawLine(p,x+12,y+67,x+106,y+67);d.DrawLine(p,x+66,y+47,x+66,y+67);
   }
   y+=118;
  }
  using(var f=new Font(Font.FontFamily,13,FontStyle.Bold))Theme.Center(d,"答题卡预览",f,ink,new Rectangle(0,y,w,31));
  Theme.Center(d,"输入每道大题的小题数，按回车生成",Font,Theme.Muted,new Rectangle(0,y+34,w,25));
  Theme.Center(d,"例如  4  6  3   ·   共 3 道大题，13 个小问",Font,teal,new Rectangle(0,y+60,w,25));
  d.Restore(state);
 }
}
