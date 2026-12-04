using System;using System.Drawing;using System.IO;using System.Collections.Generic;using System.Windows.Forms;
namespace Musikbox {
 public sealed class StudioSplitBar:Control {
  int lastY;public event Action<int> Moved;public event Action Finished;
  public StudioSplitBar(){Cursor=Cursors.HSplit;BackColor=ModernTheme.Background;AccessibleName="Höhe der Titelliste anpassen";SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw,true);}
  protected override void OnPaint(PaintEventArgs e){using(var pen=new Pen(ModernTheme.Accent))e.Graphics.DrawLine(pen,Width/2-24,Height/2,Width/2+24,Height/2);}
  protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;lastY=PointToScreen(e.Location).Y;Capture=true;}
  protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(!Capture)return;int y=PointToScreen(e.Location).Y,delta=y-lastY;lastY=y;if(delta!=0&&Moved!=null)Moved(delta);}
  protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(e.Button==MouseButtons.Left&&Capture){Capture=false;if(Finished!=null)Finished();}}
 }
 public partial class MainView {
  readonly Dictionary<string,int> moduleHeights=new Dictionary<string,int>();StudioSplitBar moduleSplitter;
  void InstallModuleSplitter(){try{var saved=WorkspaceLayout.Load(layoutFile);if(saved!=null&&saved.ModuleHeights!=null)foreach(var pair in saved.ModuleHeights)if(pair.Value>=48&&pair.Value<=4000)moduleHeights[pair.Key]=pair.Value;}catch{}
   moduleSplitter=new StudioSplitBar();studioCenter.Controls.Add(moduleSplitter);moduleSplitter.Moved+=delta=>{int height=studioPage=="Bibliothek"?libraryCard.Height:ModuleHost.Height;moduleHeights[studioPage]=(int)Math.Round((height+delta)/StudioScale);LayoutStudio();studioCenter.Invalidate(true);studioCenter.Update();};moduleSplitter.Finished+=SaveModuleHeights;FormClosed+=(s,e)=>SaveModuleHeights();
  }
  void SaveModuleHeights(){try{var saved=WorkspaceLayout.Load(layoutFile)??new WorkspaceLayout();saved.ModuleHeights=new Dictionary<string,int>(moduleHeights);WorkspaceLayout.Save(layoutFile,saved);}catch(Exception ex){if(!IsDisposed)Status.Text="Listenhöhen konnten nicht gespeichert werden: "+ex.Message;}}
  int ModuleSplitHeight(float bodyHeight){int wanted;if(!moduleHeights.TryGetValue(studioPage,out wanted)){wanted=48;foreach(Control content in ModuleHost.Controls){var scroll=content as StudioModuleScroll;if(scroll!=null)wanted=Math.Max(wanted,(int)Math.Ceiling(scroll.NaturalHeight/StudioScale));}}return Px(Math.Max(48,Math.Min(Math.Max(48,bodyHeight-140),wanted)));}
  void LayoutModuleSplitter(){if(moduleSplitter==null)return;bool library=studioPage=="Bibliothek";moduleSplitter.Visible=!settingsPage&&studioPage!="Video-Audio-Import";if(!moduleSplitter.Visible)return;moduleSplitter.SetBounds(0,library?libraryCard.Bottom:ModuleHost.Bottom,studioCenter.Width,Px(8));moduleSplitter.BringToFront();}
 }
}
