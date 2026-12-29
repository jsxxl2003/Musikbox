using System;using System.Drawing;using System.Linq;using System.Windows.Forms;
namespace Musikbox {
 public class StudioSongGrid:DataGridView {
  bool desiredVisible=true;public bool DesiredVisible{get{return desiredVisible;}}
  public StudioSongGrid(){selectionScroll.Tick+=(s,e)=>SelectionScrollTick();ScrollBars=ScrollBars.None;DoubleBuffered=true;RowHeadersVisible=true;RowHeadersWidth=26;RowHeadersWidthSizeMode=DataGridViewRowHeadersWidthSizeMode.DisableResizing;}
  protected override CreateParams CreateParams{get{var p=base.CreateParams;p.Style&=~StudioScrollbars.NativeStyles;return p;}}
  protected override void OnParentChanged(EventArgs e){base.OnParentChanged(e);StudioScrollbars.EnsureFrame(this);}
  protected override void SetVisibleCore(bool value){desiredVisible=value;if(Parent is StudioScrollFrame frame&&!frame.SynchronizingVisibility){frame.SetContentVisible(value);return;}base.SetVisibleCore(value);}
  protected override void OnSortCompare(DataGridViewSortCompareEventArgs e){
   base.OnSortCompare(e);
   if(e.Handled||e.RowIndex1<0||e.RowIndex2<0||e.RowIndex1>=Rows.Count||e.RowIndex2>=Rows.Count)return;
   if(e.Column.Name=="Tracknummer"){e.SortResult=TrackSortNumber(e.CellValue1).CompareTo(TrackSortNumber(e.CellValue2));e.Handled=true;}
   else if(e.Column.Name=="Interpret"&&Columns.Contains("Titel")){
    var comparer=StringComparer.CurrentCultureIgnoreCase;int byArtist=comparer.Compare(Convert.ToString(e.CellValue1),Convert.ToString(e.CellValue2));
    e.SortResult=byArtist!=0?byArtist:comparer.Compare(Convert.ToString(Rows[e.RowIndex1].Cells["Titel"].Value),Convert.ToString(Rows[e.RowIndex2].Cells["Titel"].Value));e.Handled=true;
   }
  }
  static int TrackSortNumber(object value){string number=Convert.ToString(value);int separator=number.IndexOf('/');if(separator>=0)number=number.Substring(0,separator);return int.TryParse(number,out int track)&&track>0?track:0;}
  int keyboardAnchor=-1;
  protected override bool ProcessCmdKey(ref Message message,Keys keyData){
   Keys key=keyData&Keys.KeyCode;if((keyData&Keys.Modifiers)==Keys.Shift&&(key==Keys.Up||key==Keys.Down)&&MultiSelect&&!IsCurrentCellInEditMode&&CurrentCell!=null){int current=CurrentCell.RowIndex;if(keyboardAnchor<0||keyboardAnchor>=Rows.Count)keyboardAnchor=current;int target=key==Keys.Down?Rows.GetNextRow(current,DataGridViewElementStates.Visible):Rows.GetPreviousRow(current,DataGridViewElementStates.Visible);if(target<0)return true;int column=CurrentCell.ColumnIndex;PreserveHorizontalPosition(()=>{CurrentCell=Rows[target].Cells[column];int first=Math.Min(keyboardAnchor,target),last=Math.Max(keyboardAnchor,target);foreach(DataGridViewRow row in Rows)if(row.Visible){bool selected=row.Index>=first&&row.Index<=last;if(row.Selected!=selected)row.Selected=selected;}});return true;}if((keyData&Keys.Modifiers)!=Keys.Shift)keyboardAnchor=-1;return base.ProcessCmdKey(ref message,keyData);
  }
  protected override void OnKeyUp(KeyEventArgs e){if(!e.Shift)keyboardAnchor=-1;base.OnKeyUp(e);}
  int filenameEditGeneration;
  protected override void OnEditingControlShowing(DataGridViewEditingControlShowingEventArgs e){
   base.OnEditingControlShowing(e);int generation=++filenameEditGeneration;var cell=CurrentCell;
   if(cell?.OwningColumn.Name!="Quelle"||!(e.Control is TextBox editor))return;
   string filename=editor.Text;int length=filename.Length;
   editor.Select(0,length);
   // WinForms selects the complete cell after creating its editor. Adjust once
   // after initialization, and never touch a later edit or changed text.
   BeginInvoke((Action)(()=>{if(!IsDisposed&&generation==filenameEditGeneration&&CurrentCell==cell&&IsCurrentCellInEditMode&&EditingControl==editor&&editor.Text==filename)editor.Select(0,length);}));
  }
  protected override void OnCellEndEdit(DataGridViewCellEventArgs e){filenameEditGeneration++;base.OnCellEndEdit(e);}
  DataGridViewRow deferredClick;Point pressed;bool rubberSelecting;int selectionAnchor=-1;readonly Timer selectionScroll=new Timer{Interval=70};
  void PreserveHorizontalPosition(Action action){int offset=HorizontalScrollingOffset;try{action();}finally{if(!IsDisposed&&HorizontalScrollingOffset!=offset)HorizontalScrollingOffset=offset;}}
  public override void Sort(DataGridViewColumn column,System.ComponentModel.ListSortDirection direction){PreserveHorizontalPosition(()=>base.Sort(column,direction));}
  protected override void OnMouseDown(MouseEventArgs e){PreserveHorizontalPosition(()=>HandleMouseDown(e));}
  protected override void OnMouseDoubleClick(MouseEventArgs e){PreserveHorizontalPosition(()=>base.OnMouseDoubleClick(e));}
  void HandleMouseDown(MouseEventArgs e){if(ModifierKeys!=Keys.Shift)keyboardAnchor=-1;
   var hit=HitTest(e.X,e.Y);
   if(rubberSelecting){StopRubberSelection();}
   if(e.Button==MouseButtons.Right){
    deferredClick=null;
    // Keep the entire batch and its active cell. Moving CurrentCell here
    // makes WinForms collapse FullRowSelect before opening the context menu.
    if(MultiSelect&&SelectedRows.Count>1)return;
    if(hit.RowIndex>=0){
     var row=Rows[hit.RowIndex];
     if(hit.ColumnIndex>=0)CurrentCell=row.Cells[hit.ColumnIndex];
     ClearSelection();row.Selected=true;
    }
    return;
   }
   if(e.Button==MouseButtons.Left&&ModifierKeys==Keys.None&&((hit.RowIndex<0&&hit.Type==DataGridViewHitTestType.None)||hit.Type==DataGridViewHitTestType.RowHeader)){
    rubberSelecting=true;selectionAnchor=SelectionRowAt(e.Y);Capture=true;ClearSelection();SelectThrough(e.Y);selectionScroll.Start();return;
   }
   if(e.Button==MouseButtons.Left&&ModifierKeys==Keys.Shift&&MultiSelect&&hit.RowIndex>=0){deferredClick=null;int anchor=keyboardAnchor>=0&&keyboardAnchor<Rows.Count?keyboardAnchor:CurrentCell?.RowIndex??hit.RowIndex;keyboardAnchor=anchor;int target=hit.RowIndex;int column=hit.ColumnIndex>=0?hit.ColumnIndex:CurrentCell?.ColumnIndex??Columns.GetFirstColumn(DataGridViewElementStates.Visible).Index;CurrentCell=Rows[target].Cells[column];int first=Math.Min(anchor,target),last=Math.Max(anchor,target);foreach(DataGridViewRow row in Rows)if(row.Visible)row.Selected=row.Index>=first&&row.Index<=last;return;}
   bool single=e.Button==MouseButtons.Left&&ModifierKeys==Keys.None&&hit.RowIndex>=0;
   var selection=single&&MultiSelect&&Rows[hit.RowIndex].Selected&&SelectedRows.Count>1?SelectedRows.Cast<DataGridViewRow>().ToArray():null;
   deferredClick=null;pressed=e.Location;base.OnMouseDown(e);
   if(selection!=null){ClearSelection();foreach(var row in selection)if(row.DataGridView==this)row.Selected=true;deferredClick=Rows[hit.RowIndex];}
   else if(single&&hit.RowIndex<Rows.Count&&(SelectedRows.Count!=1||!Rows[hit.RowIndex].Selected)){var row=Rows[hit.RowIndex];ClearSelection();row.Selected=true;}
  }
  protected override void OnMouseMove(MouseEventArgs e){
   if(rubberSelecting){
    SelectThrough(e.Y);
    return;
   }
   var size=SystemInformation.DragSize;if(!new Rectangle(pressed.X-size.Width/2,pressed.Y-size.Height/2,size.Width,size.Height).Contains(e.Location))deferredClick=null;base.OnMouseMove(e);}
  int SelectionRowAt(int y){if(Rows.Count==0)return -1;int first=FirstDisplayedScrollingRowIndex;if(first<0)return -1;int last=Rows.GetLastRow(DataGridViewElementStates.Displayed);if(y<ColumnHeadersHeight)return first;if(y>=ClientSize.Height-2)return Math.Max(first,last);var hit=HitTest(Math.Min(ClientSize.Width-1,RowHeadersVisible?RowHeadersWidth+2:2),Math.Max(ColumnHeadersHeight,y));return hit.RowIndex>=0?hit.RowIndex:Math.Max(first,last);}
  void SelectThrough(int y){int target=SelectionRowAt(y);if(selectionAnchor<0||target<0)return;int first=Math.Min(selectionAnchor,target),last=Math.Max(selectionAnchor,target);foreach(DataGridViewRow row in Rows)if(row.Visible){bool selected=row.Index>=first&&row.Index<=last;if(row.Selected!=selected)row.Selected=selected;}}
  protected virtual Point SelectionPointer(){return PointToClient(Control.MousePosition);}
  void SelectionScrollTick(){if(!rubberSelecting||!Capture||IsDisposed){selectionScroll.Stop();return;}var point=SelectionPointer();int first=FirstDisplayedScrollingRowIndex,next=first;if(first<0)return;if(point.Y<ColumnHeadersHeight)next=Rows.GetPreviousRow(first,DataGridViewElementStates.Visible);else if(point.Y>=ClientSize.Height-12)next=Rows.GetNextRow(first,DataGridViewElementStates.Visible);if(next>=0&&next!=first&&!Rows[next].Frozen){FirstDisplayedScrollingRowIndex=next;SelectThrough(point.Y);Invalidate();}}
  void StopRubberSelection(){rubberSelecting=false;selectionScroll.Stop();selectionAnchor=-1;Capture=false;}
  protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(!Capture){rubberSelecting=false;selectionScroll.Stop();selectionAnchor=-1;}}
  protected override void Dispose(bool disposing){if(disposing)selectionScroll.Dispose();base.Dispose(disposing);}
  protected override void OnRowPostPaint(DataGridViewRowPostPaintEventArgs e){base.OnRowPostPaint(e);if(!RowHeadersVisible)return;using(var brush=new SolidBrush(ModernTheme.Navy))e.Graphics.FillRectangle(brush,0,e.RowBounds.Top,RowHeadersWidth,e.RowBounds.Height);}
  protected override void OnMouseUp(MouseEventArgs e){PreserveHorizontalPosition(()=>HandleMouseUp(e));}
  void HandleMouseUp(MouseEventArgs e){if(rubberSelecting){StopRubberSelection();base.OnMouseUp(e);return;}base.OnMouseUp(e);var row=deferredClick;deferredClick=null;if(e.Button==MouseButtons.Left&&row!=null&&row.DataGridView==this){ClearSelection();row.Selected=true;}}
 }
}
