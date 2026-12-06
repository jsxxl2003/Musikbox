using System;using System.Drawing;using System.Windows.Forms;
namespace Musikbox {
 public partial class MainView {
  Control toolbarReference;
  public void SetToolbarReference(Control reference){if(toolbarReference!=null)toolbarReference.Dispose();toolbarReference=reference;ModernTheme.Apply(reference);reference.Font=ModuleHost.Font;LayoutStudio();}
  int SharedToolbarHeight(int width){if(toolbarReference==null)return Px(196);toolbarReference.Width=width;toolbarReference.PerformLayout();int height=toolbarReference.Padding.Vertical;foreach(Control child in toolbarReference.Controls){if(child.Dock==DockStyle.Top)height+=child is FlowLayoutPanel?child.GetPreferredSize(new Size(Math.Max(1,width-toolbarReference.Padding.Horizontal),0)).Height:child.Height;else if(child.Dock==DockStyle.Bottom&&child.Visible)height+=child.Height;}return Math.Max(Px(196),height+Px(12));}
 }
}
