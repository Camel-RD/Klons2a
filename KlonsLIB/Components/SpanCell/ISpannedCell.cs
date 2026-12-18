using System.Windows.Forms;

namespace KlonsLIB.Components.SpanCell
{
    /// <summary>
    /// Column/row span of a grid cell.
    /// </summary>
    public interface ISpannedCell
    {
        int ColumnSpan { get; }
        int RowSpan { get; }
        DataGridViewCell OwnerCell { get; }
    }
}