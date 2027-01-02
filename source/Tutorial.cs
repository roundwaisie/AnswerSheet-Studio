using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;

sealed class Tutorial:Form{
 readonly string[] tabs={"快速建卷","题号与小问","并排版式","单元格分格","高度与分页","预览与格式刷","保存与导出","对照排版"};
 readonly string[][] pages={
 new[]{"从题量开始","试一试　输入 4 6 3，得到 3 道大题、13 个小问。",
 "填写答卷标题|按需勾选卷头与密封线。勾选 A3 横向双栏用于 A3，取消后使用 A4 单栏。",
 "输入小题数|一个数字代表一道大题的小题数，数字之间用空格或逗号分隔。设置默认高度后，按回车或点「生成答题卡」。",
 "核对题号|左边编辑表格，右边查看预览。初次使用也可打开「模拟卷示例」。更换答卷前请先保存当前方案。"},
 new[]{"整理题号和分值","示例　1.3 拆成 1.3.1、1.3.2 和 1.3.3，下一问仍为 1.4。",
 "调整小问|选中要拆分的单问，点「拆分小问」，填入数量。双击题号可手动改号。上移、下移后请检查编号顺序。",
 "填大题分和占比|每道大题只在第一行填写分数和占比，输入数字即可。两列独立汇总，不需要输入百分号。",
 "改变题量|修改顶部的小题数后重新生成。勾选「保留已有调整」按题号保留设置。误操作可试用「撤回」，重要修改前请保存方案。"},
 new[]{"同一行排多问","示例　4.4.2 在左侧通高，4.3.2 和 4.4.1 在右侧上下排列。",
 "先组合小问|选择同一大题内连续小问的第一行，点「两问并排」或「三问并排」。如果中间设了另起页，请先取消。",
 "双击进入并排模板|双击右侧预览中的题目，或双击左侧「分格标签」。选择「左一右二」，再指定通高题为 4.4.2，占比设为 60%。",
 "独立编辑与恢复|点击某一问套用模板，双击可继续细分。点「应用整组」确认。「三等分」改为等宽，「分行」恢复成独立小问。"},
 new[]{"设计每一格","快捷输入　A-F 排六格，A|B/C|D 排成两行两列。",
 "打开分格编辑器|选中小问点「编辑分格」，也可双击分格标签。选择常用模板，或填写行列数后点「重建网格」。",
 "合并和拆分|拖选矩形区域后点「合并选区」。选中一个格子，指定行列数并点「拆分所选」。拖动内边线可调比例，不改变题号。",
 "填入标签|手动输入后按回车跳到下一格，或选择字母、序号等批量填充。用「应用分格」确认。并排题还需点「应用整组」。"},
 new[]{"控制高度和页数","双面打印时，4 页 A3 对应 2 张纸。页数包含卷头。",
 "选择高度模式|固定保持指定高度，弹性允许按空间调整，填满优先吸收剩余空间。只想关闭自动补白时，可取消「适当填满页面」。",
 "设置总页数|0 为自动分页。指定总页数后，程序在允许的高度内重新分配。底部显示选中行的实排高度，可能与输入值不同。",
 "处理跨页|「另起页」在 A3 中表示另起一栏。「续答」会在下一栏重复题号。若目标无法实现，请检查固定高度、强制分页，或改回 0。"},
 new[]{"在预览里快速调整","小技巧　按 Esc 退出格式刷，或取消正在进行的高度拖动。",
 "定位与编辑|点击预览中的答题区定位到左侧行，双击打开分格编辑器。右键可以并排、分行或另起页。",
 "拖动高度|在答题行的下边线上按住鼠标拖动，松开后该行设为固定高度。想让程序重新分配，改回弹性即可。",
 "连续复制格式|先选来源行，打开格式刷选择复制内容，再点击一个或多个目标。复制分格时并排问数须相同。题号、分值不变。"},
 new[]{"保存和打印","保存方案用于下次继续编辑，导出 Word 用于交付和打印。",
 "保存方案|点「保存方案」得到 JSON 文件。下次点「打开方案」读取。切换示例、新建答卷或关闭程序前，请先保存。",
 "导出 Word|检查题号和页数，点「导出 Word」保存 DOCX。表格和周期表可在 Word 或 WPS 里继续编辑。Word 修改不会自动同步回方案。",
 "核对打印设置|在打印预览核实纸张、页边距、分页和装订方向。A3 横向双面建议先用短边翻转试印一张。"},
 new[]{"对照试卷和答案","F4 打开或隐藏参考资料　·　Alt + 1 试卷　·　Alt + 2 答案",
 "分别打开文件|切换试卷或答案，拖入 PDF 或图片。Ctrl 加滚轮缩放，Alt 加左右方向键翻页。保存方案会记录本地路径和位置，Word 不含参考资料。",
 "边看边编辑|F2 打开分格时资料自动弹出，完成后停靠。点「锁定」保持悬浮，双击标题栏收起。Ctrl + Enter 应用，加 Shift 继续下一问。",
 "查看实际高度|表格显示实排高度，悬停查看设置值。双击高度可修改基础值。拖动预览下边线会固定该行，其余弹性行同步更新。"}
 };
 readonly StudioButton[] nav=new StudioButton[8];
 readonly Label headline=new Label(),tip=new Label(),progress=new Label();
 readonly Label[] titles=new Label[3],details=new Label[3];
 readonly StudioButton prev=new StudioButton(),next=new StudioButton();
 int current;
 void Place(Control c,int x,int y,int w,int h){c.SetBounds(x,y,w,h);Controls.Add(c);}
 Label Line(string text,int x,int y,int w,int h,float size,bool bold,Color ink){
  var l=new Label{Text=text,TextAlign=ContentAlignment.MiddleLeft,Font=new Font(Font.FontFamily,size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=ink};Place(l,x,y,w,h);return l;
 }
 public Tutorial(){Icon=Theme.AppIcon;
  Text="答题卡工坊 2.1    ·    使用教程";Font=new Font("Microsoft YaHei UI",10);ClientSize=new Size(870,556);
  StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;BackColor=Color.White;MaximizeBox=MinimizeBox=false;AutoScaleMode=AutoScaleMode.None;
  Line("使用教程",22,18,157,38,15,true,Theme.Navy);
  for(int i=0;i<tabs.Length;i++){
   int index=i;var b=nav[i]=new StudioButton{Text=(i+1).ToString("00")+"    "+tabs[i]};b.Click+=(s,e)=>Go(index);Place(b,20,74+51*i,165,44);
  }
  Line("离线版   /   2.1",26,496,150,30,9,false,Theme.Muted);
  headline.Font=new Font(Font.FontFamily,16,FontStyle.Bold);headline.ForeColor=Theme.Navy;headline.TextAlign=ContentAlignment.MiddleLeft;Place(headline,225,19,600,43);
  tip.BackColor=Color.FromArgb(227,246,241);tip.ForeColor=Theme.Accent;tip.Padding=new Padding(13,0,5,0);tip.TextAlign=ContentAlignment.MiddleLeft;Place(tip,224,77,618,50);
  for(int i=0;i<3;i++){
   int y=144+i*109;
   titles[i]=Line("",225,y,607,30,11,true,Theme.Ink);
   details[i]=Line("",227,y+32,604,69,10,false,Theme.Muted);details[i].TextAlign=ContentAlignment.TopLeft;
  }
  progress.ForeColor=Theme.Muted;progress.TextAlign=ContentAlignment.MiddleLeft;Place(progress,227,491,200,36);
  prev.Text="上一节";prev.BackColor=Theme.Soft;prev.ForeColor=Theme.Ink;prev.Click+=(s,e)=>Go(current-1);Place(prev,619,492,100,36);
  next.BackColor=Theme.Accent;next.ForeColor=Color.White;next.Click+=(s,e)=>{if(current==tabs.Length-1)Close();else Go(current+1);};Place(next,731,492,110,36);
  KeyPreview=true;KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)Close();};
  Paint+=(s,e)=>{using(var line=new Pen(Theme.Line)){e.Graphics.DrawLine(line,203,0,203,556);e.Graphics.DrawLine(line,225,476,844,476);}};
  Go(0);
 }
 public void Go(int i){
  if(i<0||i>=tabs.Length)return;current=i;var section=pages[i];headline.Text=section[0];tip.Text=section[1];
  for(int j=0;j<3;j++){var parts=section[j+2].Split(new[]{'|'},2);titles[j].Text=(j+1)+"    "+parts[0];details[j].Text=parts[1];}
  for(int j=0;j<nav.Length;j++){nav[j].BackColor=i==j?Theme.Navy:Theme.Soft;nav[j].ForeColor=i==j?Color.White:Theme.Ink;}
  prev.Enabled=i>0;next.Text=i==tabs.Length-1?"完成":"下一节";progress.Text="第 "+(i+1)+" 节  /  共 "+tabs.Length+" 节";
 }
}
partial class Desk{
 Tutorial tutorial;
 void ShowTutorial(){
  if(tutorial==null||tutorial.IsDisposed){tutorial=new Tutorial();tutorial.Show(this);}
  else tutorial.Activate();
 }
}
