using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;

sealed class ReaderWindow:Form{
 int expanded;
 public ReaderWindow(){
  Icon=Theme.AppIcon;Text="参考资料";ShowInTaskbar=false;AutoScaleMode=AutoScaleMode.None;
  MaximizeBox=MinimizeBox=false;StartPosition=FormStartPosition.Manual;MinimumSize=new Size(344,240);
 }
 public Rectangle FullBounds{get{return new Rectangle(Left,Top,Width,expanded==0?Height:expanded);}}
 public void Expand(){if(expanded!=0){Height=expanded;expanded=0;MinimumSize=new Size(344,240);}}
 protected override void WndProc(ref Message m){
  if(m.Msg==0xA3&&m.WParam.ToInt32()==2){
   if(expanded!=0)Expand();else{expanded=Height;MinimumSize=new Size(344,0);Height=Height-ClientSize.Height;}
   return;
  }
  base.WndProc(ref m);
 }
}
partial class Desk:IMessageFilter {
 [DllImport("user32.dll")]static extern bool EnableWindow(IntPtr handle,bool enable);
 SplitContainer workspace,columns;
 Panel rail=new Panel{Dock=DockStyle.Fill,BackColor=Color.White};
 ReaderWindow floating=new ReaderWindow();
 PageView[] views={new PageView(),new PageView()};
 PageView View{get{return views[reading.AnswerSelected?1:0];}}
 ReadingState reading=new ReadingState();
 StudioButton paper,answer,pop,pin,fit;
 TextBox number=new TextBox();
 Label total,filename;
 Form editing;
 int oldLeft;
 bool switching;
 StudioButton Tool(FlowLayoutPanel bar,string text,int width,Action click){
  var btn=new StudioButton{Text=text,Width=width,Height=30,Margin=new Padding(2,3,2,2),BackColor=Theme.Soft,ForeColor=ink};
  btn.Click+=(s,e)=>click();bar.Controls.Add(btn);return btn;
 }
 FlowLayoutPanel Strip(){
  var p=new FlowLayoutPanel{Dock=DockStyle.Top,Height=37,Padding=new Padding(4,0,0,0),WrapContents=false,BackColor=Color.White};
  rail.Controls.Add(p);return p;
 }
 void InitReferences(SplitContainer split,FlowLayoutPanel edits,FlowLayoutPanel nav){
  columns=split;
  workspace=new SplitContainer{Dock=DockStyle.Fill,SplitterWidth=5,Width=1200,SplitterDistance=785,Panel2Collapsed=true,BackColor=Theme.Line};
  Controls.Add(workspace);workspace.Panel1.Controls.Add(split);workspace.Panel2.Controls.Add(rail);
  workspace.Panel1MinSize=600;workspace.Panel2MinSize=328;
  workspace.SplitterMoved+=(s,e)=>{if(!switching&&!workspace.Panel2Collapsed)reading.DockWidth=workspace.Panel2.Width;};
  edits.WrapContents=true;
  edits.SizeChanged+=(s,e)=>{edits.Height=edits.Width<590?87:48;};
  nav.Padding=new Padding(2,5,0,0);
  nav.Controls[0].Width=70;page.Width=78;
  nav.SizeChanged+=(s,e)=>nav.Controls[0].Visible=nav.Width>=302;
  g.Columns[2].MinimumWidth=72;
  g.Resize+=(s,e)=>{
   bool small=g.Width<525;
   g.Columns[0].Width=small?72:110;g.Columns[1].Width=small?72:76;
   g.Columns[3].Width=small?60:75;g.Columns[4].Width=small?58:74;g.Columns[5].Width=small?62:72;
  };
  foreach(var v in views){
   v.Dock=DockStyle.Fill;rail.Controls.Add(v);v.Changed=UpdateTools;
   v.AllowDrop=true;v.DragEnter+=(s,e)=>{if(e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};
   v.DragDrop+=(s,e)=>{var files=e.Data.GetData(DataFormats.FileDrop) as string[];if(files!=null&&files.Length>0)LoadReference(files[0]);};
  }
  filename=new Label{Dock=DockStyle.Top,Height=24,ForeColor=Theme.Muted,Padding=new Padding(8,0,0,0),AutoEllipsis=true,UseMnemonic=false};rail.Controls.Add(filename);
  var fileMenu=new ContextMenuStrip();
  fileMenu.Items.Add("移除当前参考资料",null,(s,e)=>LoadReference(null));
  filename.ContextMenuStrip=fileMenu;
  var n=Strip();
  Tool(n,"‹",28,()=>View.Go(View.State.Page-1));
  number.Width=36;number.Margin=new Padding(1,5,0,0);number.TextAlign=HorizontalAlignment.Center;n.Controls.Add(number);
  number.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;int k;if(int.TryParse(number.Text,out k))View.Go(k-1);View.Focus();UpdateTools();}};
  number.Leave+=(s,e)=>{if(IsHandleCreated&&!Disposing)BeginInvoke((Action)UpdateTools);};
  total=L(n,"/ 0",47);total.Margin=Padding.Empty;
  Tool(n,"›",28,()=>View.Go(View.State.Page+1));
  Tool(n,"−",27,()=>View.Zoom(Math.Max(10,View.ScalePercent-10)));
  fit=Tool(n,"100%",54,()=>View.Zoom(100));
  Tool(n,"+",27,()=>View.Zoom(View.ScalePercent+10));
  Tool(n,"适宽",44,()=>View.Zoom(0));
  var t=Strip();
  paper=Tool(t,"试卷",46,()=>SelectDoc(false));answer=Tool(t,"答案",46,()=>SelectDoc(true));
  Tool(t,"打开",45,PickFile);Tool(t,"整页",45,()=>View.Zoom(-1));
  pop=Tool(t,"弹出",46,()=>{reading.Floating=!reading.Floating;Present();});
  pin=Tool(t,"置顶",46,()=>{reading.Pinned=!reading.Pinned;floating.TopMost=reading.Pinned;UpdateTools();});
  floating.FormClosing+=(s,e)=>{if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;ToggleReader();}};
  floating.Move+=(s,e)=>SaveBounds();floating.ResizeEnd+=(s,e)=>SaveBounds();
  FormClosed+=(s,e)=>{Application.RemoveMessageFilter(this);floating.Dispose();};
  Application.AddMessageFilter(this);
 }
 void SaveBounds(){
  if(switching||!floating.Visible||!reading.Floating)return;
  var r=floating.FullBounds;reading.X=r.X;reading.Y=r.Y;reading.W=r.Width;reading.H=r.Height;
 }
 void LoadReference(string path){
  var state=new ReferencePage{Path=path};
  if(reading.AnswerSelected)reading.Answer=state;else reading.Paper=state;
  View.Open(state);
 }
 void PickFile(){
  using(var op=new OpenFileDialog{Filter="参考资料|*.pdf;*.png;*.jpg;*.jpeg;*.bmp",Title=reading.AnswerSelected?"打开答案":"打开试卷"}){
   if(op.ShowDialog(rail.FindForm())==DialogResult.OK)LoadReference(op.FileName);
  }
 }
 void SelectDoc(bool key){
  reading.AnswerSelected=key;views[0].Visible=!key;views[1].Visible=key;
  if(View.State!=(key?reading.Answer:reading.Paper))View.Open(key?reading.Answer:reading.Paper);
  UpdateTools();
 }
 void UpdateTools(){
  if(IsDisposed||Disposing||paper==null)return;
  paper.BackColor=reading.AnswerSelected?Theme.Soft:teal;answer.BackColor=reading.AnswerSelected?teal:Theme.Soft;
  paper.ForeColor=reading.AnswerSelected?ink:Color.White;answer.ForeColor=reading.AnswerSelected?Color.White:ink;
  pop.Text=reading.Floating?(editing!=null?"自动":"停靠"):(editing!=null?"锁定":"弹出");
  pin.Visible=floating.Visible;pin.BackColor=reading.Pinned?teal:Theme.Soft;pin.ForeColor=reading.Pinned?Color.White:ink;
  if(!number.Focused)number.Text=View.Count==0?"–":(View.State.Page+1).ToString();
  total.Text="/ "+View.Count;fit.Text=View.ScalePercent+"%";
  try{filename.Text=string.IsNullOrEmpty(View.State.Path)?"拖入文件或点「打开」":Path.GetFileName(View.State.Path);}catch(ArgumentException){filename.Text="路径已失效，请重新打开";}
 }
 void RestoreReader(Book book){
  if(book.References==reading)return;
  reading=book.References=book.References??new ReadingState();
  if(reading.Paper==null)reading.Paper=new ReferencePage();
  if(reading.Answer==null)reading.Answer=new ReferencePage();
  foreach(var v in views)v.Open(new ReferencePage());
  Present();
 }
 void ToggleReader(){reading.Visible=!reading.Visible;Present();}
 void Present(){
  switching=true;
  try{
   bool dock=reading.Visible&&!reading.Floating&&editing==null;
   if(!dock&&!workspace.Panel2Collapsed){
    workspace.Panel2Collapsed=true;columns.SplitterDistance=Math.Min(columns.Width-100,Math.Max(100,oldLeft));
   }
   if(!reading.Visible){floating.Hide();floating.Expand();return;}
   if(dock){
    floating.Hide();floating.Expand();workspace.Panel2.Controls.Add(rail);
    if(workspace.Panel2Collapsed){
     oldLeft=columns.SplitterDistance;workspace.Panel2Collapsed=false;
     int w=reading.DockWidth>0?reading.DockWidth:workspace.Width/3;
     workspace.SplitterDistance=Math.Max(600,workspace.Width-5-Math.Max(328,w));
     columns.SplitterDistance=Math.Max(330,Math.Min(610,columns.Width*49/100));
    }
   }else{
    floating.Controls.Add(rail);floating.Font=Font;
    var area=Screen.FromControl(this).WorkingArea;
    floating.Expand();
    if(reading.Floating&&reading.W>=344&&reading.H>=240){
     var saved=new Rectangle(reading.X,reading.Y,reading.W,reading.H);
     var screen=Screen.FromRectangle(saved).WorkingArea;
     int w=Math.Min(screen.Width,saved.Width),h=Math.Min(screen.Height,saved.Height);
     floating.Bounds=new Rectangle(Math.Max(screen.Left,Math.Min(saved.X,screen.Right-w)),Math.Max(screen.Top,Math.Min(saved.Y,screen.Bottom-h)),w,h);
    }else{
     int w=editing==null?Math.Max(350,area.Width/3):Math.Max(344,Math.Min(area.Width/2,area.Width-editing.Width-16));
     floating.Bounds=new Rectangle(area.Right-w-4,area.Top+4,w,area.Height-8);
    }
    floating.TopMost=reading.Pinned;
    if(!floating.Visible)floating.Show(this);
    EnableWindow(floating.Handle,true);
    if(editing!=null)editing.Activate();
   }
   SelectDoc(reading.AnswerSelected);
  }finally{switching=false;SaveBounds();}
 }
 public bool PreFilterMessage(ref Message m){
  if(m.Msg!=0x100&&m.Msg!=0x104)return false;
  var form=Form.ActiveForm;
  if(form==null||form!=this&&form!=floating&&!(form is GridEditor)&&!(form is GroupEditor))return false;
  Keys k=(Keys)m.WParam.ToInt32()|Control.ModifierKeys;
  if(form==floating&&editing is ApplyDialog&&(k==(Keys.Control|Keys.Enter)||k==(Keys.Control|Keys.Shift|Keys.Enter))){
   editing.Activate();((ApplyDialog)editing).ApplyKey(k);return true;
  }
  if(k==Keys.F4){ToggleReader();return true;}
  if(k==(Keys.Alt|Keys.D1)||k==(Keys.Alt|Keys.D2)){
   if(!reading.Visible)ToggleReader();SelectDoc(k==(Keys.Alt|Keys.D2));return true;
  }
  if(reading.Visible&&(k==(Keys.Alt|Keys.Left)||k==(Keys.Alt|Keys.Right))){
   View.Go(View.State.Page+(k==(Keys.Alt|Keys.Left)?-1:1));return true;
  }
  if(k==Keys.F2&&form==this){if(g.EndEdit())EditCells();return true;}
  return false;
 }
 internal DialogResult WithReader(Form dialog,Form parent){
  var previous=editing;editing=dialog;
  if(reading.Visible&&!reading.Floating){
   var a=Screen.FromControl(this).WorkingArea;dialog.StartPosition=FormStartPosition.Manual;
   dialog.Location=new Point(a.Left+Math.Max(0,(a.Width-dialog.Width-Math.Max(344,a.Width-dialog.Width-16))/2),a.Top+Math.Max(0,(a.Height-dialog.Height)/2));
  }
  dialog.Shown+=(s,e)=>{if(reading.Visible){if(!reading.Floating&&previous==null)Present();else EnableWindow(floating.Handle,true);}};
  try{return dialog.ShowDialog(parent);}
  finally{
   editing=previous;
   if(reading.Visible&&!reading.Floating&&previous==null)Present();
   if(previous!=null&&floating.Visible)EnableWindow(floating.Handle,true);
  }
 }
}
