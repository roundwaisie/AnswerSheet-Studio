using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;

sealed class GridSurface:Panel {
 public GridSurface(){DoubleBuffered=true;ResizeRedraw=true;TabStop=true;}
}
sealed class GridEditor:ApplyDialog {
 internal CellLayout layout;

 readonly GridSurface pad=new GridSurface();
 readonly TextBox label=new TextBox(),quick=new TextBox(),start=new TextBox();
 readonly NumericUpDown nr=new NumericUpDown(),nc=new NumericUpDown(),height=new NumericUpDown();
 readonly ComboBox mode=new ComboBox();
 readonly Label status=new Label(),info=new Label();
 readonly Stack<CellLayout> history=new Stack<CellLayout>();
 List<AnswerCell> selected=new List<AnswerCell>();
 readonly Color ink=Theme.Ink,accent=Theme.Accent;
 bool syncing,selecting,dragX,editing;
 Point anchor;int boundary;CellLayout before;
 public int Millimeters{get{return (int)height.Value;}}
 public CellLayout Value{get{return layout;}}
 Label Note(string text,int x,int y,int w,int h=27){
  var l=new Label{Text=text,TextAlign=ContentAlignment.MiddleLeft};l.SetBounds(x,y,w,h);Controls.Add(l);return l;
 }
 Button ActionButton(string text,int x,int y,int w,Action action,bool primary=false){
  var b=new StudioButton{Text=text,FlatStyle=FlatStyle.Flat,BackColor=primary?accent:Theme.Soft,ForeColor=primary?Color.White:ink,Cursor=Cursors.Hand};
  b.FlatAppearance.BorderSize=0;b.SetBounds(x,y,w,33);Controls.Add(b);b.Click+=(s,e)=>Run(action);return b;
 }
 void Run(Action action){try{action();}catch(Exception ex){ShowInfo(ex.Message,true);}}
 void ShowInfo(string text,bool error=false){status.Text=text;status.ForeColor=error?Color.Firebrick:accent;}
 void Input(Control c,int x,int y,int w){c.SetBounds(x,y,w,28);Controls.Add(c);}
 void Num(NumericUpDown c,int x,int y,int min,int max,int val,int w=54){
  c.Minimum=min;c.Maximum=max;c.Value=val;Input(c,x,y,w);
 }
 public static string Preset(string name){
  switch(name){
   case "左右两格":return "|";
   case "左右三格":return "||";
   case "上下两格":return "/";
   case "四宫格":return "|/|";
   case "六宫格":return "||/||";
   case "九宫格":return "||/||/||";
   case "上分下合":return "|/";
   case "上合下分":return "/|";
   case "上三下二":return "||/|";
   case "竖向分行":return "//";
   default:return "";
  }
 }
 public GridEditor(Row row,int shown=0){Icon=Theme.AppIcon;

  layout=CellLayout.From(row).Copy();
  Text="编辑分格　·　"+row.No;Font=new Font("Microsoft YaHei UI",9.5f);ForeColor=ink;BackColor=Color.White;
  ClientSize=new Size(948,608);StartPosition=FormStartPosition.CenterParent;AutoScaleMode=AutoScaleMode.None;
  FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;
  Note("常用模板",18,12,150).Font=new Font(Font,FontStyle.Bold);
  string[] names={"普通留白","左右两格","左右三格","上下两格","四宫格","六宫格","九宫格","上分下合","上合下分","上三下二","竖向分行"};
  foreach(string name in names){
   string chosen=name;ActionButton(name,18,48+Array.IndexOf(names,name)*40,144,()=>ApplyText(Preset(chosen)));
  }
  Note("行",186,12,23);Num(nr,210,13,1,10,2);
  Note("列",274,12,23);Num(nc,299,13,1,10,2);
  ActionButton("重建网格",364,9,89,()=>Replace(CellLayout.Uniform((int)nr.Value,(int)nc.Value)));
  ActionButton("拆分所选",461,9,89,Split);
  ActionButton("合并选区",558,9,89,Merge);
  ActionButton("撤销",655,9,66,Undo);
  Note("高度 mm",749,12,78);Num(height,830,13,10,225,Math.Max(10,Math.Min(shown>0?shown:row.Height,225)),93);
  pad.SetBounds(186,57,737,272);pad.BackColor=Color.FromArgb(241,246,247);Controls.Add(pad);
  pad.Paint+=Draw;pad.MouseDown+=Down;pad.MouseMove+=MovePointer;pad.MouseUp+=Up;
  pad.MouseDoubleClick+=(s,e)=>{if(selected.Count==1){label.Focus();label.SelectAll();}};
  Note("当前标签",186,344,80);Input(label,269,345,378);
  info.SetBounds(663,341,260,32);info.TextAlign=ContentAlignment.MiddleRight;Controls.Add(info);
  label.TextChanged+=(s,e)=>{
   if(syncing||selected.Count!=1)return;
   if(!editing){Push(layout.Copy());editing=true;}
   selected[0].Text=label.Text;quick.Text=layout.Compact()??"";pad.Invalidate();
  };
  label.Leave+=(s,e)=>editing=false;
  label.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter&&selected.Count==1){
   e.SuppressKeyPress=true;var all=layout.Ordered().ToList();SelectOnly(all[(all.IndexOf(selected[0])+1)%all.Count]);label.SelectAll();}};
  Note("自动填充",186,389,80);
  mode.DropDownStyle=ComboBoxStyle.DropDownList;mode.Items.AddRange(new object[]{"A、B、C","(a)、(b)、(c)","①、②、③","反应 1、反应 2","1、2、3"});
  Input(mode,269,390,158);Note("起始",438,389,45);Input(start,484,390,54);
  mode.SelectedIndexChanged+=(s,e)=>start.Text=mode.SelectedIndex==0?"A":mode.SelectedIndex==1?"a":"1";mode.SelectedIndex=0;
  ActionButton("填充全部",552,385,107,()=>FillLabels(false));
  ActionButton("填充选区",668,385,107,()=>FillLabels(true));
  ActionButton("清空标签",784,385,139,()=>Change(()=>layout.Cells.ForEach(c=>c.Text="")));
  Note("快捷输入",186,433,80);Input(quick,269,435,506);
  ActionButton("套用输入",784,430,139,()=>ApplyText(quick.Text));
  quick.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;Run(()=>ApplyText(quick.Text));}};
  Note("A-F 自动排六格　·　用 | 分列、/ 换行，例如 A|B/C|D　·　不规则布局请直接在上方编辑",186,469,746).ForeColor=Color.SlateGray;
  status.SetBounds(18,505,906,37);status.TextAlign=ContentAlignment.MiddleLeft;Controls.Add(status);
  Note("Enter 跳到下一格　·　Ctrl + Shift + Enter 应用并继续",18,555,565,36);
  var cancel=ActionButton("取消",598,557,100,()=>DialogResult=DialogResult.Cancel);CancelButton=cancel;
  ActionButton("应用分格   Ctrl + Enter",708,557,215,Confirm,true);
  SelectOnly(layout.Ordered().First());
 }
 protected override void Confirm(){
  if(quick.Text!=(layout.Compact()??""))ApplyText(quick.Text);
  layout.Validate();
  height.Value=Math.Max(height.Value,layout.Minimum());
  DialogResult=DialogResult.OK;
 }
 void ApplyText(string text){
  var v=CellLayout.Parse(text);
  Replace(v);
 }
 void Push(CellLayout old){history.Push(old);editing=false;}
 void Replace(CellLayout v){
  v.Validate();Push(layout);layout=v;
  var groups=v.Ordered().GroupBy(c=>c.T).ToList();
  if(groups.Count<=10&&groups.All(g=>g.Count()==groups[0].Count())){
   nr.Value=groups.Count;nc.Value=groups[0].Count();
  }
  SelectOnly(layout.Ordered().First());
 }
 void Undo(){if(history.Count==0){ShowInfo("没有可撤销的修改。");return;}layout=history.Pop();SelectOnly(layout.Ordered().First());}
 void Change(Action edit){
  var copy=layout.Copy();
  try{edit();layout.Validate();Push(copy);}
  catch{layout=copy;SelectOnly(layout.Ordered().First());throw;}
  SelectOnly(layout.Ordered().First());
 }
 void Split(){
  if(selected.Count!=1)throw new Exception("请单击一个格子，再按上方行列数拆分。");
  var target=selected[0];Change(()=>layout.Split(target,(int)nr.Value,(int)nc.Value));
 }
 void Merge(){
  var cells=selected.ToList();Change(()=>layout.Merge(cells));
 }
 void FillLabels(bool only){
  int number;string t=start.Text.Trim().ToUpperInvariant();
  if(mode.SelectedIndex<2&&t.Length==1&&t[0]>='A'&&t[0]<='Z')number=t[0]-'A'+1;
  else if(!int.TryParse(t,out number)||number<1||number>9999)throw new Exception("起始值请输入字母或正整数。");
  var cells=layout.Ordered().Where(c=>!only||selected.Contains(c)).ToList();
  if(cells.Count==0)throw new Exception("请先选择格子。");
  Change(()=>{foreach(var c in cells)c.Text=CellLayout.Label(mode.SelectedIndex,number++);});
 }
 void SelectOnly(AnswerCell c){selected=new List<AnswerCell>{c};UpdateSelection();}
 void UpdateSelection(){
  syncing=true;editing=false;label.Enabled=selected.Count==1;
  label.Text=label.Enabled?selected[0].Text:"";quick.Text=layout.Compact()??"";syncing=false;
  info.Text="选中 "+selected.Count+" 格　/　共 "+layout.Cells.Count+" 格";
  int min=layout.Minimum();
  ShowInfo(min>height.Value?"当前分格需要至少 "+min+" mm，应用时会自动增加高度。":"可点击格子修改标签，模板会替换当前布局，误操作可撤销。");
  pad.Invalidate();
 }
 RectangleF BoundsOf(AnswerCell c){return c.Rect(12,12,pad.Width-24,pad.Height-24);}
 void Draw(object sender,PaintEventArgs e){
  var d=e.Graphics;
  using(var border=new Pen(Color.FromArgb(96,124,139)))using(var focus=new Pen(accent,2))
  using(var f=new Font("Microsoft YaHei UI",11))using(var bg=new SolidBrush(Color.FromArgb(216,243,237))){
   foreach(var c in layout.Cells){
    var r=BoundsOf(c);d.FillRectangle(selected.Contains(c)?bg:Brushes.White,r);
    d.DrawRectangle(border,r.X,r.Y,r.Width,r.Height);
    r.Inflate(-5,-4);if(r.Width>0&&r.Height>0)d.DrawString(c.Text??"",f,Brushes.Black,r);
   }
   foreach(var c in selected){var r=BoundsOf(c);d.DrawRectangle(focus,r.X,r.Y,r.Width,r.Height);}
  }
 }
 int Edge(Point p,out bool vertical){
  vertical=false;
  foreach(var c in layout.Cells){var r=BoundsOf(c);
   if(c.R<CellLayout.Unit&&Math.Abs(r.Right-p.X)<4&&p.Y>=r.Top&&p.Y<=r.Bottom){vertical=true;return c.R;}
   if(c.B<CellLayout.Unit&&Math.Abs(r.Bottom-p.Y)<4&&p.X>=r.Left&&p.X<=r.Right)return c.B;
  }return 0;
 }
 void Down(object s,MouseEventArgs e){
  if(e.Button!=MouseButtons.Left)return;pad.Focus();anchor=e.Location;
  boundary=Edge(anchor,out dragX);
  if(boundary!=0){before=layout.Copy();pad.Capture=true;return;}
  var c=layout.Cells.FirstOrDefault(cell=>BoundsOf(cell).Contains(anchor));
  if(c==null)return;
  if((ModifierKeys&Keys.Control)!=0){if(selected.Contains(c))selected.Remove(c);else selected.Add(c);UpdateSelection();return;}
  selecting=true;pad.Capture=true;SelectOnly(c);
 }
 void MovePointer(object s,MouseEventArgs e){
  if(boundary!=0){
   int value=dragX?(e.X-12)*CellLayout.Unit/(pad.Width-24):(e.Y-12)*CellLayout.Unit/(pad.Height-24);
   int min=CellLayout.Unit/20;
   int[] edges=before.Cells.SelectMany(c=>dragX?new[]{c.L,c.R}:new[]{c.T,c.B}).Distinct().OrderBy(x=>x).ToArray();
   int k=Array.IndexOf(edges,boundary);
   int low=edges[k-1]+min,high=edges[k+1]-min;
   if(low>high)return;
   value=Math.Max(low,Math.Min(high,value));
   for(int i=0;i<layout.Cells.Count;i++){
    var old=before.Cells[i];var c=layout.Cells[i];
    if(dragX){if(old.L==boundary)c.L=value;if(old.R==boundary)c.R=value;}
    else{if(old.T==boundary)c.T=value;if(old.B==boundary)c.B=value;}
   }
   pad.Invalidate();return;
  }
  if(selecting){
   var area=new Rectangle(Math.Min(anchor.X,e.X),Math.Min(anchor.Y,e.Y),Math.Abs(anchor.X-e.X)+1,Math.Abs(anchor.Y-e.Y)+1);
   selected=layout.Cells.Where(c=>BoundsOf(c).IntersectsWith(area)).ToList();UpdateSelection();return;
  }
  bool vertical;pad.Cursor=Edge(e.Location,out vertical)==0?Cursors.Hand:vertical?Cursors.VSplit:Cursors.HSplit;
 }
 void Up(object s,MouseEventArgs e){
  if(boundary!=0){Push(before);boundary=0;UpdateSelection();}
  selecting=false;pad.Capture=false;
 }
}

