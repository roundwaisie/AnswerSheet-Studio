using System;
using System.Collections.Generic;
using System.Windows.Forms;

abstract class ApplyDialog:Form {
 public bool ContinueEditing;
 protected abstract void Confirm();
 protected override bool ProcessCmdKey(ref Message msg,Keys keys){
  if(keys!=(Keys.Control|Keys.Enter)&&keys!=(Keys.Control|Keys.Shift|Keys.Enter))return base.ProcessCmdKey(ref msg,keys);
  ApplyKey(keys);return true;
 }
 internal void ApplyKey(Keys keys){
  try{
   Confirm();ContinueEditing=DialogResult==DialogResult.OK&&(keys&Keys.Shift)!=0;
  }catch(Exception ex){MessageBox.Show(this,ex.Message,Text);}
 }
}
partial class Desk {
 readonly Dictionary<Row,int> actual=new Dictionary<Row,int>();
 int Placed(Row row){int h;return actual.TryGetValue(row,out h)?h:row.Height;}
 void HeightEvents(){
  g.CellFormatting+=(s,e)=>{
   if(e.ColumnIndex!=1||e.RowIndex<0||rows==null||e.RowIndex>=rows.Count)return;
   var row=rows[e.RowIndex];
   if(actual.ContainsKey(row)){
    e.Value=Placed(row).ToString("F1");e.FormattingApplied=true;
   }
  };
  g.CellToolTipTextNeeded+=(s,e)=>{
   if(e.ColumnIndex==1&&e.RowIndex>=0&&e.RowIndex<rows.Count){
    var r=rows[e.RowIndex];e.ToolTipText="设置 "+r.Height+" mm　·　实排 "+Placed(r).ToString("F1")+" mm　·　双击修改设置值";
   }
  };
  g.EditingControlShowing+=(s,e)=>{
   if(g.CurrentCell.ColumnIndex==1&&Id>=0&&e.Control is TextBox){
    var input=(TextBox)e.Control;input.Text=rows[Id].Height.ToString();input.SelectAll();
   }
  };
 }
 void EditSequence(int focus){
  for(int i=Id;i>=0&&i<rows.Count;i++){
   var row=rows[i];int shown=Placed(row);bool next;
   if(row.No.Contains("|")){
    using(var group=new GroupEditor(row,focus,shown)){
     if(WithReader(group,this)!=DialogResult.OK)return;
     var changed=group.Value;
     if(changed.Height==shown)changed.Height=Math.Max(row.Height,changed.Required());
     CommitRows(i,1,new List<Row>{changed});next=group.ContinueEditing;
    }
   }else{
    using(var editor=new GridEditor(row,shown)){
     if(WithReader(editor,this)!=DialogResult.OK)return;
     backup=json.Serialize(b);
     if(editor.Millimeters!=shown)row.Height=editor.Millimeters;
     row.SetLayout(editor.Value);rows.ResetItem(i);RefreshView(true);next=editor.ContinueEditing;
    }
   }
   if(!next||i+1>=rows.Count)return;
   focus=0;g.CurrentCell=g.Rows[i+1].Cells[2];
  }
 }
}
