using System;using System.Linq;using System.Drawing;using System.Windows.Forms;using System.Collections.Generic;
namespace Musikbox {
 internal sealed class StudioListDivider:Control {
  public StudioListDivider(){Name="Titellisten-Trennkante";AccessibleName="Höhe der Titelliste anpassen";Cursor=Cursors.HSplit;TabStop=false;BackColor=ModernTheme.Background;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);}
  protected override void OnPaint(PaintEventArgs e){using(var pen=new Pen(ModernTheme.Accent,2))e.Graphics.DrawLine(pen,Math.Max(0,Width/2-24),Height/2,Width/2+24,Height/2);}
 }
 public partial class MainView {
  Control toolbarReference;StudioListDivider listDivider;
  readonly Dictionary<string,int> moduleHeights=new Dictionary<string,int>();
  bool resizingList;int dividerStartY,dividerStartHeight;string dividerPage;
  bool AdjustableList=>new[]{"Tag-Editor","MP3Gain","fre:ac","FFmpeg","Konvertierung","Audio-Werkzeuge"}.Contains(studioPage);
  string HeightKey=>studioPage=="Konvertierung"?"FFmpeg":studioPage=="Audio-Werkzeuge"?"MP3Gain":studioPage;
  void InstallListDivider(){
   try{var saved=WorkspaceLayout.Load(layoutFile);if(saved?.ModuleHeights!=null)foreach(var entry in saved.ModuleHeights)if(entry.Value>=48&&entry.Value<=4000)moduleHeights[entry.Key]=entry.Value;}catch{/* Existing layout recovery remains in LoadPaneLayout. */}
   listDivider=new StudioListDivider{Visible=false};studioCenter.Controls.Add(listDivider);studioTips.SetToolTip(listDivider,"Linke Maustaste halten und ziehen · Höhe wird für diesen Bereich gespeichert");
   listDivider.MouseDown+=(s,e)=>{if(e.Button!=MouseButtons.Left||!AdjustableList)return;dividerPage=HeightKey;dividerStartY=listDivider.PointToScreen(e.Location).Y;dividerStartHeight=ModuleHost.Height;resizingList=true;listDivider.Capture=true;};
   listDivider.MouseMove+=(s,e)=>{if(!resizingList||!listDivider.Capture||dividerPage!=HeightKey)return;int delta=listDivider.PointToScreen(e.Location).Y-dividerStartY;int height=ClampModuleHeight(dividerStartHeight+delta,studioCenter.Height);moduleHeights[dividerPage]=(int)Math.Round(height/StudioScale);LayoutStudio();studioCenter.Invalidate(true);studioCenter.Update();};
   listDivider.MouseUp+=(s,e)=>{if(e.Button==MouseButtons.Left&&resizingList){resizingList=false;listDivider.Capture=false;SaveModuleHeights();}};
   listDivider.MouseCaptureChanged+=(s,e)=>{if(resizingList&&!listDivider.Capture){resizingList=false;SaveModuleHeights();}};
  }
  int ClampModuleHeight(int value,int centerHeight)=>Math.Max(Px(48),Math.Min(value,Math.Max(Px(48),centerHeight-Px(32+8+96))));
  int AdjustableToolbarHeight(int width,int fallback,int centerHeight){
   if(!AdjustableList)return fallback;
   int height=moduleHeights.TryGetValue(HeightKey,out int saved)?Px(saved):fallback;
   // A running job must keep its counter visible even after a compact saved layout.
   if(ModuleHost.Controls.Count>0&&ModuleHost.Controls[0] is StudioModuleScroll page){page.Width=width;if(HasVisibleProgress(page))height=Math.Max(height,page.NaturalHeight+Px(10));}
   return ClampModuleHeight(height,centerHeight);
  }
  static bool HasVisibleProgress(Control control){foreach(Control child in control.Controls){if(child is GainProgressView&&child.Visible)return true;if(HasVisibleProgress(child))return true;}return false;}
  void SaveModuleHeights(){try{var layout=WorkspaceLayout.Load(layoutFile)??new WorkspaceLayout();layout.ModuleHeights=new Dictionary<string,int>(moduleHeights);WorkspaceLayout.Save(layoutFile,layout);}catch(Exception ex){Status.Text="Listenhöhe konnte nicht gespeichert werden: "+ex.Message;}}
  public void SetToolbarReference(Control reference){if(toolbarReference!=null)toolbarReference.Dispose();toolbarReference=reference;ModernTheme.Apply(reference);reference.Font=ModuleHost.Font;LayoutStudio();}
  int SharedToolbarHeight(int width){if(toolbarReference==null)return Px(64);toolbarReference.Size=new Size(width,4096);toolbarReference.PerformLayout();int bottom=0;foreach(Control row in toolbarReference.Controls){if(row.Dock!=DockStyle.Top)continue;if(row is FlowLayoutPanel){row.PerformLayout();bottom=Math.Max(bottom,row.Bottom+toolbarReference.Padding.Bottom);foreach(Control item in row.Controls)if(item.Visible)bottom=Math.Max(bottom,row.Top+item.Bottom);}else if(row.Visible)bottom=Math.Max(bottom,row.Bottom);}return Math.Max(Px(64),bottom+Px(8));}
 }
}
