using System;
using System.Drawing;
using System.Linq;
using System.Text;
partial class Doc{
static readonly string[] Elements={
"H:1.008 _16 He:4.003",
"Li:6.941 Be:9.012 _10 B:10.81 C:12.01 N:14.01 O:16.00 F:19.00 Ne:20.18",
"Na:22.99 Mg:24.31 _10 Al:26.98 Si:28.09 P:30.97 S:32.07 Cl:35.45 Ar:39.95",
"K:39.10 Ca:40.08 Sc:44.96 Ti:47.87 V:50.94 Cr:52.00 Mn:54.94 Fe:55.85 Co:58.93 Ni:58.69 Cu:63.55 Zn:65.38 Ga:69.72 Ge:72.64 As:74.92 Se:78.96 Br:79.90 Kr:83.80",
"Rb:85.47 Sr:87.62 Y:88.91 Zr:91.22 Nb:92.91 Mo:95.96 Tc:[98] Ru:101.07 Rh:102.91 Pd:106.42 Ag:107.87 Cd:112.41 In:114.82 Sn:118.71 Sb:121.76 Te:127.60 I:126.90 Xe:131.29",
"Cs:132.91 Ba:137.33 La-:Lu Hf:178.49 Ta:180.95 W:183.84 Re:186.21 Os:190.23 Ir:192.22 Pt:195.08 Au:196.97 Hg:200.59 Tl:204.38 Pb:207.2 Bi:208.98 Po:(209) At:(210) Rn:(222)",
"La:138.9 Ce:140.1 Pr:140.9 Nd:144.2 Pm:[145] Sm:150.4 Eu:152.0 Gd:157.1 Tb:158.9 Dy:162.5 Ho:164.9 Er:167.3 Tm:168.9 Yb:173.0 Lu:175.0"};
const string Label="部分元素原子量";
static string ElementTable(){
 var xml=new StringBuilder();int w=U(9.5);
 for(int i=0;i<Elements.Length;i++){
 if(i==0||i==6){
 xml.Append(P("",i==0?10:15));
 var table=Table(Enumerable.Repeat(w,i==0?18:15).ToArray());
 xml.Append(table.Substring(0,table.IndexOf("<w:tblBorders>"))+"<w:tblLayout w:type='fixed'/><w:tblCellMar><w:left w:w='0' w:type='dxa'/><w:right w:w='0' w:type='dxa'/></w:tblCellMar>"+table.Substring(table.IndexOf("</w:tblPr>")));}
 xml.Append(Tr(10.6));
 foreach(string pair in Elements[i].Split(' ')){
 bool gap=pair[0]=='_';int span=gap?int.Parse(pair.Substring(1)):1;
 xml.Append("<w:tc><w:tcPr><w:tcW w:w='"+(span*w)+"' w:type='dxa'/><w:gridSpan w:val='"+span+"'/>");
 if(!gap){xml.Append("<w:tcBorders>");foreach(string side in new[]{"top","left","bottom","right"})xml.Append("<w:"+side+" w:val='single' w:sz='4' w:color='000000'/>");xml.Append("</w:tcBorders>");}
 xml.Append("<w:vAlign w:val='center'/></w:tcPr>");
 if(gap)xml.Append(i==0?P(Label,24,true):P("",6));
 else{var v=pair.Split(':');xml.Append((P(v[0],18,true)+P(v[1],16,true)).Replace("Times New Roman","Arial"));}
 xml.Append("</w:tc>");}
 xml.Append("</w:tr>");if(i==5||i==6)xml.Append("</w:tbl>");}
 return xml.ToString();}
public static void DrawElements(Graphics g,float x,float y,Pen pen){
 using(var font=new Font("Arial",3.1f,GraphicsUnit.Pixel))
 using(var small=new Font("Arial",2.65f,GraphicsUnit.Pixel))
 using(var title=new Font("SimSun",4.2f,GraphicsUnit.Pixel))
 using(var center=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
 for(int i=0;i<Elements.Length;i++){
 float left=x+4.5f+(i==6?14.25f:0);if(i==6)y+=3;
 foreach(var p in Elements[i].Split(' ')){
 if(p[0]=='_'){if(i==0)g.DrawString(Label,title,Brushes.Black,x+90,y+5,center);left+=9.5f*int.Parse(p.Substring(1));continue;}
 var v=p.Split(':');g.DrawRectangle(pen,left,y,9.5f,10.6f);
 g.DrawString(v[0],font,Brushes.Black,left+4.75f,y+3,center);
 g.DrawString(v[1],small,Brushes.Black,left+4.75f,y+7.5f,center);left+=9.5f;}
 y+=10.6f;}}}
}
