using System;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Drawing;
using System.Windows.Forms;

static class Counts {
 public static int[] Read(string text){
  var input=text.Normalize(NormalizationForm.FormKC).Trim();
  if(input.Length==0)throw new FormatException("请输入每道大题的小题数，例如 4 6 3。");
  var parts=Regex.Split(input,@"\s*[,、;]\s*|\s+");
  var sizes=new List<int>();
  foreach(var part in parts){
   int n;
   if(!Regex.IsMatch(part,@"^[0-9]+$")||!int.TryParse(part,out n)||n<1||n>999)
    throw new FormatException("第 "+(sizes.Count+1)+" 道大题的小题数应为 1 至 999 的整数。");
   sizes.Add(n);
  }
  if(sizes.Sum()>3000)throw new FormatException("单份答卷最多支持 3000 个小问。");
  return sizes.ToArray();
 }
 public static Book Make(Book source,int[] sizes,int height,bool keep){
  var next=new Book{References=source.References,Title=source.Title,Notes=source.Notes,A3=source.A3,Cover=source.Cover,Fill=source.Fill,Target=source.Target};
  var old=new Dictionary<string,List<Row>>();
  if(keep)foreach(var row in source.Rows){
   var key=Regex.Match(row.No??"",@"^\d+\.\d+").Value;
   if(!old.ContainsKey(key))old[key]=new List<Row>();
   old[key].Add(row);
  }
  var used=new HashSet<string>();
  for(int m=1;m<=sizes.Length;m++)for(int j=1;j<=sizes[m-1];j++){
   var key=m+"."+j;
   if(used.Contains(key)&&!old.ContainsKey(key))continue;
   if(!old.ContainsKey(key)){next.Rows.Add(new Row{No=key,Height=height});continue;}
   foreach(var row in old[key]){
    var names=row.No.Split('|');
    foreach(var id in names){
     var idKey=Regex.Match(id,@"^\d+\.\d+").Value;
     if(idKey!=key&&(!idKey.StartsWith(m+".")||int.Parse(idKey.Split('.')[1])>sizes[m-1]))throw new Exception("请先修改跨出新范围的并排题号 "+row.No+"。");
     used.Add(idKey);
    }
    next.Rows.Add(row);
   }
  }
  if(next.Target==0)next.Pages();
  return next;
 }
 public static List<Row> Split(Row row,int size){
  if(row.No.Contains("|")||row.No.Length>41)throw new Exception("请先选择单独一问。");
  var parts=new List<Row>();
  for(int n=1;n<=size;n++)parts.Add(new Row{No=row.No+"."+n,Height=row.Height,Sizing=row.Sizing,Mark=n==1?row.Mark:null,Percent=n==1?row.Percent:null,Grid=n==1?row.Grid:null,Layout=n==1?row.Layout:null,Break=n==1&&row.Break});
  return parts;
 }
}
partial class Desk{
 TextBox counts=new TextBox();
 NumericUpDown heightBox=new NumericUpDown{Minimum=10,Maximum=170,Value=30,Width=62};
 CheckBox keepRows=new CheckBox{Text="保留已有调整",AutoSize=true};
 Label summary=new Label();
 void CountBar(){
  var bar=Bar(this,48);
  L(bar,"每大题的小题数",108);
  counts.Width=326;counts.Margin=new Padding(2,7,6,0);bar.Controls.Add(counts);
  L(bar,"默认高度 mm",92);heightBox.Margin=new Padding(2,7,6,0);bar.Controls.Add(heightBox);
  keepRows.Margin=new Padding(6,10,4,0);bar.Controls.Add(keepRows);
  Btn(bar,"生成答题卡",Generate,true);summary=L(bar,"",193);
  counts.TextChanged+=(s,e)=>CountSummary();
  counts.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;try{Generate();}catch(Exception ex){MessageBox.Show(ex.Message);}}};
  CountSummary();
 }
 void CountSummary(){
  summary.ForeColor=teal;
  if(string.IsNullOrWhiteSpace(counts.Text)){summary.Text="示例　4 6 3 5";return;}
  try{var sizes=Counts.Read(counts.Text);summary.Text=sizes.Length+" 道大题，共 "+sizes.Sum()+" 小问";}
  catch(FormatException){summary.Text="请用空格或逗号分隔正整数";summary.ForeColor=Color.Firebrick;}
 }
 void Generate(){
  if(!g.EndEdit())return;
  var sizes=Counts.Read(counts.Text);
  if(rows.Count>0&& !keepRows.Checked&&MessageBox.Show(this,"重新生成会替换当前答题区。保留原有高度和分格时请取消并勾选「保留已有调整」。","重新生成",MessageBoxButtons.OKCancel,MessageBoxIcon.Question)!=DialogResult.OK)return;
  var v=Counts.Make(b,sizes,(int)heightBox.Value,keepRows.Checked);
  if(keepRows.Checked&&rows.Any(r=>!v.Rows.Contains(r))&&MessageBox.Show(this,"新题数会移除部分已有小问，继续吗？","调整题数",MessageBoxButtons.OKCancel,MessageBoxIcon.Question)!=DialogResult.OK)return;
  Set(v);RefreshView(true);
 }
 void SplitQuestion(){
  if(Id<0||Id>=rows.Count)throw new Exception("请选中要拆分的小问。");
  int i=Id;
  using(var box=new Form{Icon=Theme.AppIcon,Text="拆分 "+rows[i].No,ClientSize=new Size(360,137),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,Font=Font}){
   var n=new NumericUpDown{Left=143,Top=16,Minimum=2,Maximum=99,Value=2,Width=76};
   var demo=new Label{Left=16,Top=54,Width=330,Height=24};
   Action show=()=>demo.Text=rows[i].No+".1  至  "+rows[i].No+"."+n.Value+"，保留首问分格";
   n.ValueChanged+=(s,e)=>show();show();
   var ok=new Button{Text="确定拆分",DialogResult=DialogResult.OK,Top=87,Left=220,Width=116,Height=34};
   box.Controls.AddRange(new Control[]{new Label{Text="拆成几个小问",Left=16,Top=19,Width=119},n,demo,ok});box.AcceptButton=ok;
   if(box.ShowDialog(this)!=DialogResult.OK)return;
   var parts=Counts.Split(rows[i],(int)n.Value);
   if(parts.Any(p=>rows.Any(r=>r.No==p.No)))throw new Exception("拆分后的题号已存在，请检查。");
   backup=json.Serialize(b);busy=true;rows.RemoveAt(i);
   foreach(var r in parts)rows.Insert(i++,r);
   g.CurrentCell=g.Rows[i-parts.Count].Cells[0];busy=false;RefreshView(true);
  }
 }
}
