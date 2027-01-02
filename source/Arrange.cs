using System;
using System.Windows.Forms;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;

partial class Desk{
 readonly NumericUpDown target=new NumericUpDown{Minimum=0,Maximum=3001,Width=65};
 readonly ComboBox sizing=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=78};
 readonly Dictionary<Row,RectangleF> hits=new Dictionary<Row,RectangleF>();
 Row brush,drag;bool brushHeight,brushGrid,syncSize;
 float zoom,baseY;int dragHeight,desired,dragStart;
 Button brushButton;
 string NextNumber(string major){
  var numbers=rows.SelectMany(r=>r.No.Split('|')).Where(x=>x.StartsWith(major+".")).Select(x=>x.Split('.')[1]);
  int n=0;foreach(string s in numbers){int j;if(int.TryParse(s,out j))n=Math.Max(n,j);}
  return major+"."+(n+1);
 }
 void Toolbar(){
  var bar=Bar(this,49);bar.BackColor=Theme.Soft;L(bar,"题目排版",108);
  Btn(bar,"两问并排",()=>Join(2,false));Btn(bar,"三问并排",()=>Join(3,true));
  Btn(bar,"三等分",()=>Join(3,false));Btn(bar,"分行",Unjoin);
  L(bar,"高度模式",68);sizing.Items.AddRange(new object[]{"弹性","固定","填满"});sizing.SelectedIndex=0;
  sizing.Margin=new Padding(1,6,8,0);bar.Controls.Add(sizing);
  sizing.SelectedIndexChanged+=(s,e)=>{if(syncSize||busy||Id<0||Id>=rows.Count)return;backup=json.Serialize(b);rows[Id].Sizing=sizing.Text;RefreshView(true);};
  Btn(bar,"格式刷 ▾",BrushMenu);brushButton=(Button)bar.Controls[bar.Controls.Count-1];
  L(bar,"总页数",53);target.Margin=new Padding(2,6,4,0);bar.Controls.Add(target);
  L(bar,"0 自动 · 包含卷头",151);
  target.ValueChanged+=(s,e)=>{if(!busy&&b!=null){backup=json.Serialize(b);b.Target=(int)target.Value;RefreshView(true);}};
  g.CellClick+=(s,e)=>{if(e.RowIndex>=0&&brush!=null)Safe(()=>PaintFormat(e.RowIndex));};
  canvas.MouseDown+=PreviewDown;canvas.MouseMove+=PreviewMove;canvas.MouseUp+=PreviewUp;
  canvas.MouseDoubleClick+=(s,e)=>{if(e.Button!=MouseButtons.Left||brush!=null)return;var r=Hit(e.Location);if(r!=null){drag=null;FocusRow(r);if(r.No.Contains("|")){var z=hits[r];var item=r.Positions(10000).FirstOrDefault(q=>q.Box(z.X,z.Y,z.Width,z.Height,10000).Contains(e.Location));Safe(()=>OpenGroup(item==null?0:item.Index));}else EditCells();}};
  canvas.MouseLeave+=(s,e)=>{if(drag==null)canvas.Cursor=Cursors.Default;};
  KeyPreview=true;KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape){StopBrush();drag=null;canvas.Capture=false;canvas.Invalidate();}};
 }
 void Safe(Action act){try{act();}catch(Exception ex){MessageBox.Show(this,ex.Message,"答题卡工坊");}}
 void CommitRows(int at,int remove,List<Row> add){
  backup=json.Serialize(b);busy=true;
  try{
   for(int j=0;j<remove;j++)rows.RemoveAt(at);
   for(int j=0;j<add.Count;j++)rows.Insert(at+j,add[j]);
   g.CurrentCell=g.Rows[at].Cells[0];
  }finally{busy=false;}
  RefreshView(true);
 }
 void Join(int n,bool wide){
  int at=Id;if(at<0||at>=rows.Count)throw new Exception("请选中要并排的第一问。");
  var first=rows[at];
  if(n==first.No.Split('|').Length){
   backup=json.Serialize(b);first.WideLast=wide;first.Pattern=null;first.Ratio=0;first.UpdateSummary();rows.ResetItem(at);RefreshView(true);return;
  }
  var take=rows.Skip(at).Take(n).ToList();
  if(take.Count!=n||take.Any(r=>r.Major()!=first.Major()))throw new Exception("请从同一大题的连续 "+n+" 问中选择第一问。");
  if(take.Any(r=>r.No.Contains("|")))
   throw new Exception("请先把已并排的题目分行，再重新组合。");
  if(take.Skip(1).Any(r=>r.Break||!string.IsNullOrWhiteSpace(r.Mark)||!string.IsNullOrWhiteSpace(r.Percent)))throw new Exception("后续小问含分页或分值，请先取消分页并将分值移到大题首行。");
  if(take.Any(r=>r.Sizing=="固定"&&r.Height!=take.Max(v=>v.Height)))throw new Exception("有固定高度的小问较矮，请先统一高度或改为弹性。");
  var combined=new Row{No=string.Join("|",take.Select(r=>r.No)),Height=take.Max(r=>r.Height),Break=first.Break,Mark=first.Mark,Percent=first.Percent,
   Grid=string.Join("|",take.Select(r=>r.Grid??"")),WideLast=wide,Sizing=take.Any(r=>r.Sizing=="固定")?"固定":take.Any(r=>r.Sizing=="填满")?"填满":"弹性"};
  combined.Panels=take.Select(r=>CellLayout.From(r).Copy()).ToArray();combined.UpdateSummary();
  CommitRows(at,n,new List<Row>{combined});
 }
 void Unjoin(){
  int at=Id;if(at<0||at>=rows.Count)return;
  var r=rows[at];var ids=r.No.Split('|');if(ids.Length<2)throw new Exception("请选中已并排的小问。");
  var layouts=r.GetPanels();var slots=r.Positions(10000);
  CommitRows(at,1,ids.Select((v,i)=>{
   var q=slots[i];
   var single=new Row{No=v,Height=Math.Max(10,r.Height*(q.B-q.T)/CellLayout.Unit),Break=i==0&&r.Break,Mark=i==0?r.Mark:null,Percent=i==0?r.Percent:null,Sizing=r.Sizing};
   single.SetLayout(layouts[i]);return single;
  }).ToList());
 }
 void OpenGroup(int focus){
  if(Id<0||Id>=rows.Count||!rows[Id].No.Contains("|"))throw new Exception("请先组合两问或三问，再双击该行的分格标签。");
  EditSequence(focus);
 }
 void BrushMenu(){
  if(brush!=null){StopBrush();return;}
  if(Id<0||Id>=rows.Count)return;
  var menu=new ContextMenuStrip();
  menu.Items.Add("高度、分格与标签",null,(s,e)=>StartBrush(true,true));
  menu.Items.Add("只刷高度和模式",null,(s,e)=>StartBrush(true,false));
  menu.Items.Add("只刷分格和标签",null,(s,e)=>StartBrush(false,true));
  menu.Show(brushButton,0,brushButton.Height);
 }
 void StartBrush(bool h,bool layout){
  brush=json.Deserialize<Row>(json.Serialize(rows[Id]));brushHeight=h;brushGrid=layout;
  brushButton.Text="停止刷";brushButton.BackColor=teal;brushButton.ForeColor=Color.White;RefreshView();
 }
 void StopBrush(){brush=null;brushButton.Text="格式刷 ▾";brushButton.BackColor=Color.White;brushButton.ForeColor=ink;if(!busy)RefreshView();}
 void PaintFormat(int i){
  if(brush==null||i<0)return;
  var dest=rows[i];
  if(brushGrid&&dest.No.Split('|').Length!=brush.No.Split('|').Length)throw new Exception("并排问数不同，请改用「只刷高度和模式」。");
  var tmp=json.Deserialize<Row>(json.Serialize(dest));
  if(brushGrid){tmp.Layout=brush.Layout==null?null:brush.Layout.Copy();tmp.Grid=brush.Grid;tmp.WideLast=brush.WideLast;tmp.Pattern=brush.Pattern;tmp.Ratio=brush.Ratio;tmp.MainPanel=brush.MainPanel;tmp.Panels=brush.Panels==null?null:brush.Panels.Select(q=>q.Copy()).ToArray();}
  if(brushHeight){tmp.Height=brush.Height;tmp.Sizing=brush.Sizing;}
  int min=tmp.Required();
  if(tmp.Height<min)throw new Exception("此分格高度至少需要 "+min+" mm，请先调高。");
  backup=json.Serialize(b);rows[i]=tmp;RefreshView(true);
 }
 void Track(Block block,float x,float y,float width){
  hits[block.R]=new RectangleF((canvas.Width-210*(b.A3?2:1)*zoom)/2+x*zoom,10+y*zoom,width*zoom,block.H*zoom);
 }
 Row Hit(Point p){return hits.FirstOrDefault(pair=>pair.Value.Contains(p)).Key;}
 Row Near(Point p){return hits.FirstOrDefault(pair=>p.X>=pair.Value.Left&&p.X<=pair.Value.Right&&Math.Abs(p.Y-pair.Value.Bottom)<=3).Key;}
 void FocusRow(Row r){
  int i=rows.IndexOf(r);if(i<0)return;
  g.CurrentCell=g.Rows[i].Cells[0];RefreshView(true);
 }
 void PreviewDown(object s,MouseEventArgs e){
  if(pages==null||!g.EndEdit())return;
  var edge=Near(e.Location);var r=brush==null?edge??Hit(e.Location):Hit(e.Location);
  if(r==null)return;
  var bounds=hits[r];FocusRow(r);
  if(e.Button==MouseButtons.Right){
   var m=new ContextMenuStrip();m.Items.Add("编辑分格",null,(o,ev)=>EditCells());
   m.Items.Add("与下一问并排",null,(o,ev)=>Safe(()=>Join(2,false)));
   m.Items.Add("三问并排（右侧较宽）",null,(o,ev)=>Safe(()=>Join(3,true)));
   if(r.No.Contains("|"))m.Items.Add("并排模板",null,(o,ev)=>Safe(()=>OpenGroup(0)));
   m.Items.Add("恢复分行",null,(o,ev)=>Safe(Unjoin));
   m.Items.Add("复制格式",null,(o,ev)=>StartBrush(true,true));
   m.Items.Add(r.Break?"取消另起页":"另起页",null,(o,ev)=>{backup=json.Serialize(b);r.Break=!r.Break;rows.ResetItem(rows.IndexOf(r));RefreshView(true);});
   m.Show(canvas,e.Location);return;
  }
  if(brush!=null){Safe(()=>PaintFormat(rows.IndexOf(r)));return;}
  if(edge!=null&&e.Button==MouseButtons.Left&&e.Clicks==1){
   drag=r;dragStart=e.Y;dragHeight=desired=(int)Math.Round(bounds.Height/zoom);baseY=bounds.Top;canvas.Capture=true;
  }
 }
 void PreviewMove(object s,MouseEventArgs e){
  if(drag==null){canvas.Cursor=brush!=null?Cursors.Cross:Near(e.Location)!=null?Cursors.SizeNS:Hit(e.Location)!=null?Cursors.Hand:Cursors.Default;return;}
  int min=drag.Required();
  desired=Math.Max(min,Math.Min(225,dragHeight+(int)Math.Round((e.Y-dragStart)/zoom)));
  msg.Text="松开固定 "+drag.No+" 高度为 "+desired+" mm　·　Esc 取消";canvas.Invalidate();
 }
 void PreviewUp(object s,MouseEventArgs e){
  if(drag==null)return;
  var r=drag;drag=null;canvas.Capture=false;
  if(Math.Abs(e.Y-dragStart)>2){
   backup=json.Serialize(b);r.Height=desired;r.Sizing="固定";rows.ResetItem(rows.IndexOf(r));
  }
  RefreshView(true);
 }
 void Guide(Graphics d){
  if(drag==null||!hits.ContainsKey(drag))return;
  var rect=hits[drag];var state=d.Save();d.ResetTransform();
  float bottom=baseY+desired*zoom;
  using(var pen=new Pen(teal,2))d.DrawRectangle(pen,rect.Left,baseY,rect.Width,desired*zoom);
  var at=canvas.PointToClient(Cursor.Position);
  var label=new Rectangle(Math.Max(0,Math.Min(canvas.Width-85,at.X+12)),Math.Max(0,Math.Min(canvas.Height-28,(int)bottom-30)),82,26);
  Theme.Box(d,label,teal,6);Theme.Center(d,desired.ToString("F1")+" mm",Font,Color.White,label);
  d.Restore(state);
 }
}
