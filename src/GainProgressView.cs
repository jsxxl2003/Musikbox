using System;
using System.Drawing;
using System.Windows.Forms;
namespace Musikbox {
 public sealed class GainProgress {public int Completed,Total,Percent=-1;public string File="",Phase="";public TimeSpan Elapsed;}
 public sealed class GainProgressView:Panel {
  public readonly Label Summary=new Label{Name="MP3Gain-Zaehler",AutoEllipsis=true},Current=new Label{Name="MP3Gain-AktuellerTitel",AutoEllipsis=true};
  public readonly StudioProgressBar Overall=new StudioProgressBar{Name="MP3Gain-Gesamtfortschritt",Maximum=100},FileProgress=new StudioProgressBar{Name="MP3Gain-Dateifortschritt",Maximum=100};
  public GainProgressView(){BackColor=ModernTheme.Background;ForeColor=ModernTheme.Ink;Controls.AddRange(new Control[]{Summary,Current,Overall,FileProgress});Resize+=(s,e)=>Arrange();Arrange();}
  public int RequiredHeight=>2*Math.Max(20,Math.Max(Summary.Font.Height,Current.Font.Height)+3)+20;
  void Arrange(){int line=(RequiredHeight-20)/2;int width=Math.Max(1,ClientSize.Width-24);Summary.SetBounds(12,0,width,line);Current.SetBounds(12,line,width,line);Overall.SetBounds(12,2*line+2,width,6);FileProgress.SetBounds(12,2*line+10,width,5);}
  public void ShowProgress(GainProgress state){
   int percent=state.Completed*100/Math.Max(1,state.Total);Overall.Value=Math.Max(0,Math.Min(100,percent));Overall.Invalidate();
   Summary.Text=state.Completed+" / "+state.Total+" Dateien · "+percent+" % insgesamt";
   Current.Text=state.Completed>=state.Total?"Abgeschlossen":state.Phase+" · Datei "+Math.Min(state.Total,state.Completed+1)+" / "+state.Total+" · "+state.File+" · "+((int)state.Elapsed.TotalMinutes).ToString("00")+":"+state.Elapsed.Seconds.ToString("00")+(state.Percent>=0?" · "+state.Percent+" %":" · läuft");
   FileProgress.Visible=state.Percent>=0&&state.Completed<state.Total;if(state.Percent>=0){FileProgress.Value=Math.Min(100,state.Percent);FileProgress.Invalidate();}
  }
  public void Finish(string message){Current.Text=message.Replace("\r"," ").Replace("\n"," ");var tip=new ToolTip();tip.SetToolTip(Current,message);Current.Disposed+=(s,e)=>tip.Dispose();FileProgress.Visible=false;}
 }
}
