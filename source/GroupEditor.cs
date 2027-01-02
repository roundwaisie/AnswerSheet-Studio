using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Web.Script.Serialization;

sealed class GroupEditor:ApplyDialog{
 readonly GridSurface preview=new GridSurface();
 readonly ComboBox active=new ComboBox(),main=new ComboBox();
 readonly NumericUpDown ratio=new NumericUpDown(),height=new NumericUpDown();
 readonly Label ratioTitle=new Label(),notice=new Label(),mainTitle=new Label();
 readonly Color ink=Theme.Ink,accent=Theme.Accent;
 readonly string[] ids;
 readonly FlowLayoutPanel styles=new FlowLayoutPanel();
 readonly Row value;
 public Row Value{get{return value;}}
 const int full=10052;
 Label Caption(string text,int x,int y,int w){
  var c=new Label{Text=text,TextAlign=ContentAlignment.MiddleLeft};Place(c,x,y,w,30);return c;
 }
 void Place(Control c,int x,int y,int w,int h){Controls.Add(c);c.SetBounds(x,y,w,h);}
 Button ButtonFor(string text,Action click,bool primary=false){
  var b=new StudioButton{Text=text,Height=34,Width=112,BackColor=primary?accent:Theme.Soft,ForeColor=primary?Color.White:ink,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
  b.FlatAppearance.BorderSize=0;
  b.Click+=(s,e)=>{try{click();}catch(Exception ex){MessageBox.Show(this,ex.Message,"并排模板");}};return b;
 }
 public GroupEditor(Row source,int focus=0,int shown=0){Icon=Theme.AppIcon;
  var serializer=new JavaScriptSerializer();
  value=serializer.Deserialize<Row>(serializer.Serialize(source));if(shown>0)value.Height=shown;ids=value.No.Split('|');value.Panels=value.GetPanels();
  Text="并排模板　·　"+string.Join("  /  ",ids);Font=new Font("Microsoft YaHei UI",9.5f);ForeColor=ink;BackColor=Color.White;
  ClientSize=new Size(922,593);FormBorderStyle=FormBorderStyle.FixedDialog;AutoScaleMode=AutoScaleMode.None;MaximizeBox=MinimizeBox=false;StartPosition=FormStartPosition.CenterParent;
  Caption("整组排版",18,8,117).Font=new Font(Font,FontStyle.Bold);
  Place(styles,15,42,892,42);
  string[] names=ids.Length==2?new[]{"等宽并排","左侧较宽","右侧较宽","上下两问"}:ids.Length==3?new[]{"等宽并排","右侧较宽","左一右二","左二右一","上一下二","上二下一"}:new[]{"等宽并排"};
  foreach(string name in names){string style=name;styles.Controls.Add(ButtonFor(name,()=>Choose(style)));}
  mainTitle=Caption("通高 / 通栏题",18,89,102);Place(main,122,91,145,30);
  main.DropDownStyle=ComboBoxStyle.DropDownList;main.Items.AddRange(ids);main.SelectedIndex=Math.Max(0,Math.Min(ids.Length-1,value.MainPanel));
  ratioTitle=Caption("占比 %",296,89,106);
  ratio.Minimum=30;ratio.Maximum=70;ratio.Value=value.Ratio==0?(value.PatternName()=="上下两问"?50:60):value.Ratio;
  Place(ratio,405,91,74,28);
  Caption("整组高度 mm",658,89,113);height.Minimum=10;height.Maximum=225;height.Value=value.Height;Place(height,775,91,126,28);
  main.SelectedIndexChanged+=(s,e)=>{value.MainPanel=main.SelectedIndex;Sync();};
  ratio.ValueChanged+=(s,e)=>{value.Ratio=(int)ratio.Value;Sync();};
  height.ValueChanged+=(s,e)=>{value.Height=(int)height.Value;Sync();};
  Place(preview,18,136,883,226);preview.BackColor=Color.FromArgb(240,246,247);preview.Cursor=Cursors.Hand;
  preview.Paint+=(s,e)=>{
   using(var p=new Pen(ink))using(var f=new Font("Times New Roman",10.5f,FontStyle.Bold))
   using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
    value.DrawGroup(e.Graphics,p,f,Font,fmt,9,9,preview.Width-18,preview.Height-18,full,active.SelectedIndex);
  };
  preview.MouseClick+=(s,e)=>{
   int x=(e.X-9)*full/(preview.Width-18),y=(e.Y-9)*CellLayout.Unit/(preview.Height-18);
   var q=value.Positions(full).FirstOrDefault(c=>x>=c.L&&x<c.R&&y>=c.T&&y<c.B);
   if(q!=null)active.SelectedIndex=q.Index;
  };
  preview.MouseDoubleClick+=(s,e)=>EditActive();
  Caption("当前小问",18,374,83);Place(active,100,376,150,28);active.DropDownStyle=ComboBoxStyle.DropDownList;active.Items.AddRange(ids);
  active.SelectedIndex=Math.Max(0,Math.Min(ids.Length-1,focus));active.SelectedIndexChanged+=(s,e)=>preview.Invalidate();
  Place(ButtonFor("编辑分格与标签",EditActive,true),263,371,149,34);
  Caption("点击上方区域选题，双击可进入完整分格编辑器。",433,374,465);
  var bar=new FlowLayoutPanel();Place(bar,15,417,889,48);
  foreach(var item in new[]{"普通留白","左右两格","上下两格","四宫格","六宫格","竖向分行"}){
   string name=item;bar.Controls.Add(ButtonFor(name,()=>{value.Panels[active.SelectedIndex]=CellLayout.Parse(GridEditor.Preset(name));Sync();}));
  }
  Place(notice,18,466,880,40);notice.ForeColor=accent;
  Caption("Ctrl + Shift + Enter 应用整组并继续编辑下一行。",18,529,567);
  var cancel=ButtonFor("取消",()=>DialogResult=DialogResult.Cancel);Place(cancel,579,527,104,36);CancelButton=cancel;
  Place(ButtonFor("应用整组   Ctrl + Enter",Confirm,true),693,527,209,36);
  Sync();
 }
 void Choose(string name){
  value.Pattern=name;value.WideLast=ids.Length==3&&name=="右侧较宽";
  ratio.Value=name=="上下两问"?50:60;value.Ratio=(int)ratio.Value;Sync();
 }
 void Sync(){
  string name=value.PatternName();
  foreach(Button btn in styles.Controls){bool on=btn.Text==name;btn.BackColor=on?accent:Theme.Soft;btn.ForeColor=on?Color.White:ink;}
  bool spanning=ids.Length==3&&name!="等宽并排"&&name!="右侧较宽";
  main.Visible=mainTitle.Visible=spanning;ratio.Visible=ratioTitle.Visible=spanning||ids.Length==2&&name!="等宽并排";
  ratioTitle.Text=ids.Length==3?"主问占比 %":name=="上下两问"?"上方占比 %":"指定侧占比 %";
  int min=value.Required();
  notice.Text=min>225?"该布局超出最大高度，请减少分格行数。":min>value.Height?"为保证每格至少 10 mm，应用后整组高度将增至 "+min+" mm。":"当前布局　"+name+"　·　每问可独立分格，切换布局时保留各问内容。";
  preview.Invalidate();
 }
 void EditActive(){
  int i=active.SelectedIndex;var pos=value.Positions(full)[i];
  var row=new Row{No=ids[i],Height=Math.Max(10,value.Height*(pos.B-pos.T)/CellLayout.Unit)};
  row.SetLayout(value.Panels[i]);
  using(var editor=new GridEditor(row)){
   if(((Desk)Owner).WithReader(editor,this)!=DialogResult.OK)return;
   value.Panels[i]=editor.Value.Copy();
   int needed=(int)Math.Ceiling((double)editor.Millimeters*CellLayout.Unit/(pos.B-pos.T));
   if(needed<=225&&editor.Millimeters!=row.Height)height.Value=needed;
   if(editor.ContinueEditing&&i+1<ids.Length){active.SelectedIndex=i+1;BeginInvoke((Action)EditActive);}
   Sync();
  }
 }
 protected override void Confirm(){
  if(value.Required()>225)throw new Exception("分格所需高度超过 225 mm，请减少分格行数。");
  value.Height=Math.Max(value.Height,value.Required());value.UpdateSummary();DialogResult=DialogResult.OK;
 }
}
