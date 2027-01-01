using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using System.Linq;

using System.Web.Script.Serialization;
partial class Desk:Form{
 Book b; BindingList<Row> rows;DataGridView g=new StudioGrid();TextBox title=new TextBox();CheckBox cover=new CheckBox(),a3=new CheckBox(),fill=new CheckBox();
 Label msg=new Label(),page=new Label(),hint=new Label();PictureBox canvas=new PictureBox();int pos;bool busy;string backup;
 List<List<Block>> pages;Color ink=Theme.Ink,teal=Theme.Accent;
 JavaScriptSerializer json=new JavaScriptSerializer(){MaxJsonLength=12000000};
 FlowLayoutPanel Bar(Control parent,int height){var f=new FlowLayoutPanel{Height=height,Dock=DockStyle.Top,Padding=new Padding(14,5,0,0),WrapContents=false,BackColor=Color.White};f.Paint+=(s,e)=>{if(f.BackColor!=Theme.Navy)using(var line=new Pen(Theme.Line))e.Graphics.DrawLine(line,0,f.Height-1,f.Width,f.Height-1);};parent.Controls.Add(f);return f;}
 void Btn(Control p,string name,Action action,bool active=false){bool dark=p.BackColor==Theme.Navy;
 var q=new StudioButton{Text=name,Height=dark?35:32,Width=(dark?29:21)+name.Length*14,BackColor=active?(dark?Color.FromArgb(0,132,119):teal):(dark?Theme.Navy:p.BackColor==Theme.Soft?Color.White:Theme.Soft),ForeColor=active||dark?Color.White:name=="删除"?Color.FromArgb(161,55,62):ink};
 if(name=="使用教程"){q.ForeColor=Color.FromArgb(157,238,221);q.BackColor=Color.FromArgb(35,66,83);}
 q.Click+=(s,e)=>{try{if(!g.EndEdit())return;action();}catch(Exception ex){MessageBox.Show(ex.Message,"答题卡工坊");}};p.Controls.Add(q);}
 Label L(Control p,string t,int w){var l=new Label{Text=t,Width=w,Height=34,TextAlign=ContentAlignment.MiddleLeft};p.Controls.Add(l);return l;}
 public Desk(){Icon=Theme.AppIcon;
 Text="答题卡工坊   /   化学竞赛 · 离线版 2.0";Font=new Font("Microsoft YaHei UI",9.5f);ForeColor=ink;BackColor=Color.White;StartPosition=FormStartPosition.CenterScreen;MinimumSize=new Size(1040,670);Size=new Size(1260,830);AutoScaleMode=AutoScaleMode.None;
 var split=new SplitContainer{Dock=DockStyle.Fill,Width=1200,SplitterDistance=665,SplitterWidth=4,BackColor=Color.FromArgb(217,227,230)};Controls.Add(split);
 var left=split.Panel1;var right=split.Panel2;
 g.Dock=DockStyle.Fill;left.Controls.Add(g);g.AutoGenerateColumns=false;g.AllowUserToAddRows=g.AllowUserToDeleteRows=false;g.RowHeadersVisible=false;g.MultiSelect=false;g.SelectionMode=DataGridViewSelectionMode.FullRowSelect;g.BackgroundColor=Color.White;g.BorderStyle=BorderStyle.None;g.GridColor=Color.FromArgb(220,229,231);g.RowTemplate.Height=34;g.ColumnHeadersHeight=36;g.EnableHeadersVisualStyles=false;g.ColumnHeadersDefaultCellStyle.BackColor=ink;g.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;g.DefaultCellStyle.SelectionBackColor=Color.FromArgb(195,235,224);g.DefaultCellStyle.SelectionForeColor=ink;g.AlternatingRowsDefaultCellStyle.BackColor=Color.FromArgb(246,249,249);
 string[] labels={"题号","高 mm","分格标签","另起页","大题分","占比 %"};string[] keys={"No","Height","Grid","Break","Mark","Percent"};int[] widths={110,76,175,75,74,72};
 for(int i=0;i<6;i++){DataGridViewColumn c=i==3?(DataGridViewColumn)new DataGridViewCheckBoxColumn():new DataGridViewTextBoxColumn();c.HeaderText=labels[i];c.DataPropertyName=keys[i];c.Width=widths[i];c.SortMode=DataGridViewColumnSortMode.NotSortable;if(i==2)c.AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill;g.Columns.Add(c);}
 StyleGrid();g.Columns[2].ReadOnly=true;g.Columns[2].ToolTipText="双击打开分格编辑器，按 Enter 也可以打开。";g.Columns[2].DefaultCellStyle.ForeColor=teal;
 g.CellDoubleClick+=(s,e)=>{if(e.ColumnIndex==2&&e.RowIndex>=0)EditCells();};
 g.KeyDown+=(s,e)=>{if(g.CurrentCell!=null&&g.CurrentCell.ColumnIndex==2&&(e.KeyCode==Keys.F2||e.KeyCode==Keys.Enter)){e.SuppressKeyPress=true;EditCells();}};
 g.DataError+=(s,e)=>{e.ThrowException=false;msg.Text="高度请输入整数毫米。";};
 g.CellBeginEdit+=(s,e)=>{if(!busy)backup=json.Serialize(b);};g.CurrentCellDirtyStateChanged+=(s,e)=>{if(g.IsCurrentCellDirty&&g.CurrentCell is DataGridViewCheckBoxCell)g.CommitEdit(DataGridViewDataErrorContexts.Commit);};
 g.CellValueChanged+=(s,e)=>RefreshView(true);g.SelectionChanged+=(s,e)=>RefreshView(true);
 hint.Dock=DockStyle.Bottom;hint.Height=61;hint.Padding=new Padding(12);hint.ForeColor=Theme.Muted;hint.BackColor=Theme.Soft;hint.AutoEllipsis=true;left.Controls.Add(hint);
 var edits=Bar(left,48);Btn(edits,"编辑分格",EditCells,true);Btn(edits,"插入",()=>EditRow(0));Btn(edits,"续答",()=>EditRow(2));Btn(edits,"删除",()=>EditRow(3));Btn(edits,"上移",()=>EditRow(-1));Btn(edits,"下移",()=>EditRow(1));Btn(edits,"拆分小问",SplitQuestion);Btn(edits,"撤回",()=>{if(backup!=null){var old=json.Deserialize<Book>(backup);Set(old);}});
 canvas.BackColor=Theme.Paper;canvas.Dock=DockStyle.Fill;right.Controls.Add(canvas);canvas.Paint+=PaintPage;canvas.Resize+=(s,e)=>canvas.Invalidate();
 var nav=Bar(right,48);L(nav,"答卷预览",85).Font=new Font(Font,FontStyle.Bold);Btn(nav,"上一页",()=>{pos--;RefreshView();});page=L(nav,"",105);page.TextAlign=ContentAlignment.MiddleCenter;Btn(nav,"下一页",()=>{pos++;RefreshView();});
 Toolbar();CountBar();
 var info=Bar(this,46);L(info,"答卷标题",108);title.Width=326;title.Margin=new Padding(2,7,16,0);info.Controls.Add(title);title.TextChanged+=(s,e)=>RefreshView();
 foreach(var c in new[]{cover,a3,fill}){c.AutoSize=true;c.Margin=new Padding(6,10,8,0);info.Controls.Add(c);c.CheckedChanged+=(s,e)=>RefreshView();}
 cover.Text="卷头与密封线";a3.Text="A3 横向双栏";fill.Text="适当填满页面";
 var top=Bar(this,61);Brand(top);Btn(top,"新建答卷",()=>{Set(new Book());counts.Focus();});Btn(top,"模拟卷示例",()=>{Set(Book.Sample());});Btn(top,"注意事项",Notes);Btn(top,"打开方案",Open);Btn(top,"保存方案",()=>Save(false));Btn(top,"导出 Word",()=>Save(true),true);Btn(top,"使用教程",ShowTutorial);FinishTop(top);
 msg.Height=36;msg.Padding=new Padding(12,0,0,0);msg.Dock=DockStyle.Bottom;msg.TextAlign=ContentAlignment.MiddleLeft;msg.BackColor=Theme.Navy;msg.ForeColor=Color.FromArgb(216,237,239);Controls.Add(msg);
 Set(new Book());Shown+=(s,e)=>counts.Focus();
 }
 int Id{get{return g.CurrentRow==null?-1:g.CurrentRow.Index;}}
 void Set(Book v){if(b!=null)backup=json.Serialize(b);busy=true;StopBrush();drag=null;b=v;target.Value=v.Target;title.Text=v.Title;cover.Checked=v.Cover;a3.Checked=v.A3;fill.Checked=v.Fill;rows=new BindingList<Row>(b.Rows);g.DataSource=rows;pos=0;
 counts.Text=string.Join(" ",v.Rows.SelectMany(r=>r.No.Split('|')).Select(no=>System.Text.RegularExpressions.Regex.Match(no,@"^\d+\.\d+").Value).Where(no=>no.Length>0).Distinct().GroupBy(no=>no.Split('.')[0]).Select(group=>group.Count()));
 keepRows.Checked=keepRows.Enabled=rows.Count>0;
 busy=false;RefreshView();}
 void EditCells(){
  if(Id<0||Id>=rows.Count){msg.Text="请先生成答题卡，再选择需要分格的小问。";return;}
  try{
   int i=Id;var row=rows[i];
   if(row.No.Contains("|")){OpenGroup(0);return;}
   using(var editor=new GridEditor(row)){
    if(editor.ShowDialog(this)!=DialogResult.OK)return;
    backup=json.Serialize(b);
    row.Height=editor.Millimeters;row.SetLayout(editor.Value);
    rows.ResetItem(i);RefreshView(true);
   }
  }catch(Exception ex){MessageBox.Show(this,ex.Message,"编辑分格");}
 }
 void EditRow(int k){backup=json.Serialize(b);int i=Id;if(i<0)i=0;busy=true;
 if(k==0||k==2){var r=new Row{No=rows.Count==0?"1.1":k==2?rows[i].No:NextNumber(rows[i].Major()),Height=k==2&&rows.Count>0?rows[i].Height:(int)heightBox.Value,Break=k==2};i=Math.Min(i+1,rows.Count);rows.Insert(i,r);}
 else if(rows.Count>0){if(k==3){rows.RemoveAt(i);i=Math.Min(i,rows.Count-1);}else if(i+k>=0&&i+k<rows.Count){var r=rows[i];rows.RemoveAt(i);i+=k;rows.Insert(i,r);}}
 if(i>=0&&rows.Count>0)g.CurrentCell=g.Rows[i].Cells[0];busy=false;RefreshView(true);}
 void RefreshView(bool follow=false){
 if(busy||b==null)return;b.Title=title.Text;b.Cover=cover.Checked;b.A3=a3.Checked;b.Fill=fill.Checked;
 syncSize=true;sizing.SelectedIndex=Id<0||Id>=rows.Count?0:rows[Id].Sizing=="固定"?1:rows[Id].Sizing=="填满"?2:0;syncSize=false;
 fill.Enabled=b.Target==0;
 if(rows.Count==0){pages=new List<List<Block>>();page.Text="等待生成";msg.Text="就绪　　每个数字代表一道大题的小题数，按回车即可生成。";hint.Text="提示　双击表格修改内容。点击右上角「使用教程」查看各项操作。";canvas.Invalidate();return;}
 try{pages=b.Pages();int n=a3.Checked?2:1;if(Id>=0&&Id<rows.Count){var r=rows[Id];hint.Text="双击分格标签或右侧预览，编辑单元格。组合两问或三问后，双击可选并排版式。";
 if(follow){int j=pages.FindIndex(pg=>pg.Any(x=>x.R==r));if(j>=0)pos=j/n;}}
 int count=(pages.Count+n-1)/n;pos=Math.Max(0,Math.Min(count-1,pos));page.Text=(n==1?"A4":"A3")+"   "+(count>0?pos+1:0)+" / "+count;
 msg.Text=string.Format("共 {0} 道大题　·　{1} 个答题区　·　{2} {3}　｜　双面打印，正面含卷头（启用时）　｜　请核对题号与分值",b.Heads().Count,rows.Count,count,n==1?"页 A4":"页 A3");
 if(Id>=0&&Id<rows.Count){var current=pages.SelectMany(pg=>pg).FirstOrDefault(z=>z.R==rows[Id]);if(current!=null)msg.Text="当前 "+current.R.No+" · "+(current.R.Sizing??"弹性")+" · 实排 "+current.H+" mm　｜　"+msg.Text;}
 if(brush!=null)msg.Text="格式刷已开启　·　来源 "+brush.No+"　·　点击左侧行或右侧答题区连续应用，按 Esc 停止。";
 }
 catch(Exception ex){pages=null;msg.Text=ex.Message;}canvas.Invalidate();}
 void PaintPage(object sender,PaintEventArgs e){
 hits.Clear();var d=e.Graphics;if(pages==null){d.DrawString(msg.Text,Font,Brushes.Firebrick,new RectangleF(20,30,Math.Max(50,canvas.Width-40),180));return;}
 if(pages.Count==0){BlankPreview(d);return;}
 int n=b.A3?2:1;float scale=Math.Min((canvas.Width-22f)/(210*n),(canvas.Height-22f)/297);if(scale<=0)return;zoom=scale;
 d.TranslateTransform((canvas.Width-210*n*scale)/2,10);d.ScaleTransform(scale,scale);using(var shadow=new SolidBrush(Color.FromArgb(33,27,53,64)))d.FillRectangle(shadow,2,3,210*n,297);d.FillRectangle(Brushes.White,0,0,210*n,297);
 using(var f=new Font("Microsoft YaHei",3.7f,GraphicsUnit.Pixel))using(var wf=new Font("SimHei",3.175f,FontStyle.Regular,GraphicsUnit.Pixel))using(var number=new Font("Times New Roman",3.3f,FontStyle.Bold,GraphicsUnit.Pixel))using(var centered=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})using(var pen=new Pen(Color.Black,.25f)){
 for(int j=0;j<n&&pos*n+j<pages.Count;j++){var pg=pages[pos*n+j];int index=pos*n+j;
 bool front=b.Cover&&pos%2==0;
 int x=b.A3?(front?(j==0?32:214):(j==0?13:214)):28,y=b.A3?(front?25:13):19;
 float bodyWidth=Doc.FrameWidth(b,index)*25.4f/1440f-3.81f;
 if(b.Front(pos*n+j)){
 var st=d.Save();d.TranslateTransform(x-24,273);d.RotateTransform(-90);
 d.DrawString("赛区__________　考点__________　报名号____________　学校_____________　年级________　姓名____________　性别________",f,Brushes.Black,0,1);
 d.DrawLine(pen,0,14,255,14);d.DrawString("密　封　线　内　不　要　答　题",f,Brushes.Black,89,16);d.Restore(st);
 using(var big=new Font("Microsoft YaHei",6.35f,FontStyle.Bold,GraphicsUnit.Pixel))d.DrawString(b.Title+"（第 "+(pos/2+1)+" 张）",big,Brushes.Black,x+4,y);
 d.DrawRectangle(pen,x,y+14,86,31);d.DrawString("条形码粘贴处",f,Brushes.Black,x+28,y+25);
 d.DrawRectangle(pen,x+98,y+14,82,31);d.DrawString("填涂样例　　正确填涂　■",f,Brushes.Black,x+102,y+17);d.DrawString("缺考标记　　　　　　□",f,Brushes.Black,x+102,y+27);d.DrawString("由监考员使用 2B 铅笔填涂",f,Brushes.Black,x+102,y+35);y+=50;}
 if(pg.Count==0){int tableTop=y;var hs=b.Heads();
 for(int k=0;k<hs.Count;k+=10){var h=hs.Skip(k).Take(10).ToList();float w=180f/(h.Count+2);using(var sf=new Font("SimHei",4.9f,GraphicsUnit.Pixel))using(var scorePen=new Pen(Color.Black,.35f)){int t=0;foreach(string lab in new[]{"题号","满分","占比"}){int u=0;foreach(string str in new[]{lab}.Concat(h.Select(r=>t==0?r.Major():t==1?r.Mark:r.Percent)).Concat(new[]{t==0?"总分":t==1?Doc.Total(h.Select(r=>r.Mark),""):Doc.Total(h.Select(r=>r.Percent),"")})){float xx=x+w*u++,yy=y+9*t;d.DrawRectangle(scorePen,xx,yy,w,9);d.DrawString(str??"",sf,Brushes.Black,xx+w/2,yy+4.5f,centered);}t++;}}y+=27;}
 var note=(b.Notes??"").Replace("{张数}",(pages.Count+n-1)/n==4?"两":(((pages.Count+n-1)/n+1)/2).ToString()).Replace("{页数}",((pages.Count+n-1)/n).ToString());d.DrawRectangle(pen,x,y,180,67);d.DrawString(note,f,Brushes.Black,new RectangleF(x+2,y+3,176,65));Doc.DrawElements(d,x,y+71,pen);using(var outline=new Pen(Color.Black,.35f))d.DrawRectangle(outline,x,tableTop,180,y+151-tableTop);}
 else{int frameY=y;d.DrawString(Doc.Warning,wf,Brushes.Black,x+bodyWidth/2,y+3,centered);y+=6;
 foreach(var a in pg){if(a.Head||a.Cont){d.DrawRectangle(pen,x,y,bodyWidth,Book.HeadingMM);d.DrawString(a.Caption(),number,Brushes.Black,x+2,y+1);y+=Book.HeadingMM;}Track(a,x,y,bodyWidth);
 if(Id>=0&&Id<rows.Count&&rows[Id]==a.R)d.FillRectangle(Brushes.Honeydew,x,y,bodyWidth,a.H);
 a.R.DrawGroup(d,pen,number,f,centered,x,y,bodyWidth,a.H,Doc.FrameWidth(b,index)-216);y+=a.H;}d.DrawString(Doc.Warning,wf,Brushes.Black,x+bodyWidth/2,y+3,centered);using(var outer=new Pen(Color.Black,.176f))d.DrawRectangle(outer,x-2,frameY,bodyWidth+4,y+6-frameY);}}
 d.DrawString("第 "+(pos+1)+" 页",f,Brushes.Black,105*n-10,282);Guide(d);}}
 void Notes(){using(var f=new Form{Icon=Theme.AppIcon,Text="卷头 · 注意事项　{张数}、{页数} 将在导出时自动替换",Width=790,Height=520,StartPosition=FormStartPosition.CenterParent}){
 var t=new TextBox{Multiline=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill,Font=Font,Text=(b.Notes??"").Replace("\r","").Replace("\n","\r\n")};f.Controls.Add(t);
 f.Controls.Add(new Button{Dock=DockStyle.Bottom,Text="保存卷头文字",Height=44,DialogResult=DialogResult.OK});
 if(f.ShowDialog()==DialogResult.OK){backup=json.Serialize(b);b.Notes=t.Text;cover.Checked=true;pos=0;RefreshView();}}}
 void Open(){using(var op=new OpenFileDialog{Filter="方案|*.json"}){if(op.ShowDialog()!=DialogResult.OK)return;var v=json.Deserialize<Book>(File.ReadAllText(op.FileName));Set(v);}}
 void Save(bool word){RefreshView();if(word&&pages==null)throw new Exception(msg.Text);if(rows.Count==0)throw new Exception("请先生成答题卡。");using(var op=new SaveFileDialog{FileName=string.Concat(b.Title.Split(Path.GetInvalidFileNameChars()))+(b.A3?"_A3":"_A4"),Filter=word?"Word 文档|*.docx":"答题卡方案|*.json"}){if(op.ShowDialog()!=DialogResult.OK)return;if(word)Doc.Save(b,op.FileName);else File.WriteAllText(op.FileName,json.Serialize(b));msg.Text="已保存　"+op.FileName;}}
}

