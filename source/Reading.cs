using System;
using System.Drawing;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Windows.Storage;
using Windows.Storage.Streams;
using Windows.Data.Pdf;
using System.Windows.Forms;

public partial class Book { public ReadingState References {get;set;} }
public class ReadingState {
 public ReferencePage Paper=new ReferencePage(), Answer=new ReferencePage();
 public bool Visible,Floating,AnswerSelected,Pinned;
 public int X,Y,W,H,DockWidth;
}
public class ReferencePage {
 public string Path;
 public int Page,Zoom; // 0 fits width, -1 fits page
 public double Offset,Horizontal;
}
sealed class PageView:ScrollableControl {
 public ReferencePage State=new ReferencePage();
 public Action Changed=delegate{};
 PdfDocument pdf;
 Bitmap photo;
 SizeF[] sizes=new SizeF[0];
 Rectangle[] boxes=new Rectangle[0];
 readonly Dictionary<int,Bitmap> cache=new Dictionary<int,Bitmap>();
 int generation;
 bool updating,rendering,loading;
 string message;
 public int Count{get{return boxes.Length;}}
 public int ScalePercent{get{return Count==0?100:(int)Math.Round(100*boxes[State.Page].Width/sizes[State.Page].Width);}}
 public PageView(){
  DoubleBuffered=true;AutoScroll=true;BackColor=Theme.Paper;TabStop=true;
  SetStyle(ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);
  MouseDown+=(s,e)=>Focus();
 }
 // The system WinMD files expose operations directly, without an SDK dependency.
 static async Task<T> Read<T>(Windows.Foundation.IAsyncOperation<T> op){
  var done=new TaskCompletionSource<bool>();
  op.Completed=(o,status)=>done.TrySetResult(true);
  await done.Task;
  return op.GetResults();
 }
 static async Task Finish(Windows.Foundation.IAsyncAction op){
  var done=new TaskCompletionSource<bool>();
  op.Completed=(o,status)=>done.TrySetResult(true);
  await done.Task;op.GetResults();
 }
 void ClearCache(){
  generation++;
  foreach(var img in cache.Values)img.Dispose();
  cache.Clear();
 }
 protected override void Dispose(bool disposing){
  if(disposing){ClearCache();if(photo!=null)photo.Dispose();photo=null;pdf=null;}
  base.Dispose(disposing);
 }
 public async void Open(ReferencePage state){
  ClearCache();int ticket=generation;
  loading=true;State=state;pdf=null;message=null;
  if(photo!=null){photo.Dispose();photo=null;}
  boxes=new Rectangle[0];sizes=new SizeF[0];AutoScrollMinSize=Size.Empty;
  try{
   if(string.IsNullOrWhiteSpace(state.Path))return;
   if(state.Path.Length<3||state.Path[1]!=':'||!System.IO.Path.IsPathRooted(state.Path)||state.Path.StartsWith(@"\\")||!File.Exists(state.Path))
    throw new IOException("找不到本地文件，请点「打开」重新选择。");
   message="正在读取…";Invalidate();Changed();
   if(string.Equals(System.IO.Path.GetExtension(state.Path),".pdf",StringComparison.OrdinalIgnoreCase)){
    var file=await Read(StorageFile.GetFileFromPathAsync(state.Path));
    if(ticket!=generation)return;
    var doc=await Read(PdfDocument.LoadFromFileAsync(file));
    if(ticket!=generation)return;
    var dims=new SizeF[doc.PageCount];
    for(int i=0;i<dims.Length;i++)using(var p=doc.GetPage((uint)i))dims[i]=new SizeF((float)p.Size.Width,(float)p.Size.Height);
    pdf=doc;sizes=dims;
   }else{
    if(!new[]{".png",".bmp",".jpg",".jpeg"}.Contains(System.IO.Path.GetExtension(state.Path),StringComparer.OrdinalIgnoreCase))throw new IOException("请选择 PDF、PNG、JPG 或 BMP 文件。");
    using(var src=Image.FromFile(state.Path))photo=new Bitmap(src);
    sizes=new[]{new SizeF(photo.Width,photo.Height)};
   }
   message=null;
  }catch(Exception ex){if(ticket==generation)message="无法打开文件\n"+ex.Message;}
  finally{if(ticket==generation){loading=false;Arrange();}}
 }
 protected override void OnSizeChanged(EventArgs e){
  base.OnSizeChanged(e);if(!updating&&!loading&&sizes!=null&&sizes.Length>0)Arrange();
 }
 public void Arrange(){
  if(updating||loading)return;
  updating=true;
  try{
   ClearCache();boxes=new Rectangle[sizes.Length];
   if(Count>0){
    State.Page=Math.Max(0,Math.Min(Count-1,State.Page));
    State.Zoom=Math.Max(-1,Math.Min(400,State.Zoom));
    int y=9,w=0;
    for(int i=0;i<Count;i++){
     var size=sizes[i];
     double scale=State.Zoom>0?State.Zoom/100.0:Math.Max(40,Width-40)/size.Width;
     if(State.Zoom<0)scale=Math.Min(scale,Math.Max(40,Height-24)/size.Height);
     int pw=(int)Math.Max(1,Math.Min(16000,size.Width*scale)),ph=(int)Math.Max(1,Math.Min(32000,size.Height*scale));
     boxes[i]=new Rectangle(0,y,pw,ph);w=Math.Max(w,pw);y+=ph+10;
    }
    AutoScrollMinSize=new Size(w+18,y);
    for(int i=0;i<Count;i++)boxes[i].X=(Math.Max(w+18,ClientSize.Width)-boxes[i].Width)/2;
    var r=boxes[State.Page];
    AutoScrollPosition=new Point((int)(w*State.Horizontal),r.Y-9+(int)(r.Height*State.Offset));
   }
  }finally{updating=false;}
  Changed();Invalidate();
 }
 public void Go(int index){
  if(Count==0)return;
  State.Page=Math.Max(0,Math.Min(Count-1,index));State.Offset=0;
  AutoScrollPosition=new Point(-AutoScrollPosition.X,boxes[State.Page].Y-9);Changed();Invalidate();
 }
 public void Zoom(int n){if(Count==0)return;State.Zoom=n<=0?n:Math.Max(10,Math.Min(400,n));Arrange();}
 void Remember(){
  if(Count==0||updating||loading)return;
  int y=-AutoScrollPosition.Y+9,i=0;
  while(i+1<Count&&boxes[i+1].Top<=y+2)i++;
  State.Page=i;State.Offset=Math.Max(0,(y-boxes[i].Y)/(double)boxes[i].Height);
  State.Horizontal=-AutoScrollPosition.X/(double)Math.Max(1,AutoScrollMinSize.Width-18);Changed();
 }
 protected override void OnScroll(ScrollEventArgs e){base.OnScroll(e);Remember();Invalidate();}
 protected override void OnMouseWheel(MouseEventArgs e){
  if((ModifierKeys&Keys.Control)!=0)Zoom(Math.Max(10,ScalePercent+Math.Sign(e.Delta)*10));
  else{base.OnMouseWheel(e);Remember();Invalidate();}
  var handled=e as HandledMouseEventArgs;if(handled!=null)handled.Handled=true;
 }
 async Task<Bitmap> Raster(int i){
  using(var p=pdf.GetPage((uint)i))
  using(var stream=new InMemoryRandomAccessStream()){
   int width=(int)Math.Max(1,Math.Min(2600,Math.Min(3600.0*p.Size.Width/p.Size.Height,boxes[i].Width*1.6)));
   await Finish(p.RenderToStreamAsync(stream,new PdfPageRenderOptions{DestinationWidth=(uint)width}));
   stream.Seek(0);
   using(var reader=new DataReader(stream)){
    var bytes=new byte[await Read(reader.LoadAsync((uint)stream.Size))];reader.ReadBytes(bytes);
    using(var ms=new MemoryStream(bytes))using(var img=Image.FromStream(ms))return new Bitmap(img);
   }
  }
 }
 async void Render(int i){
  rendering=true;int ticket=generation;
  try{
   var image=await Raster(i);
   if(ticket==generation)cache[i]=image;else image.Dispose();
  }catch(Exception ex){if(ticket==generation){cache[i]=null;message="第 "+(i+1)+" 页加载失败 · "+ex.Message;}}
  finally{rendering=false;if(!IsDisposed)Invalidate();}
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);var d=e.Graphics;
  if(Count==0){
   TextRenderer.DrawText(d,message??"拖入试卷或答案\n\n支持 PDF、PNG、JPG、BMP",Font,ClientRectangle,Theme.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak);
   return;
  }
  var move=AutoScrollPosition;int pending=-1;
  for(int i=0;i<Count;i++){
   var r=boxes[i];r.Offset(move);
   if(!r.IntersectsWith(ClientRectangle))continue;
   d.FillRectangle(Brushes.White,r);d.DrawRectangle(Pens.LightGray,r);
   Bitmap img=photo;
   if(img==null&&!cache.TryGetValue(i,out img)){if(pending<0)pending=i;Theme.Center(d,"正在绘制…",Font,Theme.Muted,r);}
   else if(img!=null)d.DrawImage(img,r);
   else Theme.Center(d,message,Font,Color.Firebrick,r);
  }
  foreach(int k in cache.Keys.Where(k=>Math.Abs(k-State.Page)>2 && !boxes[k].IntersectsWith(new Rectangle(-move.X,-move.Y,ClientSize.Width,ClientSize.Height))).ToArray()){
   if(cache[k]!=null)cache[k].Dispose();cache.Remove(k);
  }
  if(pending>=0&&!rendering&&pdf!=null)Render(pending);
 }
}
