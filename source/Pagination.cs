using System;
using System.Collections.Generic;
using System.Linq;

public partial class Row{
 public string Sizing{get;set;}
 public bool WideLast{get;set;}
 public int FloorHeight(){
  if(Sizing=="固定")return Height;
  return Required();
 }
 public int Cut(int width,int k){
  int n=No.Split('|').Length;
  return n==3&&WideLast&&k<3?width*k/4:width*k/n;
 }
}
public partial class Book{
 public int Target{get;set;}
 public const int HeadingMM=6;
 public List<List<Block>> Pages(){
  ValidateRows();
  var result=new List<List<Block>>();
  if(Cover)result.Add(new List<Block>());
  if(Rows.Count==0)return result;
  int[] heads=new int[Rows.Count],mins=new int[Rows.Count];
  string last="";
  for(int i=0;i<Rows.Count;i++){
   heads[i]=Rows[i].Major()==last?0:HeadingMM;last=Rows[i].Major();mins[i]=Rows[i].FloorHeight();
  }
  List<int> ends=new List<int>();
  if(Target>0){
   int slots=Target*(A3?2:1)-result.Count;
   if(Target<=Rows.Count+1&&slots>0&&slots<=Rows.Count)ends=Fit(slots,heads,mins);
   if(ends.Count==0&&A3&&slots>1&&slots-1<=Rows.Count)ends=Fit(slots-1,heads,mins);
   if(ends.Count==0)throw new Exception("无法排成 "+Target+" 页。请检查固定高度、另起页和题量，或将总页数设为 0 自动分页。");
  }else{
   int used=0;
   for(int i=0;i<Rows.Count;i++){
    int capacity=Limit(result.Count+ends.Count);
    if(used>0&&(Rows[i].Break||used+heads[i]+Rows[i].Height>capacity)){
     ends.Add(i);used=0;capacity=Limit(result.Count+ends.Count);
    }
    used+=Rows[i].Height+(used==0?HeadingMM:heads[i]);
    if(used>capacity)throw new Exception(Rows[i].No+" 高度超出本栏，请调到 "+(capacity-HeadingMM)+" mm 以内，或拆成两页续答。");
   }
   ends.Add(Rows.Count);
  }
  int start=0;
  foreach(int end in ends){
   var pg=new List<Block>();int room=Limit(result.Count);
   for(int i=start;i<end;i++){
    bool head=heads[i]>0,cont=i==start&&!head;
    if(head||cont)room-=HeadingMM;
    pg.Add(new Block{R=Rows[i],Head=head,Cont=cont,H=Rows[i].Height});
   }
   int diff=room-pg.Sum(x=>x.H);
   if(diff<0)Distribute(pg.Where(x=>x.R.Sizing!="固定").ToList(),-diff,false,false);
   else if(diff>0){
    var fill=pg.Where(x=>x.R.Sizing=="填满").ToList();
    int left=Distribute(fill,diff,true,false);
    if(left>0&&(Target>0||Fill))Distribute(pg.Where(x=>x.R.Sizing!="固定"&&x.R.Sizing!="填满").ToList(),left,true,Target==0);
   }
   result.Add(pg);start=end;
  }
  return result;
 }
 static int Distribute(List<Block> cells,int remaining,bool grow,bool cap){
  while(remaining>0){
   var active=cells.Where(x=>grow?x.H<(cap?Math.Min(225,x.R.Height+25):225):x.H>x.R.FloorHeight()).ToList();
   if(active.Count==0)break;
   int total=active.Sum(x=>grow?x.R.Height:x.H-x.R.FloorHeight());
   int amount=remaining;
   foreach(var x in active){
    int capacity=grow?(cap?Math.Min(225,x.R.Height+25):225)-x.H:x.H-x.R.FloorHeight();
    int weight=grow?x.R.Height:x.H-x.R.FloorHeight();
    int take=Math.Min(Math.Min(remaining,capacity),Math.Max(1,amount*weight/total));
    x.H+=grow?take:-take;remaining-=take;
    if(remaining==0)break;
   }
  }
  return remaining;
 }
 // Minimise changes to requested heights and avoid unnecessary breaks within a question.
 List<int> Fit(int slots,int[] heads,int[] mins){
  int n=Rows.Count;
  var prev=new Dictionary<int,double>{{0,0}};
  var back=new List<Dictionary<int,int>>();
  int offset=Cover?1:0;
  for(int page=0;page<slots;page++){
   int cap=Limit(offset+page),last=n-(slots-page-1);
   var costs=new Dictionary<int,double>();var parent=new Dictionary<int,int>();
   foreach(var pair in prev){
    int first=pair.Key,need=HeadingMM,want=HeadingMM;
    for(int j=first;j<last;j++){
     if(j>first&&Rows[j].Break)break;
     if(j>first){need+=heads[j];want+=heads[j];}
     need+=mins[j];want+=Rows[j].Height;if(need>cap)break;
     int end=j+1;if(n-end>(slots-page-1)*25)continue;
     double delta=(want-cap)/(double)cap;
     double cost=pair.Value+delta*delta*(delta>0?2.0:1.0)+(end<n&&heads[end]==0&&!Rows[end].Break ? 0.012 : 0);
     if(!costs.ContainsKey(end)||cost<costs[end]){costs[end]=cost;parent[end]=first;}
    }
   }
   if(parent.Count==0)return new List<int>();
   prev=costs;back.Add(parent);
  }
  var ends=new List<int>();if(!prev.ContainsKey(n))return ends;
  for(int i=slots-1;i>=0;i--){ends.Add(n);n=back[i][n];}ends.Reverse();return ends;
 }
}
