using System;
using System.Linq;
using System.Text;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
partial class Doc{
const string ns="http://schemas.openxmlformats.org/wordprocessingml/2006/main", rel="http://schemas.openxmlformats.org/officeDocument/2006/relationships";
static int U(double n){return (int)Math.Round(n*56.6929);}
static string P(string t,int sz=21,bool center=false,bool bold=false){
return "<w:p><w:pPr><w:snapToGrid w:val='0'/><w:spacing w:before='0' w:after='0' w:line='"+(sz*13)+"' w:lineRule='exact'/><w:jc w:val='"+(center?"center":"left")+"'/></w:pPr><w:r><w:rPr><w:rFonts w:ascii='Times New Roman' w:hAnsi='Times New Roman' w:eastAsia='宋体'/>"+(bold?"<w:b/>":"")+"<w:sz w:val='"+sz+"'/></w:rPr><w:t xml:space='preserve'>"+System.Security.SecurityElement.Escape(t)+"</w:t></w:r></w:p>";}
static string Table(int[] widths){
 string s="<w:tbl><w:tblPr><w:tblW w:w='"+widths.Sum()+"' w:type='dxa'/><w:jc w:val='center'/><w:tblBorders>";
 foreach(string k in "top left bottom right insideH insideV".Split(' '))s+="<w:"+k+" w:val='single' w:sz='6' w:color='000000'/>";
 return s+"</w:tblBorders><w:tblLayout w:type='fixed'/></w:tblPr><w:tblGrid>"+string.Concat(widths.Select(v=>"<w:gridCol w:w='"+v+"'/>"))+"</w:tblGrid>";}
static string Tr(double mm){return "<w:tr><w:trPr><w:cantSplit/><w:trHeight w:val='"+U(mm)+"' w:hRule='atLeast'/></w:trPr>";}
static string C(string t,int width,int span=1,string merge="",bool mid=false,int sz=21,bool bold=false){
return "<w:tc><w:tcPr><w:tcW w:w='"+width+"' w:type='dxa'/><w:gridSpan w:val='"+span+"'/>"+(merge==""?"":"<w:vMerge w:val='"+merge+"'/>")+(bold&&mid?"<w:tcMar><w:left w:w='10' w:type='dxa'/><w:right w:w='10' w:type='dxa'/></w:tcMar>":"")+"<w:vAlign w:val='"+(mid?"center":"top")+"'/></w:tcPr>"+P(t,sz,mid,bold)+"</w:tc>";}
public static string Total(IEnumerable<string> vals,string suffix){
 decimal n=0;foreach(var t in vals){decimal v;if(!decimal.TryParse(t,out v))return "";n+=v;}return n+suffix;}
public const string Warning="请在各题目的答题区域内作答，超出黑色边框限定区域的答案无效";
static string Head(Book b,int sheet){
 string xml=Resource(sheet==1?"head.xml":"repeat.xml");
 var h=System.Xml.Linq.XDocument.Parse(xml,System.Xml.Linq.LoadOptions.PreserveWhitespace);
 var body=h.Root.Elements().First();
 foreach(var e in body.Descendants().Where(el=>el.Name.LocalName=="docPr"))e.SetAttributeValue("id",sheet*100+int.Parse(e.Attribute("id").Value));
 var title=body.Elements().First().Elements(W+"r").SelectMany(r=>r.Elements(W+"t")).ToArray();
 var match=System.Text.RegularExpressions.Regex.Match(b.Title,@"^第([0-9]+)(.*)$");
 title[0].Value=match.Success?"第":b.Title;title[1].Value=match.Groups[1].Value;
 title[2].Value=match.Groups[2].Value+"（第";if(title.Length==3)title[2].Value+=sheet+"张）";else{title[3].Value=sheet.ToString();title[4].Value="张）";}
 int shape=sheet*100+1024;
 foreach(var e in body.Descendants().Where(el=>el.Name.NamespaceName=="urn:schemas-microsoft-com:vml"&&el.Attribute("id")!=null&&el.Attribute("id").Value.StartsWith("_x0000_s")))e.SetAttributeValue("id","_x0000_s"+(++shape));
 var raw=h.ToString(System.Xml.Linq.SaveOptions.DisableFormatting);
 return raw.Substring(raw.IndexOf("<w:body>")+8).Split(new[]{"</w:body>"},StringSplitOptions.None)[0];}
static void Write(ZipArchive z,string name,string body){using(var w=new StreamWriter(z.CreateEntry(name).Open(),new UTF8Encoding(false)))w.Write("<?xml version='1.0' encoding='UTF-8'?>"+body);}
public static void Save(Book b,string path){
 var pages=b.Pages();bool a=b.A3;int count=a?(pages.Count+1)/2:pages.Count;
 string raw;using(var rd=new StreamReader(typeof(Book).Assembly.GetManifestResourceStream("head.xml")))raw=rd.ReadToEnd();
 var d=new StringBuilder(raw.Substring(0,raw.IndexOf("<w:body>")+8));
 for(int i=0;i<pages.Count;i++){
  int page=a?i/2:i;
  if(a&&i%2==1)d.Append(Marker("<w:r><w:br w:type='column'/></w:r>",""));
  if(b.Front(i))d.Append(Head(b,i/(a?4:2)+1));
  var pg=pages[i];
  if(pg.Count==0)d.Append(Cover(b,count));
  else d.Append(Answers(pg,FrameWidth(b,i)));
  bool last=i==pages.Count-1;
  if(last||!a||i%2==1){
   string section=Section(b,page);
   d.Append(last?section:Marker("",section));
  }
 }
 d.Append("</w:body></w:document>");
 using(var mem=new MemoryStream()){using(var z=new ZipArchive(mem,ZipArchiveMode.Create,true)){
 Write(z,"[Content_Types].xml","<Types xmlns='http://schemas.openxmlformats.org/package/2006/content-types'><Default Extension='rels' ContentType='application/vnd.openxmlformats-package.relationships+xml'/><Default Extension='xml' ContentType='application/xml'/><Override PartName='/word/document.xml' ContentType='application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml'/><Override PartName='/word/footer1.xml' ContentType='application/vnd.openxmlformats-officedocument.wordprocessingml.footer+xml'/><Override PartName='/word/styles.xml' ContentType='application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml'/><Override PartName='/word/theme/theme1.xml' ContentType='application/vnd.openxmlformats-officedocument.theme+xml'/><Override PartName='/word/settings.xml' ContentType='application/vnd.openxmlformats-officedocument.wordprocessingml.settings+xml'/></Types>");
 string start="<Relationships xmlns='http://schemas.openxmlformats.org/package/2006/relationships'><Relationship Id='rId1' Type='"+rel+"/";
 Write(z,"_rels/.rels",start+"officeDocument' Target='word/document.xml'/></Relationships>");
 Write(z,"word/_rels/document.xml.rels",start+"footer' Target='footer1.xml'/><Relationship Id='rId2' Type='"+rel+"/styles' Target='styles.xml'/><Relationship Id='rId3' Type='"+rel+"/theme' Target='theme/theme1.xml'/><Relationship Id='rId4' Type='"+rel+"/settings' Target='settings.xml'/></Relationships>");
 foreach(string file in new[]{"styles.xml","theme1.xml","settings.xml"})using(var stream=typeof(Book).Assembly.GetManifestResourceStream(file))using(var to=z.CreateEntry(file=="theme1.xml"?"word/theme/theme1.xml":"word/"+file).Open())stream.CopyTo(to);
 Write(z,"word/document.xml",d.ToString());
 if(a)Write(z,"word/footer1.xml",Footer(count));else Write(z,"word/footer1.xml","<w:ftr xmlns:w='"+ns+"'>"+P("第 ",18,true).Replace("</w:p>","<w:fldSimple w:instr='PAGE'/><w:r><w:t> 页　共 </w:t></w:r><w:fldSimple w:instr='NUMPAGES'/><w:r><w:t> 页</w:t></w:r></w:p>")+"</w:ftr>");}File.WriteAllBytes(path,mem.ToArray());}}
}

