using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using SourceGrid;
using SourceGrid.Cells.Controllers;

namespace KlonsLIB.MySourceGrid
{
    /// <summary>
    /// Tags the row-header cells that may carry the current-row mark.
    /// </summary>
    public class RowMarkCellController : ControllerBase
    {
        public readonly static RowMarkCellController Default = new RowMarkCellController();
        public RowMarkCellController() { }
    }
}
