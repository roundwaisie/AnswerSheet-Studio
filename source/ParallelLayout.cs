using System;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;

public sealed class Slot {
 public int L,R,T,B,Index;
 public string Text;
 public bool Title;
 public RectangleF Box(float x,float y,float width,float height,int full){
  return new RectangleF(x+width*L/full,y+height*T/CellLayout.Unit,width*(R-L)/full,height*(B-T)/CellLayout.Unit);
 }
}
public partial class Row{
 public CellLayout[] Panels{get;set;}
 public string Pattern{get;set;}
 public int MainPanel{get;set;}
 public int Ratio{get;set;}
 public string PatternName(){
  return string.IsNullOrEmpty(Pattern)?(No.Split('|').Length==3&&WideLast?"右侧较宽":"等宽并排"):Pattern;
 }
 public CellLayout[] GetPanels(){
  var names=No.Split('|');
  if(Panels!=null){
   if(names.Length!=Panels.Length)throw new Exception("请用「分行」调整并排问数，以保留各问分格。");
   return Panels;
  }
  if(names.Length==1)return new[]{CellLayout.From(this)};
  var labels=(Grid??"").Replace('｜','|').Split('|');
  return names.Select((id,i)=>{
   var cell=CellLayout.Uniform(1,1);cell.Cells[0].Text=i<labels.Length?labels[i]:"";return cell;
  }).ToArray();
 }
 public void UpdateSummary(){
  if(Panels!=null)Grid=PatternName()+" · "+string.Join(" / ",Panels.Select(q=>q.Cells.Count+"格"));
 }
 public Slot[] Positions(int width){
  int n=No.Split('|').Length,u=CellLayout.Unit;
  var result=new Slot[n];
  string p=PatternName();
  int pct=Ratio==0?60:Math.Max(30,Math.Min(70,Ratio));
  int w=width*pct/100,h=u*pct/100;
  int m=Math.Max(0,Math.Min(n-1,MainPanel));
  var rest=Enumerable.Range(0,n).Where(i=>i!=m).ToArray();
  if(n==3&&(p=="左一右二"||p=="左二右一")){
   bool left=p=="左一右二";int x=left?w:width-w;
   result[m]=new Slot{L=left?0:x,R=left?x:width,T=0,B=u};
   for(int j=0;j<2;j++)result[rest[j]]=new Slot{L=left?x:0,R=left?width:x,T=j*u/2,B=(j+1)*u/2};
  }else if(n==3&&(p=="上一下二"||p=="上二下一")){
   bool top=p=="上一下二";int y=top?h:u-h;
   result[m]=new Slot{L=0,R=width,T=top?0:y,B=top?y:u};
   for(int j=0;j<2;j++)result[rest[j]]=new Slot{L=j*width/2,R=(j+1)*width/2,T=top?y:0,B=top?u:y};
  }else if(n==2&&(p=="左侧较宽"||p=="右侧较宽")){
   int x=p=="左侧较宽"?w:width-w;
   result[0]=new Slot{L=0,R=x,T=0,B=u};result[1]=new Slot{L=x,R=width,T=0,B=u};
  }else if(n==2&&p=="上下两问"){
   int y=Ratio==0?u/2:h;
   result[0]=new Slot{L=0,R=width,T=0,B=y};result[1]=new Slot{L=0,R=width,T=y,B=u};
  }else{
   for(int i=0;i<n;i++)result[i]=new Slot{L=Cut(width,i),R=Cut(width,i+1),T=0,B=u};
  }
  for(int i=0;i<n;i++)result[i].Index=i;
  return result;
 }
 public int Required(){
  if(!No.Contains("|"))return Layout!=null?Layout.Minimum():10*Parts().Length;
  var cells=GetPanels();
  return Positions(10000).Max(q=>(int)Math.Ceiling(cells[q.Index].Minimum()*(double)CellLayout.Unit/(q.B-q.T)));
 }
 public List<Slot> Boxes(int full){
  const int idWidth=850;
  var cells=GetPanels();var ids=No.Split('|');
  var list=new List<Slot>();
  foreach(var q in Positions(full)){
   int index=q.Index,x=q.L+idWidth,w=q.R-x,h=q.B-q.T;
   list.Add(new Slot{L=q.L,R=x,T=q.T,B=q.B,Text=ids[index],Title=true,Index=index});
   foreach(var c in cells[index].Cells){
    list.Add(new Slot{L=x+(int)((long)w*c.L/CellLayout.Unit),R=x+(int)((long)w*c.R/CellLayout.Unit),
     T=q.T+(int)((long)h*c.T/CellLayout.Unit),B=q.T+(int)((long)h*c.B/CellLayout.Unit),Text=c.Text,Index=index});
   }
  }
  return list;
 }
 public void DrawGroup(Graphics d,Pen pen,Font number,Font label,StringFormat centered,float x,float y,float width,float height,int full,int selected=-1){
  foreach(var c in Boxes(full)){
   var box=c.Box(x,y,width,height,full);
   if(c.Index==selected)d.FillRectangle(Brushes.Honeydew,box);
   d.DrawRectangle(pen,box.X,box.Y,box.Width,box.Height);
   if(c.Title)d.DrawString(c.Text,number,Brushes.Black,box,centered);
   else{
    float pad=Math.Min(box.Width/6,width/165);
    box.Inflate(-pad,-Math.Min(box.Height/6,pad));
    d.DrawString(c.Text??"",label,Brushes.Black,box);
   }
  }
 }
}
