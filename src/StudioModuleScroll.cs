using System;using System.Drawing;using System.Linq;using System.Windows.Forms;
namespace Musikbox {
 // The caption measurements use the same pixel font as the painted buttons.
 internal sealed class StudioToolRow:FlowLayoutPanel {
  readonly Control owner;
  readonly bool alignFields;
  bool arranging;
  readonly System.Collections.Generic.HashSet<Control> softBreaks=new System.Collections.Generic.HashSet<Control>();
  public StudioToolRow(Control owner,bool alignFields){this.owner=owner;this.alignFields=alignFields;}
  protected override void OnLayout(LayoutEventArgs e){
   if(arranging||owner==null){base.OnLayout(e);return;}
   arranging=true;
   try{
    float scale=StudioDrawing.Scale(owner);
    int height=Math.Max((int)Math.Round(32*scale),Font.Height+10),gap=(int)Math.Round(8*scale),rowGap=(int)Math.Round(4*scale);
    foreach(Control control in Controls){
     if(control is StudioActionButton button){
      button.Width=Math.Max((int)Math.Ceiling(54*scale),StudioActionButton.CaptionWidth(button.Text,scale,14));
      button.Height=height;
      button.Margin=new Padding(0,0,gap,rowGap);
     }else if(alignFields || control is StudioToolTextField || control is StudioComboBox || control is NumericUpDown || control is CheckBox || control is RadioButton){
      if(control is Label label){
       label.AutoSize=false;
       label.Padding=Padding.Empty;
       label.Size=new Size(TextRenderer.MeasureText(label.Text,label.Font).Width,height);
       label.TextAlign=ContentAlignment.MiddleLeft;
      }else if(control is StudioComboBox combo){
       combo.ItemHeight=Math.Max(combo.Font.Height+4,height-6);
       int textWidth=combo.Items.Cast<object>().Select(item=>TextRenderer.MeasureText(combo.GetItemText(item),combo.Font).Width).DefaultIfEmpty().Max();
       combo.Width=Math.Max(combo.Width,textWidth+(int)Math.Ceiling(36*scale));
       combo.Height=height;
       if(combo.Height>height)combo.ItemHeight=Math.Max(combo.Font.Height,combo.ItemHeight-(combo.Height-height));
      }else if(control is StudioToolTextField field){
       int n=Controls.IndexOf(field);
       int caption=n>0 && Controls[n-1] is Label captionLabel && captionLabel.Visible?captionLabel.Width+gap:0;
       field.Fit(Math.Max(80,ClientSize.Width-Padding.Horizontal-gap-caption),height);
      }else if(control is TextBoxBase single && !single.Multiline){
       single.AutoSize=true;
      }else if(control is NumericUpDown){
       control.AutoSize=false;
       control.Height=height;
      }
      int remaining=Math.Max(0,height-control.Height);
      control.Margin=new Padding(0,remaining/2,gap,rowGap+remaining-remaining/2);
     }
    }
    // Never leave a field label on the previous line. Respect deliberate row breaks.
    if(WrapContents && FlowDirection==FlowDirection.LeftToRight){
     var visible=Controls.Cast<Control>().Where(c=>c.Visible).ToArray();
     var wanted=new System.Collections.Generic.HashSet<Control>();
     int available=ClientSize.Width-Padding.Horizontal,used=0;
     for(int i=0;i<visible.Length;i++){
      var item=visible[i];
      int width=item.Width+item.Margin.Horizontal;
      int pair=width;
      if(item is Label && i+1<visible.Length && !GetFlowBreak(item)){
       var next=visible[i+1];
       pair+=next.Width+next.Margin.Horizontal;
      }
      if(used>0 && used+pair>available){
       if(pair>width && pair<=available)wanted.Add(visible[i-1]);
       used=0;
      }
      used+=width;
      if(GetFlowBreak(item)&&!softBreaks.Contains(item))used=0;
     }
     foreach(var previous in softBreaks)if(!wanted.Contains(previous)&&previous.Parent==this)SetFlowBreak(previous,false);
     foreach(var item in wanted)if(!softBreaks.Contains(item))SetFlowBreak(item,true);
     softBreaks.Clear();softBreaks.UnionWith(wanted);
    }
    base.OnLayout(e);
   }finally{arranging=false;}
  }
 }
 // The native single-line editor keeps its own text height inside the toolbar field.
 internal sealed class StudioToolTextField:Panel {
  readonly TextBox editor;
  readonly int preferredWidth;
  public void Fit(int available,int height){
   int width=available>0?Math.Min(preferredWidth,available):preferredWidth;
   Size=new Size(Math.Max(1,width),height);
  }
  public StudioToolTextField(TextBox editor){
   this.editor=editor;
   preferredWidth=editor.Width;
   Width=preferredWidth;
   Height=32;
   TabStop=false;
   BackColor=ModernTheme.Silver;
   Tag="StudioExact";
   editor.BorderStyle=BorderStyle.None;
   editor.BackColor=BackColor;
   editor.ForeColor=ModernTheme.Ink;
   editor.AutoSize=true;
   Controls.Add(editor);
   editor.FontChanged+=(s,e)=>PerformLayout();
   editor.Enter+=(s,e)=>Invalidate();
   editor.Leave+=(s,e)=>Invalidate();
  }
  protected override void OnLayout(LayoutEventArgs e){
   base.OnLayout(e);
   if(editor==null)return;
   int inset=(int)Math.Ceiling(8*StudioDrawing.Scale(this));
   int height=Math.Max(editor.Font.Height,editor.PreferredHeight);
   editor.SetBounds(inset,Math.Max(1,(ClientSize.Height-height)/2),Math.Max(1,ClientSize.Width-inset*2),height);
  }
  protected override void OnPaint(PaintEventArgs e){
   base.OnPaint(e);
   using(var pen=new Pen(ContainsFocus?ModernTheme.Accent:ModernTheme.Edge))
    e.Graphics.DrawRectangle(pen,0,0,Math.Max(0,Width-1),Math.Max(0,Height-1));
  }
  protected override void OnMouseDown(MouseEventArgs e){
   base.OnMouseDown(e);
   if(e.Button==MouseButtons.Left)editor.Focus();
  }
 }
 // One scrollable toolbar region above the shared list. Tall wrapped toolbars
 // remain reachable without adding another file list or covering the table.
 public sealed class StudioModuleScroll:StudioBufferedPanel {
  readonly Control content;bool arranging;
  public int NaturalHeight{get{if(content==null)return 0;if(content is FlowLayoutPanel)return content.GetPreferredSize(new Size(Math.Max(1,ClientSize.Width),0)).Height;int height=content.Padding.Vertical;foreach(Control c in content.Controls){if(c.Dock==DockStyle.Top)height+=c is FlowLayoutPanel?c.GetPreferredSize(new Size(Math.Max(1,content.ClientSize.Width-content.Padding.Horizontal),0)).Height:c.Height;else if(c.Dock==DockStyle.Bottom)height+=c.Height;else if(c.Dock==DockStyle.Fill)height+=76;}return height;}}
  public StudioModuleScroll(Control content){this.content=content;BackColor=ModernTheme.Background;AutoScroll=false;content.Dock=DockStyle.None;Controls.Add(content);}
  protected override void OnSizeChanged(EventArgs e){base.OnSizeChanged(e);Arrange();}
  protected override void OnLayout(LayoutEventArgs e){base.OnLayout(e);Arrange();}
  void Arrange(){if(IsDisposed||Disposing||content==null||content.IsDisposed||content.Disposing||arranging)return;arranging=true;try{content.Width=Math.Max(1,ClientSize.Width);content.Height=ClientSize.Height;content.Left=0;content.Top=0;}finally{arranging=false;}}
 }
}
