using System;using System.Drawing;using System.Windows.Forms;
namespace Musikbox {
 public partial class MainView {
  Control toolbarReference;
  public void SetToolbarReference(Control reference){if(toolbarReference!=null)toolbarReference.Dispose();toolbarReference=reference;ModernTheme.Apply(reference);reference.Font=ModuleHost.Font;LayoutStudio();}
  int SharedToolbarHeight(int width){if(toolbarReference==null)return Px(64);toolbarReference.Size=new Size(width,4096);toolbarReference.PerformLayout();int bottom=0;foreach(Control row in toolbarReference.Controls){if(row.Dock!=DockStyle.Top)continue;if(row is FlowLayoutPanel){row.PerformLayout();bottom=Math.Max(bottom,row.Bottom+toolbarReference.Padding.Bottom);foreach(Control item in row.Controls)if(item.Visible)bottom=Math.Max(bottom,row.Top+item.Bottom);}else if(row.Visible)bottom=Math.Max(bottom,row.Bottom);}return Math.Max(Px(64),bottom+Px(8));}
 }
}
