using System;using System.Collections.Generic;using System.Runtime.InteropServices;using System.Windows.Forms;
namespace Musikbox {
 // Suspend managed layout while exchanging hidden module trees. Native redraw
 // remains enabled, preserving visibility and clipping of child HWNDs.
 public sealed class StudioRedrawScope:IDisposable {
  readonly Control root;bool disposed;
  public StudioRedrawScope(Control root){this.root=root;if(root!=null&&!root.IsDisposed)root.SuspendLayout();}
  public void Dispose(){if(disposed)return;disposed=true;if(root==null||root.IsDisposed)return;root.ResumeLayout(true);}


 }
 public class StudioBufferedPanel:Panel {
  public StudioBufferedPanel(){SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);BackColor=ModernTheme.Background;Tag="StudioExact";}
 }
}
