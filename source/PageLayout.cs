using System;
using System.Linq;
using System.Xml.Linq;
partial class Doc{
 static readonly XElement Layout=XElement.Parse(Resource("layout.xml"),LoadOptions.PreserveWhitespace);
 static string Marker(string run,string section){
  return "<w:p><w:pPr><w:snapToGrid w:val='0'/><w:spacing w:before='0' w:after='0' w:line='20' w:lineRule='exact'/>"+section+"</w:pPr>"+run+"</w:p>";
 }
 static int Profile(Book b,int page){
  if(!b.Cover||page%2==1)return page==1?1:3;
  return page==0?0:2;
 }
 static string Section(Book b,int page){
  int profile=Profile(b,page);
  var s=new XElement(Layout.Elements(W+"sectPr").ElementAt(profile));
  if(page==0&&s.Element(W+"footerReference")==null)
   s.AddFirst(new XElement(Layout.Elements(W+"sectPr").First().Element(W+"footerReference")));
  if(!b.A3){
   // Adapt the two A3 sides to a portrait sheet while reserving space for the seal.
   var paper=s.Element(W+"pgSz");
   paper.SetAttributeValue(W+"w",U(210));paper.SetAttributeValue(W+"orient","portrait");
   var mar=s.Element(W+"pgMar");
   if(b.Front(page)){
    mar.SetAttributeValue(W+"left",U(26));mar.SetAttributeValue(W+"right",U(3));
   }
   s.Element(W+"cols").ReplaceWith(new XElement(W+"cols",new XAttribute(W+"num",1)));
  }
  return s.ToString(SaveOptions.DisableFormatting);
 }
 public static int FrameWidth(Book b,int index){
  if(!b.A3)return b.Front(index)?U(180):U(184);
  int profile=Profile(b,index/2);
  if(profile==1||profile==3)return 11189;
  if(index%2==0)return 10109;
  return profile==0?11118:10698;
 }
 static string Footer(int pages){
  var footer=XElement.Parse(Resource("footer.xml"),LoadOptions.PreserveWhitespace);
  foreach(var instr in footer.Descendants(W+"instrText").Where(x=>x.Value.Contains("NUMPAGES"))){
   var cached=instr.Parent.ElementsAfterSelf().SelectMany(x=>x.Descendants(W+"t")).FirstOrDefault();
   if(cached!=null)cached.Value=pages.ToString();
  }
  return footer.ToString(SaveOptions.DisableFormatting);
 }
}
