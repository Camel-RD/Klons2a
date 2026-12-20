using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.Windows.Forms;
using DevAge.Drawing;
using DevAge.ComponentModel;
using KlonsLIB.Forms;
using KlonsLIB.Components;
using KlonsLIB.Misc;
using KlonsLIB.MySourceGrid.GridRows;

namespace KlonsLIB.MySourceGrid
{
    using KlonsLIB.Design;
    using SourceGrid;

    [Designer(typeof(MyGridDesigner))]
    /// <summary>
    /// Property-sheet grid on SourceGrid, used for document headers and settings (warehouse document, inventory document,
    /// e-invoice manager, warehouse parameters). The rows are defined at design time in RowList (caption + editor per row,
    /// MyGridRow* classes). MyData is an object with INotifyPropertyChanged and DataBindings (usually a hidden binding
    /// component over the current record): LinkGrid binds each row to its property, and property changes of MyData are pushed
    /// back into the linked rows/cells. MakeGrid builds one 3-column block (row marker, caption, editor); MakeGrid2 lays
    /// rows out in several column blocks and sections (MyGridRowCommand StartNewColumn/StartNewSection). Rows that differ
    /// from a reference can be marked red (CheckRedRows). Editor events (value changed, edit start/end, conversions, key
    /// down, data errors) are re-raised as grid events for the form.
    /// </summary>
    public class MyGrid : Grid, IGenericCollectionEditorTarget
    {
        private MyGridRowList gridRowList = null;
        private MyGridRowList gridRowTemplateList = null;
        public MyGridViewModel gridViewModel = null;
        private object myData = null;

        [Category("My")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Editor("KlonsLIB.Design.GenericCollectionEditor, KlonsLIB.Design", "System.Drawing.Design.UITypeEditor, System.Windows.Forms")]
        public MyGridRowList RowList
        {
            get { return gridRowList; }
        }

        [Category("My")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Editor("KlonsLIB.Design.GenericCollectionEditor, KlonsLIB.Design", "System.Drawing.Design.UITypeEditor, System.Windows.Forms")]
        public MyGridRowList RowTemplateList
        {
            get { return gridRowTemplateList; }
        }

        private Dictionary<string, CellContext> linkedCells = new Dictionary<string, CellContext>();
        private MultiValueDictionary<string, MyGridRowBase> linkedRows = new MultiValueDictionary<string, MyGridRowBase>();

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Dictionary<string, CellContext> LinkedCells {get { return linkedCells; } }

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public MultiValueDictionary<string, MyGridRowBase> LinkedRows { get { return linkedRows; } }

        [Category("My")]
        [DefaultValue(null)]
        [TypeConverter(typeof (ReferenceConverter))]
        public IBindableComponent MyDataBC
        {
            get { return MyData as IBindableComponent; }
            set { MyData = value;}
        }

        [Category("My")]
        public int ColumnWidth1 { get; set; } = 20;
        [Category("My")]
        public int ColumnWidth2 { get; set; } = 200;
        [Category("My")]
        public int ColumnWidth3 { get; set; } = 100;

        [DefaultValue(true)]
        [Category("My")]
        public bool AllowEdit { get; set; } = true;

        [DefaultValue(true)]
        [Category("My")]
        public bool RowHeadersUsed { get; set; } = true;

        [Category("Appearance")]
        public virtual Color BackColor2 { get; set; } = SystemColors.Window;


        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        /// <summary>
        /// The bound data object (must implement IBindableComponent and INotifyPropertyChanged). Its PropertyChanged updates the
        /// rows linked to that property name.
        /// </summary>
        public object MyData
        {
            get { return myData; }
            set
            {
                if (myData == value) return;
                INotifyPropertyChanged mi;
                if (myData != null)
                {
                    mi = myData as INotifyPropertyChanged;
                    if (mi != null)
                    {
                        mi.PropertyChanged -= OnMyGridPropertyChanged;
                    }
                }
                if (value != null)
                {
                    if((value as IBindableComponent) == null || (value as INotifyPropertyChanged) == null)
                        throw new ArgumentException("Bad MyData object.");
                }
                myData = value;
                mi = myData as INotifyPropertyChanged;
                if (mi != null)
                {
                    mi.PropertyChanged += OnMyGridPropertyChanged;
                }
            }
        }

        public MyGrid()
        {
            gridViewModel = new MyGridViewModel(this);
            gridRowList = new MyGridRowList(this);
            gridRowTemplateList = new MyGridRowList(this);

            var mouseselectioncontroller = new SourceGrid.Cells.Controllers.MouseSelection();

            Controller.RemoveController(SourceGrid.Cells.Controllers.StandardBehavior.Default);
            Controller.RemoveController(mouseselectioncontroller);
            Controller.RemoveController(SourceGrid.Cells.Controllers.CellEventDispatcher.Default);

            Controller.AddController(MyStandardBehavior.Default);
            Controller.AddController(mouseselectioncontroller);
            Controller.AddController(SourceGrid.Cells.Controllers.CellEventDispatcher.Default);

            SetMyToolTip();
        }

        private bool disposedValue = false; // To detect redundant calls

        protected override void Dispose(bool disposing)
        {
            if (!disposedValue)
            {
                if (disposing)
                {
                    UnLinkGrid();
                    Rows.Clear();
                    foreach (var r in RowList)
                    {
                        r.Dispose();
                    }
                    RowList.Clear();
                    MyDataBC = null;
                }

                disposedValue = true;
            }
            base.Dispose(disposing);
        }

        public new void Dispose()
        {
            Dispose(true);
            // TODO: uncomment the following line if the finalizer is overridden above.
            // GC.SuppressFinalize(this);
        }


        protected void SetMyToolTip()
        {
            var fi = Utils.GetField(this.GetType(), "toolTip");
            var dToolTip = new MyToolTip();
            dToolTip.ShowAlways = true;
            dToolTip.InitialDelay = 0;
            dToolTip.UseFading = false;
            dToolTip.UseAnimation = false;
            dToolTip.AutoPopDelay = 0;
            fi.SetValue(this, dToolTip);
        }

        public void OnCreatedNew(object item)
        {
            if (item is MyGridRowBase gr)
            {
                gridRowList.OnNewItem(item);
            }
        }

        public Type[] GetGenericCollectionTypes(string propname)
        {
            if (propname == "RowList")
            {
                return new Type[]
                {
                    typeof (MyGridRowTitle),
                    typeof (MyGridRowTextBoxA),
                    typeof (MyGridRowCheckBox),
                    typeof (MyGridRowComboBoxA),
                    typeof (MyGridRowComboBoxB),
                    typeof (MyGridRowComboBoxB2),
                    typeof (MyGridRowPickRowTextBox),
                    typeof (MyGridRowMultiLineTextBox),
                    typeof (MyGridRowMyEditor),
                    typeof (MyGridRowWithControl),
                    typeof (MyGridRowCommand)
                };
            }
            else if (propname == "RowTemplateList")
            {
                return new Type[]
                {
                    typeof (MyGridRowTextBoxA),
                    typeof (MyGridRowComboBoxA),
                    typeof (MyGridRowComboBoxB)
                };
            }
            return null;
        }

        public void OnMyGridPropertyChanged(object sender, PropertyChangedEventArgs args)
        {
            OnPropertyChanged(args.PropertyName);
        }

        /// <summary>Pushes the new value of MyData.propname into the linked rows, or else into the linked cell.</summary>
        public void OnPropertyChanged(string propname = null)
        {
            if (propname == null) return;

            IReadOnlyCollection<MyGridRowBase> gridrows;
            if (LinkedRows.TryGetValue(propname, out gridrows))
            {
                object val = Utils.GetProperty(MyData, propname);
                foreach(var gr in gridrows)
                    gr.Value = val;
                return;
            }

            CellContext cc;
            if (LinkedCells.TryGetValue(propname, out cc))
            {
                object val = Utils.GetProperty(MyData, propname);
                cc.Cell.Model.ValueModel.SetValue(cc, val);
            }
        }

        public void UpdateDataCells()
        {
            foreach (var row in gridRowList)
            {
                if (row is MyGridRowPropEditorBase)
                    (row as MyGridRowPropEditorBase).UpdateDataCell();
            }
        }

        public void AddRows(int count)
        {
            Redim(Rows.Count + count, 3);
        }

        private bool makeGridCompleted = false;
        /// <summary>
        /// Builds the grid as one block: columns row marker / caption / editor, each RowList item making its rows in order.
        /// Adds the controller that marks the current row with ▶.
        /// </summary>
        public void MakeGrid()
        {
            LinkedCells.Clear();
            LinkedRows.Clear();

            this.ColumnsCount = 3;
            this.Columns[0].Width = ColumnWidth1;
            this.Columns[1].Width = ColumnWidth2;
            this.Columns[2].Width = ColumnWidth3;

            for (int i = 0; i < gridRowTemplateList.Count; i++)
            {
                var rowdef = gridRowTemplateList[i];
                rowdef.MakeTemplateRow(this);
            }

            int rowscount = 0;

            for (int i = 0; i < gridRowList.Count; i++)
                rowscount += gridRowList[i].GetRowCount();

            this.RowsCount = rowscount;

            int rownr = 0;
            for (int i = 0; i < gridRowList.Count; i++)
            {
                var rowdef = gridRowList[i];
                rowdef.MakeRow(Rows[rownr], 0);
                rownr += rowdef.GetRowCount();
            }
            ScaleControlA(scaleFactor);
            
            this.Controller.AddController(MarkCurrentRowController.Default);

            makeGridCompleted = true;
        }

        /// <summary>
        /// Builds a multi-block layout: a StartNewColumn command starts a new caption/editor column pair to the right (back at
        /// the section's first row), StartNewSection starts a new band below the tallest column so far. Command rows can set
        /// the caption and data column widths; ColumnWidth1 is used for the spacer columns and the gap row between sections.
        /// A section is as tall as its tallest column block; the next section starts after one gap row.
        /// No current-row marker here.
        /// </summary>
        public void MakeGrid2()
        {
            LinkedCells.Clear();
            LinkedRows.Clear();

            RowHeadersUsed = false;

            int captioncolumnwidth = ColumnWidth2;
            int datalumnwidth = ColumnWidth3;

            this.ColumnsCount = 2;
            this.Columns[0].Width = captioncolumnwidth;
            this.Columns[1].Width = datalumnwidth;

            for (int i = 0; i < gridRowTemplateList.Count; i++)
            {
                var rowdef = gridRowTemplateList[i];
                rowdef.MakeTemplateRow(this);
            }

            // First pass: the same walk as the placement below, only measuring. A column block takes grid columns
            // colnr (caption) and colnr + 1 (data), the next block starts at colnr + 3 (colnr + 2 is the spacer).
            // A section ends at the bottom of its tallest column block; the next one starts after one gap row.
            int rownr_section_start = 0;     // first row of the current section
            int rownr_section_end = 0;       // row after the tallest column block of the current section
            int rownr_block = 0;             // next free row in the current column block
            int colnr_block = 0;             // caption column of the current column block
            int columnscount = 0;
            List<int> sections_firstrownr = [0];
            List<int> gaprows = [];

            for (int i = 0; i < gridRowList.Count; i++)
            {
                var gridrow = gridRowList[i];
                if (gridrow is MyGridRowCommand grcm)
                {
                    if (grcm.Command == EMyGridRowCommands.StartNewColumn)
                    {
                        rownr_block = rownr_section_start;
                        colnr_block += 3;
                    }
                    else if (grcm.Command == EMyGridRowCommands.StartNewSection)
                    {
                        // no gap row after an empty section (e.g. a section command as the first item)
                        if (rownr_section_end > rownr_section_start)
                        {
                            gaprows.Add(rownr_section_end);
                            rownr_section_start = rownr_section_end + 1;
                        }
                        rownr_section_end = rownr_section_start;
                        rownr_block = rownr_section_start;
                        colnr_block = 0;
                        sections_firstrownr.Add(rownr_section_start);
                    }
                }
                else
                {
                    rownr_block += gridrow.GetRowCount();
                    if (rownr_section_end < rownr_block) rownr_section_end = rownr_block;
                }
                // command rows too: the placement sets the column widths of their block
                if (columnscount < colnr_block + 2) columnscount = colnr_block + 2;
            }

            this.RowsCount = rownr_section_end;
            this.ColumnsCount = columnscount;

            foreach (var gaprownr in gaprows)
                this.Rows[gaprownr].Height = ColumnWidth1;

            int rownr = 0;
            int colnr = 0;
            int sectionnr = 0;
            int[] columnwidths = new int[columnscount];
            Array.Fill(columnwidths, -1);

            for (int i = 0; i < gridRowList.Count; i++)
            {
                var rowdef = gridRowList[i];
                if (rowdef is MyGridRowCommand grcommand)
                {
                    if (grcommand.Command == EMyGridRowCommands.StartNewColumn)
                    {
                        rownr = sections_firstrownr[sectionnr];
                        colnr += 3;
                    }
                    if (grcommand.Command == EMyGridRowCommands.StartNewSection)
                    {
                        sectionnr++;
                        rownr = sections_firstrownr[sectionnr];
                        colnr = 0;
                    }

                    if (grcommand.SetColumnWidth)
                    {
                        if (grcommand.CaptionColumnWidth != -1)
                            captioncolumnwidth = grcommand.CaptionColumnWidth;
                        if (grcommand.DataColumnWidth != -1)
                            datalumnwidth = grcommand.DataColumnWidth;
                    }

                    if (colnr > 0 && columnwidths[colnr - 1] == -1)
                    {
                        this.Columns[colnr - 1].Width = ColumnWidth1;
                        columnwidths[colnr - 1] = ColumnWidth1;
                    }
                    if (columnwidths[colnr] == -1)
                    {
                        this.Columns[colnr].Width = captioncolumnwidth;
                        columnwidths[colnr] = captioncolumnwidth;
                    }
                    if (columnwidths[colnr + 1] == -1)
                    {
                        this.Columns[colnr + 1].Width = datalumnwidth;
                        columnwidths[colnr + 1] = datalumnwidth;
                    }

                    rowdef.RowNr = rownr;
                }
                else
                {
                    rowdef.MakeRow(Rows[rownr], colnr);
                    rownr += rowdef.GetRowCount();
                }
            }
            ScaleControlA(scaleFactor);

            CheckBorders();

            makeGridCompleted = true;
        }

        public void CheckBorders()
        {
            var g1 = new GridForBordersFX(this);
            var bi = new BorderInspector(g1)
            {
                DesignHeaders = false,
                ShowGrid = false,
                UseEmptyCells = false
            };
            g1.CheckBordersForAllCells(bi);
            this.Invalidate();
        }

        /// <summary>Binds every row to MyData and fills its cell; needs MakeGrid/MakeGrid2 first.</summary>
        public void LinkGrid()
        {
            if(!makeGridCompleted)
                throw new Exception("MakeGrid not completed");

            LinkedCells.Clear();
            LinkedRows.Clear();

            if (MyDataBC == null)
                throw new Exception("Bad MyData");

            for (int i = 0; i < gridRowList.Count; i++)
            {
                var rowdef = gridRowList[i];
                try
                {
                    rowdef.LinkRow();
                    rowdef.UpdateDataCell();
                }
                catch (Exception ex)
                {
                    throw new Exception("LinkRow failed: " + rowdef.Name, ex);
                }
            }

        }

        /// <summary>Detaches from MyData: removes its bindings and the rows' links.</summary>
        public void UnLinkGrid()
        {
            if (MyDataBC == null) return;
            var mi = myData as INotifyPropertyChanged;
            if (mi != null)
                mi.PropertyChanged -= OnMyGridPropertyChanged;
            var mbc = MyData as IBindableComponent;
            if (mbc != null)
                mbc.DataBindings.Clear();
            for (int i = 0; i < gridRowList.Count; i++)
            {
                var rowdef = gridRowList[i];
                try
                {
                    rowdef.UnLinkRow();
                }
                catch (Exception ex)
                {
                    throw new Exception("UnLinkRow failed: " + rowdef.Name, ex);
                }
            }
            linkedRows.Clear();
            LinkedCells.Clear();
        }

        /// <summary>
        /// The RowList item that owns grid row realrownr. Assumes RowNr grows along RowList, which holds for MakeGrid (the only
        /// layout that marks the current row), not for MakeGrid2 column blocks.
        /// </summary>
        public MyGridRowBase FindGridRow(int realrownr)
        {
            for (int i = 0; i < this.RowList.Count; i++)
            {
                var k = RowList[i].RowNr;
                if (k == realrownr)
                    return RowList[i];
                if (k > realrownr)
                {
                    if (i == 0) return null;
                    return RowList[i-1];
                }
            }
            return null;
        }

        private int currentRowNr = -1;

        public void MarkRow(int nr)
        {
            MarkRowA(currentRowNr, "");
            MarkRowA(nr, "▶");
            currentRowNr = nr;
        }

        /// <summary>Puts a mark (▶ or "") into the row-header cell of row nr, if that row can be marked.</summary>
        public void MarkRowA(int nr, string mark)
        {
            if (nr < 0 || nr > this.Rows.Count) return;  // >= was meant: nr == Rows.Count is out of range (the same check below)
            var gridrow = FindGridRow(nr);
            if (gridrow == null || !gridrow.CanBeMarked) return;

            var cell = this[nr, 0];
            if (cell == null) return;
            var controller = cell.FindController<RowMarkCellController>();
            if (controller == null) return;
            cell.Value = mark;
        }

        /// <summary>Switches the row header of row nr to the red or the normal view; true if it changed.</summary>
        public bool MarkRowRed(int nr, bool red)
        {
            if (nr < 0 || nr > this.Rows.Count) return false;
            SourceGrid.Cells.Views.Cell vw;

            var cell = this[nr, 0];
            if (cell == null) return false;
            var controller = cell.FindController<RowMarkCellController>();
            if (controller == null) return false;

            if (red) vw = this.gridViewModel.rowHeaderModelRed;
            else vw = this.gridViewModel.rowHeaderModel;

            bool ret = cell.View != vw;
            if (!ret) return false;
            cell.View = vw;
            InvalidateCell(cell);
            return ret;
        }

        public bool IsRowMarkedRed(int nr)
        {
            if (nr < 0 || nr > this.Rows.Count) return false;

            var cell = this[nr, 0];
            if (cell == null) return false;
            var controller = cell.FindController<RowMarkCellController>();
            if (controller == null) return false;

            return cell.View == this.gridViewModel.rowHeaderModelRed;
        }

        public void ClearRed()
        {
            if (!makeGridCompleted) return;
            foreach (var r1 in RowList)
            {
                var r2 = r1 as MyGridRowPropEditorBase;
                if (r2 == null) continue;
                int rownr = r2.RowNr;
                MarkRowRed(rownr, false);
            }
        }

        /// <summary>
        /// Marks red the editor rows whose value differs from the reference (IsRed of each row); true if any mark changed. The
        /// second overload compares previous/current/source value arrays, or uses fisred, for rows with CheckRed set.
        /// </summary>
        public bool CheckRedRows(object comparewith)
        {
            if (!makeGridCompleted) return false;

            bool red = false, haschanges = false;
            foreach (var r1 in RowList)
            {
                var r2 = r1 as MyGridRowPropEditorBase;
                if (r2 == null) continue;
                int rownr = r2.RowNr;
                red = r2.IsRed(comparewith);
                if (MarkRowRed(rownr, red))
                    haschanges = true;
            }
            return haschanges;
        }

        public bool CheckRedRows(object[] dataprev, object[] datacur, object[] datasource
            , Func<MyGridRowPropEditorBase, bool> fisred = null)
        {
            if (!makeGridCompleted) return false;

            bool red = false, haschanges = false;
            foreach (var r1 in RowList)
            {
                var r2 = r1 as MyGridRowPropEditorBase;
                if (r2 == null || !r2.CheckRed) continue;
                int rownr = r2.RowNr;
                if (fisred == null)
                    red = r2.IsRed(dataprev, datacur, datasource);
                else
                    red = fisred(r2);
                if (MarkRowRed(rownr, red))
                    haschanges = true;
            }
            return haschanges;
        }

        private SizeF scaleFactor = new SizeF(1.0f, 1.0f);
        protected override void ScaleControl(SizeF factor, BoundsSpecified specified)
        {
            base.ScaleControl(factor, specified);
            ScaleControlA(factor);
            scaleFactor.Width *= factor.Width;
            scaleFactor.Height *= factor.Height;
            this.DefaultHeight = (int)Math.Round((float)this.DefaultHeight * (float)factor.Height);
        }

        /// <summary>Scales column widths and the editor controls (each once) and the linked controls not placed on the form.</summary>
        protected void ScaleControlA(SizeF factor)
        {
            float width = factor.Width;
            float height = factor.Height;
            if (width != 1.0f)
            {
                foreach (var c in Columns)
                {
                    var ci = c as ColumnInfo;
                    ci.Width = (int)Math.Round((double)ci.Width * (double)width);
                }
            }
            if (height != 1.0f)
            {
                /*
                foreach (var r in Rows)
                {
                    var ri = r as RowInfo;
                    ri.Height = (int)Math.Round((double)ri.Height * (double)height);
                }
                */
            }

            Dictionary<Control, bool> cd = new Dictionary<Control, bool>();

            for (int i = 0; i < Rows.Count; i++)
            {
                for (int j = 0; j < Columns.Count; j++)
                {
                    var c1 = GetCell(i, j);
                    if (c1 == null) continue;
                    var ed = c1.Editor;
                    if (ed == null) continue;
                    if (ed is SourceGrid.Cells.Editors.EditorControlBase)
                    {
                        var edc = (ed as SourceGrid.Cells.Editors.EditorControlBase).Control;
                        if (edc == null) continue;
                        if (cd.ContainsKey(edc)) continue;
                        cd[edc] = true;
                        edc.Scale(factor);
                    }
                }

            }
            foreach (var lc in LinkedControls)
            {
                if (FindForm().Contains(lc.Control)) continue;
                lc.Control.Scale(factor);
            }
            ArrangeLinkedControls();
        }

        /// <summary>Ends (or cancels) the edit of the active cell; true if nothing was being edited or the value was accepted.</summary>
        public virtual bool EndEdit(bool cancel = false)
        {
            if (this.Selection.ActivePosition.IsEmpty()) return true;
            CellContext focusCell = new CellContext(this, this.Selection.ActivePosition);
            if (focusCell.Cell == null || !focusCell.IsEditing()) return true;
            return focusCell.EndEdit(cancel);
        }

        protected override SourceGrid.Selection.SelectionBase CreateSelectionObject()
        {
            var sel = base.CreateSelectionObject();
            sel.Border = new RectangleBorder(new BorderLine(Color.OrangeRed));
            return sel;
        }

        public void ApplyColorTheme(MyColorTheme mycolortheme)
        {
            this.ForeColor = mycolortheme.GetColor(this.ForeColor, mycolortheme.ControlTextColor);
            this.BackColor = mycolortheme.GetColor(this.BackColor, mycolortheme.ControlColor);
            Color wc = mycolortheme.WindowColor;
            Color gc = mycolortheme.ControlColorDark;

            gridViewModel.SetColors(this.ForeColor, this.BackColor, wc, gc);
            foreach (var lc in LinkedControls)
            {
                if (FindForm().Contains(lc.Control)) continue;
                ColorThemeHelper.ApplyToControl(lc, mycolortheme);
            }
            Refresh();
        }

        protected override void OnBindingContextChanged(EventArgs e)
        {
            base.OnBindingContextChanged(e);
            var bc = this.BindingContext;
            if (bc == null) return;
            foreach(var grrow in this.RowList)
            {
                if (!(grrow is MyGridRowPropEditorBase grpred)) continue;
                grpred.SetBindingContext(bc);
            }
        }
        

        public event MyGridDataErrorEventHandler DataError;

        [Category("DataCell")]
        public event CancelEventHandler EditStarting;

        [Category("DataCell")]
        public event EventHandler EditStarted;

        [Category("DataCell")]
        public event EventHandler EditEnded;

        [Category("DataCell")]
        public event EventHandler ValueChanged;

        [Category("DataCell")]
        public event ConvertingObjectEventHandler ConvertingValueToDisplayString;

        [Category("DataCell")]
        public event ConvertingObjectEventHandler ConvertingObjectToValue;

        [Category("DataCell")]
        public event ConvertingObjectEventHandler ConvertingValueToObject;

        [Category("DataCell")]
        public event KeyEventHandler KeyDownCell;

        public virtual void OnValueChanged(MyGridRowPropEditorBase sender, EventArgs e)
        {
            if (ValueChanged == null) return;
            ValueChanged(sender, e);
        }
        public virtual void OnEditStarting(MyGridRowPropEditorBase sender, CancelEventArgs e)
        {
            if (EditStarting == null) return;
            EditStarting(sender, e);
        }
        public virtual void OnEditStarted(MyGridRowPropEditorBase sender, EventArgs e)
        {
            if (EditStarted == null) return;
            EditStarted(sender, e);
        }
        public virtual void OnEditEnded(MyGridRowPropEditorBase sender, EventArgs e)
        {
            if (EditEnded == null) return;
            EditEnded(sender, e);
        }

        public virtual void OnConvertingValueToDisplayString(MyGridRowPropEditorBase sender, ConvertingObjectEventArgs e)
        {
            if (ConvertingValueToDisplayString == null) return;
            ConvertingValueToDisplayString(sender, e);
        }

        public virtual void OnConvertingObjectToValue(MyGridRowPropEditorBase sender, ConvertingObjectEventArgs e)
        {
            if (ConvertingObjectToValue == null) return;
            ConvertingObjectToValue(sender, e);
        }

        public virtual void OnConvertingValueToObject(MyGridRowPropEditorBase sender, ConvertingObjectEventArgs e)
        {
            if (ConvertingValueToObject == null) return;
            ConvertingValueToObject(sender, e);
            
        }

        /// <summary>Editor data error: clears the selection, shows the error, then raises DataError.</summary>
        public virtual void OnDataError(Exception e)
        {
            this.Selection.ResetSelection(true);

            Form_Error.ShowException(e);

            if (DataError != null)
                DataError(this, new MyGridDataErrorEventArgs(e));
        }

        public virtual void OnKeyDownCell(MyGridRowPropEditorBase sender, KeyEventArgs e)
        {
            KeyDownCell?.Invoke(sender, e);
        }

    }

    public class MyGridDataErrorEventArgs : EventArgs
    {
        public Exception Exception { get; private set; } = null;

        public MyGridDataErrorEventArgs(Exception e)
        {
            Exception = e;
        }
    }

    public delegate void MyGridDataErrorEventHandler(object sender, MyGridDataErrorEventArgs e);

}
