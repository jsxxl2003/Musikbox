using System;using System.Windows.Forms;
namespace Musikbox {
 public sealed class IphoneBrowseMode:IDisposable {
  readonly DataGridView grid;readonly bool enabled,readOnly;
  public IphoneBrowseMode(DataGridView grid){this.grid=grid;enabled=grid.Enabled;readOnly=grid.ReadOnly;grid.ReadOnly=true;grid.Enabled=true;}
  public void Dispose(){if(!grid.IsDisposed){grid.ReadOnly=readOnly;grid.Enabled=enabled;}}
 }
}
