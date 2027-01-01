using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Drawing;

public sealed class AnswerCell {
 public int L{get;set;} public int R{get;set;} public int T{get;set;} public int B{get;set;}
 public string Text{get;set;}
 public AnswerCell Copy(){return (AnswerCell)MemberwiseClone();}
 public RectangleF Rect(float x,float y,float w,float h){
  return new RectangleF(x+w*L/CellLayout.Unit,y+h*T/CellLayout.Unit,w*(R-L)/CellLayout.Unit,h*(B-T)/CellLayout.Unit);
 }
}
public sealed class CellLayout {
 public const int Unit=25200;
 public List<AnswerCell> Cells{get;set;}
 public CellLayout(){Cells=new List<AnswerCell>();}
 public CellLayout Copy(){return new CellLayout{Cells=Cells.Select(c=>c.Copy()).ToList()};}
 public IEnumerable<AnswerCell> Ordered(){return Cells.OrderBy(c=>c.T).ThenBy(c=>c.L);}
 public int[] Levels(){return Cells.SelectMany(c=>new[]{c.T,c.B}).Distinct().OrderBy(v=>v).ToArray();}
 public int Minimum(){return (int)Math.Ceiling(10.0*Unit/Cells.Min(c=>c.B-c.T)-0.00001);}
 public static CellLayout From(Row row){
  if(row.Layout!=null)return row.Layout;
  int n=row.No.Split('|').Length;
  if(n==1)return Parse(row.Grid,false);
  string[] labels=(row.Grid??"").Replace('｜','|').Split('|');
  var layout=Uniform(1,n);
  for(int i=0;i<n;i++)layout.Cells[i].Text=i<labels.Length?labels[i]:"";
  return layout;
 }
 public static CellLayout Parse(string text,bool ranges=true){
  string s=(text??"").Replace('｜','|').Replace('／','/');
  var m=Regex.Match(s.Trim(),@"^([A-Z])\s*[-~～–]\s*([A-Z])$");
  if(ranges&&m.Success){
   int start=m.Groups[1].Value[0],n=m.Groups[2].Value[0]-start+1;
   if(n>1){
    int per=n<=4?n:n<=9?3:n<=16?4:5;
    s=string.Join("/",Enumerable.Range(0,n).GroupBy(i=>i/per).Select(group=>string.Join("|",group.Select(i=>((char)(start+i)).ToString()))));
   }
  }
  var layout=new CellLayout();var lines=s.Split('/');
  if(lines.Length>22)throw new Exception("行数过多，请拆成两问。");
  for(int i=0;i<lines.Length;i++){
   var items=lines[i].Split('|');if(items.Length>10)throw new Exception("每行最多 10 格。");
   for(int j=0;j<items.Length;j++)layout.Cells.Add(new AnswerCell{L=j*Unit/items.Length,R=(j+1)*Unit/items.Length,T=i*Unit/lines.Length,B=(i+1)*Unit/lines.Length,Text=items[j]});
  }
  return layout;
 }
 public static CellLayout Uniform(int rows,int cols){
  return Parse(string.Join("/",Enumerable.Repeat(new string('|',cols-1),rows)));
 }
 public string Compact(){
  if(Cells.Any(c=>(c.Text??"").IndexOfAny(new[]{'|','/','｜','／'})>=0))return null;
  var lines=Ordered().GroupBy(c=>c.T).ToList();
  for(int i=0;i<lines.Count;i++){
   int n=lines[i].Count(),j=0;
   foreach(var c in lines[i]){
    if(c.T!=i*Unit/lines.Count||c.B!=(i+1)*Unit/lines.Count||c.L!=j*Unit/n||c.R!=(j+1)*Unit/n)return null;
    j++;
   }
  }
  string s=string.Join("/",lines.Select(line=>string.Join("|",line.Select(c=>c.Text))));
  if(Regex.IsMatch(s.Trim(),@"^[A-Z]\s*[-~～–]\s*[A-Z]$"))return null;
  return s;
 }
 public void Validate(){
  if(Cells==null||Cells.Count==0||Cells.Count>220)throw new Exception("分格数量无效。");
  var ys=Levels();
  if(ys[0]!=0||ys.Last()!=Unit||Cells.Any(c=>c.B<=c.T||c.R-c.L<Unit/20))throw new Exception("分格太窄或不完整，请重新调整。");
  for(int j=0;j<ys.Length-1;j++){
   int right=0,n=0;
   foreach(var c in Cells.Where(c=>c.T<=ys[j]&&c.B>ys[j]).OrderBy(c=>c.L)){
    if(c.L!=right)throw new Exception("选区不是完整矩形。");
    right=c.R;n++;
   }
   if(right!=Unit||n>10)throw new Exception("每行需完整覆盖答题区，最多 10 格。");
  }
  if(Minimum()>225)throw new Exception("分格过矮，请减少行数或拉高分格。");
 }
 public void Merge(List<AnswerCell> selection){
  if(selection.Count<2)throw new Exception("请拖选至少两个相邻格子。");
  var merged=new AnswerCell{L=selection.Min(c=>c.L),R=selection.Max(c=>c.R),T=selection.Min(c=>c.T),B=selection.Max(c=>c.B),
   Text=string.Join("　",Ordered().Where(c=>selection.Contains(c)&&!string.IsNullOrEmpty(c.Text)).Select(c=>c.Text))};
  if(selection.Sum(c=>(c.R-c.L)*(c.B-c.T))!=(merged.R-merged.L)*(merged.B-merged.T))throw new Exception("请框选完整矩形后再合并。");
  Cells.RemoveAll(c=>selection.Contains(c));Cells.Add(merged);
 }
 public void Split(AnswerCell cell,int rows,int cols){
  if(rows*cols<=1)throw new Exception("请设置拆分的行数或列数。");
  Cells.Remove(cell);
  for(int i=0;i<rows;i++)for(int j=0;j<cols;j++)
   Cells.Add(new AnswerCell{L=cell.L+j*(cell.R-cell.L)/cols,R=cell.L+(j+1)*(cell.R-cell.L)/cols,T=cell.T+i*(cell.B-cell.T)/rows,B=cell.T+(i+1)*(cell.B-cell.T)/rows,Text=i+j==0?cell.Text:""});
 }
 public static string Label(int mode,int number){
  if(mode==3)return "反应 "+number;
  if(mode==4)return number.ToString();
  if(mode==2){
   if(number<=20)return ((char)(0x2460+number-1)).ToString();
   if(number<=35)return ((char)(0x3251+number-21)).ToString();
   if(number<=50)return ((char)(0x32b1+number-36)).ToString();
   return "("+number+")";
  }
  string s="";while(number>0){number--;s=(char)('A'+number%26)+s;number/=26;}
  return mode==1?"("+s.ToLowerInvariant()+")":s;
 }
}
