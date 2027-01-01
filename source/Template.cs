using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Xml.Linq;
using System.Text;

partial class Doc{
 static readonly XNamespace W=ns;
 static string Resource(string name){
  using(var rd=new StreamReader(typeof(Book).Assembly.GetManifestResourceStream(name)))return rd.ReadToEnd();
 }
 static void Put(XElement cell,string value){
  var texts=cell.Descendants(W+"t").ToArray();
  if(string.Concat(texts.Select(x=>x.Value))==(value??""))return;
  if(texts.Length==0){cell.Add(new XElement(W+"r",new XElement(W+"t",value)));return;}
  texts[0].Value=value??"";foreach(var v in texts.Skip(1))v.Value="";
 }
 static string Cover(Book b,int count){
  var tab=XElement.Parse(Resource("score.xml"),LoadOptions.PreserveWhitespace);
  var rows=tab.Elements(W+"tr").ToList();
  var heads=b.Heads();
  var widths=tab.Element(W+"tblGrid").Elements().Select(e=>(int)e.Attribute(W+"w")).ToArray();

  // Preserve the original twelve-column grid. Combine unused cells for shorter papers.
  for(int k=0;k<heads.Count;k+=10){
   var group=heads.Skip(k).Take(10).ToList();
   for(int j=0;j<3;j++){
    var row=new XElement(rows[j]);var cells=row.Elements(W+"tc").ToList();
    for(int i=0;i<group.Count;i++){
     var r=group[i];var c=cells[i+1];
     Put(c,j==0?r.Major():j==1?r.Mark:r.Percent);
     if(group.Count<10){
      int start=1+i*10/group.Count,end=1+(i+1)*10/group.Count;
      var prop=c.Element(W+"tcPr");var cw=prop.Element(W+"tcW");
      cw.SetAttributeValue(W+"w",widths.Skip(start).Take(end-start).Sum());
      cw.AddAfterSelf(new XElement(W+"gridSpan",new XAttribute(W+"val",end-start)));
     }
    }
    foreach(var c in cells.Skip(1+group.Count).Take(10-group.Count))c.Remove();
    Put(cells.Last(),j==0?(heads.Count>10?"小计":"总分"):j==1?Total(group.Select(x=>x.Mark),""):Total(group.Select(x=>x.Percent),""));
    rows[3].AddBeforeSelf(row);
   }
  }
  foreach(var r in rows.Take(3))r.Remove();
  var note=rows[3].Element(W+"tc");var original=note.Elements(W+"p").ToList();
  var lines=(b.Notes??"").Replace("{张数}",count==4?"两":((count+1)/2).ToString()).Replace("{页数}",count.ToString()).Replace("\r","").Split('\n');
  foreach(var p in original)p.Remove();
  for(int i=0;i<lines.Length;i++){
   var p=new XElement(original[Math.Min(i,original.Count-1)]);
   if(i==8&&lines[i]=="· 答卷共"+count+"页，请勿遗漏。"){
    foreach(var t in p.Descendants(W+"t").Where(e=>e.Value=="4"))t.Value=count.ToString();
   }
   Put(p,lines[i]);note.Add(p);
  }
  var last=rows[4].Element(W+"tc");
  // Keep the editable periodic table inside the final, fully bordered row.
  var tables=XElement.Parse("<root xmlns:w='"+ns+"'>"+ElementTable()+P("",3)+"</root>");
  last.Add(tables.Elements());
  return tab.ToString(SaveOptions.DisableFormatting);
 }
 const int LabelWidth=850; // 15 mm in twips
 static string QuestionTitle(Block block,int width,int span){
  var p=XElement.Parse(Resource("heading.xml"));
  var parts=p.Elements(W+"r").Elements(W+"t").ToArray();
  parts[1].Value=block.R.Major();
  parts[2].Value=block.Caption().Substring(1+block.R.Major().Length);
  return "<w:tr><w:trPr><w:cantSplit/></w:trPr><w:tc><w:tcPr><w:tcW w:type='dxa' w:w='"+width+"'/><w:gridSpan w:val='"+span+"'/></w:tcPr>"+p.ToString(SaveOptions.DisableFormatting)+"</w:tc></w:tr>";
 }
 static string Answers(List<Block> blocks,int outer){
  int inner=outer-216;
  var cuts=new SortedSet<int>{0,inner,LabelWidth};
  var maps=blocks.ToDictionary(a=>a,a=>a.R.Boxes(inner));
  foreach(var cells in maps.Values)foreach(var cell in cells){cuts.Add(cell.L);cuts.Add(cell.R);}
  if(cuts.Count>64)throw new Exception("同一栏的分格边线过多，请将部分题目设为另起页。");
  var grid=cuts.ToList();
  Func<int,int,int> span=(l,r)=>grid.IndexOf(r)-grid.IndexOf(l);
  var s=new StringBuilder(Table(new[]{outer}).Replace("w:sz='6'","w:sz='4'").Replace("</w:tblPr>","<w:tblCellMar><w:left w:w='108' w:type='dxa'/><w:right w:w='108' w:type='dxa'/></w:tblCellMar></w:tblPr>"));
  string warning=Layout.Elements(W+"p").First().ToString(SaveOptions.DisableFormatting);
  string bottom=Layout.Elements(W+"p").Last().ToString(SaveOptions.DisableFormatting);
  s.Append("<w:tr><w:tc><w:tcPr><w:tcW w:w='"+outer+"' w:type='dxa'/></w:tcPr>"+warning);
  s.Append(Table(grid.Skip(1).Select((p,i)=>p-grid[i]).ToArray()));
  foreach(var a in blocks){
   if(a.Head||a.Cont)s.Append(QuestionTitle(a,inner,grid.Count-1));
   var cells=maps[a];
   var levels=cells.SelectMany(c=>new[]{c.T,c.B}).Distinct().OrderBy(v=>v).ToArray();
   for(int j=0;j<levels.Length-1;j++){
    int y=levels[j],next=levels[j+1];
    s.Append(Tr((double)a.H*(next-y)/CellLayout.Unit));
    foreach(var c in cells.Where(q=>q.T<=y&&q.B>y).OrderBy(q=>q.L)){
     string merge=c.T<y?"continue":c.B>next?"restart":"";
     string text=c.T==y?c.Text:"";
     s.Append(C(text,c.R-c.L,span(c.L,c.R),merge,c.Title,c.Title?(c.Text.Length>6?16:20):21,c.Title));
    }
    s.Append("</w:tr>");
   }
  }
  return s.Append("</w:tbl>"+bottom+"</w:tc></w:tr></w:tbl>").ToString();
 }
}
