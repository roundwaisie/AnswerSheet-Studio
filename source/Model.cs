using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;

using System.Text.RegularExpressions;


public partial class Row{
 public CellLayout Layout{get;set;}
 public void SetLayout(CellLayout layout){
  string simple=No.Contains("|")?string.Join("|",layout.Ordered().Select(c=>c.Text)):layout.Compact();
  Layout=simple==null?layout.Copy():null;
  Grid=simple??("自定义 · "+layout.Cells.Count+" 格");
  Height=Math.Max(Height,layout.Minimum());
 }
 public string No{get;set;} public int Height{get;set;} public string Grid{get;set;} public bool Break{get;set;} public string Mark{get;set;} public string Percent{get;set;}
 public string Major(){return Regex.Match(No??"","^[0-9]+").Value;}
 public string[] Parts(){return (Grid??"").Replace('｜','|').Replace('／','/').Split('/');}
 public string Heading(){return "第"+Major()+"题"+(String.IsNullOrWhiteSpace(Mark)?"":"（"+Mark+"分"+(String.IsNullOrWhiteSpace(Percent)?"":"，占"+Percent+"%")+"）")+"       考号：________________";}
}
public partial class Book{
 public string Notes{get;set;} public string Title{get;set;} public bool A3{get;set;} public bool Cover{get;set;} public bool Fill{get;set;} public List<Row> Rows{get;set;}
 public Book(){Title="化学竞赛试题答卷";Cover=A3=Fill=true;using(var rd=new StreamReader(typeof(Book).Assembly.GetManifestResourceStream("notes.txt")))Notes=rd.ReadToEnd();Rows=new List<Row>();}
 public static Book Sample(){
 var b=new Book();using(var r=new StreamReader(typeof(Book).Assembly.GetManifestResourceStream("sample.txt"))){
 b.Title=r.ReadLine();var m=r.ReadLine().Split(' ');var p=r.ReadLine().Split(' ');string s;int last=0;
 while((s=r.ReadLine())!=null){bool first=true;foreach(var item in s.Split(' ')){
 var z=item.Split(':');int k=int.Parse(Regex.Match(z[0],"^[0-9]+").Value);b.Rows.Add(new Row{No=z[0],Pattern=k==4&&z[0].Split('|').Length==3?"左一右二":null,MainPanel=k==4?2:0,WideLast=k==8&&z[0].Split('|').Length==3,Height=int.Parse(z[1]),Grid=z.Length>2?z[2]:"",Break=first&&last>0,Mark=k!=last?m[k-1]:"",Percent=k!=last?p[k-1]:""});last=k;first=false;}}}return b;}
 public List<Row> Heads(){return Rows.GroupBy(r=>r.Major()).Select(g=>g.First()).ToList();}
 public bool Front(int index){return Cover&&index%(A3?4:2)==0;}
 public int Limit(int i){if(!A3)return Front(i)?180:238; if(!Cover||i%4>=2)return 252;return i%4==0?180:232;}
 void ValidateRows(){
 foreach(var r in Rows){
 if(r.Major()==""||r.No.Length>45||r.No.Split('|').Length>4||r.Height<10*r.Parts().Length||r.Height>225||r.Parts().Any(s=>s.Split('|').Length>10))throw new Exception("请检查题号 "+r.No+"。题号须以数字开头，每行至少 10 mm，每问最多 225 mm，每行最多 10 格。");
 if(r.Panels!=null){
  if(!r.No.Contains("|"))throw new Exception("请先使用分行，再修改题号。");
  foreach(var p in r.GetPanels())p.Validate();
 }
 if(r.Height<r.Required())throw new Exception(r.No+" 的布局至少需要 "+r.Required()+" mm。");
 if(r.Layout!=null){
  if(r.No.Contains("|"))throw new Exception(r.No+" 的自定义分格不能直接改成并排题号，请先恢复普通留白。");
  r.Layout.Validate();
  if(r.Height<r.Layout.Minimum())throw new Exception(r.No+" 的分格至少需要 "+r.Layout.Minimum()+" mm。");
 }
 }
 }
}
public class Block{public Row R; public int H;public bool Head,Cont;
public string Caption(){return "第"+R.Major()+"题"+(Cont?"　续":String.IsNullOrEmpty(R.Mark)?"":"（"+R.Mark+"分）");}}
