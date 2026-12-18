using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.Common;
using System.Reflection;
using System.Windows.Forms;
using KlonsLIB.Forms;
using KlonsLIB.Misc;

namespace KlonsLIB.Data
{
    /// <summary>
    /// The BindingSource used by every data form. On top of BindingSource it saves rows straight to Firebird through the
    /// table's data adapter (KlonsDataModule.St.GetSqlDataAdapter): SaveTable for all pending rows of the table, SaveItem/
    /// SaveDataRow for one row (used for deletions when AutoSaveOnDelete is set). Before saving it raises MyBeforeRowInsert /
    /// MyBeforeRowSave per row (forms fill IDs, defaults and checks there) and after a one-row save MyRowSaved. Child rows
    /// whose parent is still new are held back until the parent is saved. HasChanges/GetStats tell the forms whether
    /// anything is unsaved; MyUpForChecks fires on position changes and removals so forms can refresh button states.
    /// </summary>
    public class MyBindingSource2 : BindingSource
    {
        private DataGridView useDataGridView = null;

        [DefaultValue(null)]
        [Category("Misc")]
        public string Name2 { get; set; }

        [DefaultValue(null)]
        [Category("Misc")]
        public DataGridView UseDataGridView {
            get { return useDataGridView; }
            set { useDataGridView = value; }
        }

        [DefaultValue(false)]
        [Category("Data")]
        /// <summary>Save a row as soon as it is removed through this source (Remove/RemoveAt), instead of with the next SaveTable.</summary>
        public bool AutoSaveOnDelete { get; set; }


        [Browsable(false)]
        public DataRow CurrentDataRow => (Current as DataRowView)?.Row;


        private bool saveEnabled = true;
        
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        /// <summary>When false, every Save* call returns SaveSkipped (forms switch it off while they rebuild data).</summary>
        public bool SaveEnabled
        {
            get { return saveEnabled; }
            set { saveEnabled = value; } 
        }


        [Category("My")]
        public event ItemRmoveEventHandler MyItemRemoved;

        [Category("My")]
        public event MyRowUpdateEventHandler MyBeforeRowInsert;

        [Category("My")]
        public event MyRowUpdateEventHandler MyBeforeRowSave;

        [Category("My")]
        public event MyRowSavedEventHandler MyRowSaved;

        [Category("My")]
        public event EventHandler MyUpForChecks;

        public MyBindingSource2() : base()
        {
        }

        public MyBindingSource2(System.ComponentModel.IContainer container) : this() {
            if (container == null)
            {
                throw new ArgumentNullException("container");
            }

            container.Add(this);
        }

        public MyBindingSource2(object dataSource, string dataMember) : base(dataSource, dataMember) 
        {

        }


        protected override void OnListChanged(ListChangedEventArgs e)
        {
            if (!this.RaiseListChangedEvents || !(this as ISupportInitializeNotification).IsInitialized)
            {
                return;
            }
            
            //Debug.Print("MyBindingSource2.OnListChanged {0}: {1} {2}", this.Name2, e.NewIndex, e.ListChangedType);

            base.OnListChanged(e);

        }

        protected override void OnPositionChanged(EventArgs e)
        {
            //Debug.Print("MyBindingSource2.OnPositionChanged {0}: {1}" , this.Name2, Position);
            base.OnPositionChanged(e);
            OnMyUpForChecks();
        }

        protected override void OnAddingNew(AddingNewEventArgs e)
        {
            // wtf
            /*
            if (UseDataGridView != null && UseDataGridView.AllowUserToAddRows &&
                UseDataGridView.Rows.Count == this.Count)
            {
                base.RemoveAt(this.Count - 1);
                return;
            }*/
            base.OnAddingNew(e);
        }

        /// <summary>
        /// True if any column differs from its original value (or the row has no original version). A Modified row whose values
        /// were set back to the originals counts as unchanged. byte[] columns always count as changed (reference comparison).
        /// </summary>
        public bool IsRowChanged(DataRow row)
        {
            if (!row.HasVersion(DataRowVersion.Original)) return true;
            for (int i = 0; i < row.ItemArray.Length; i++)
            {
                var vcur = row[i];
                var vori = row[i, DataRowVersion.Original];
                if (!vcur.Equals(vori))
                {
                    return true;
                }
            }
            return false;
        }

        public void CopyCurrentA(int relationindex = -1)
        {
            try
            {
                CopyCurrent(relationindex);
            }
            catch (Exception e)
            {
                Form_Error.ShowException(new MyException("Neizdevās saglabāt ierakstu", e));
            }
        }

        /// <summary>
        /// Adds a copy of the current row (all columns except read-only and auto-increment ones) and makes it current. With
        /// relationindex, the child rows of that child relation are copied too and linked to the new row (used by "Kopēt" in the
        /// documents form for a document with its postings).
        /// </summary>
        public DataRow CopyCurrent(int relationindex = -1)
        {
            if (Current == null) return null;
            DataRowView rowvie_old = Current as DataRowView;
            if (rowvie_old == null)
            {
                throw new Exception("CopyCurrent: object type not supported");
            }
            return CopyThis(rowvie_old, relationindex);
        }

        public DataRow CopyThis(DataRowView rowvie_old, int relationindex = -1)
        {
            if (rowvie_old == null)
            {
                throw new Exception("CopyCurrent: object type not supported");
            }
            AddNew();
            DataRowView rowview_new = Current as DataRowView;
            DataTable table = rowview_new.Row.Table;
            DataRow new_row = rowview_new.Row;
            int i;

            rowview_new.BeginEdit();
            for (i = 0; i < rowview_new.Row.ItemArray.Length; i++)
            {
                if (table.Columns[i].ReadOnly) continue;
                if (table.Columns[i].AutoIncrement) continue;
                rowview_new[i] = rowvie_old[i];
            }
            rowview_new.EndEdit();

            if (relationindex == -1) return new_row;
            if (table.ChildRelations.Count <= relationindex)
            {
                throw new ArgumentOutOfRangeException("relnr");
            }

            DataRelation relation = table.ChildRelations[relationindex];
            DataRow[] rowsold = rowvie_old.Row.GetChildRows(relation);
            if (rowsold.Length == 0) return new_row;

            DataRow[] rowsnew = new DataRow[rowsold.Length];

            DataTable child_table = relation.ChildTable;

            int childrelfieldindex;
            int parentrelfieldindex;
            int j;
            DataRow dr1;

            for (i = 0; i < rowsold.Length; i++)
            {
                dr1 = rowsold[i];
                object[] ita = dr1.ItemArray;

                for (j = 0; j < ita.Length; j++)
                {
                    if (child_table.Columns[j].AutoIncrement)
                    {
                        ita[j] = null;
                    }
                }
                for (j = 0; j < relation.ParentColumns.Length; j++)
                {
                    childrelfieldindex = relation.ChildColumns[j].Ordinal;
                    parentrelfieldindex = relation.ParentColumns[j].Ordinal;
                    ita[childrelfieldindex] = rowview_new[parentrelfieldindex];
                }
                // LoadDataRow without accepting: the copies stay Added. The auto-increment key was cleared, so each gets a new
                // temporary ID; MyBeforeRowSave runs on them as if they were being saved.
                rowsnew[i] = child_table.LoadDataRow(ita, false);
                OnMyBeforeRowUpdate(rowsnew[i]);
            }

            rowview_new.Row.BeginEdit();
            rowview_new.Row.EndEdit();
            return new_row;
        }

        /// <summary>
        /// Copies the editable columns (not read-only, not auto-increment) of one row into another of the same table. Not
        /// called anywhere.
        /// </summary>
        public void CopyFromTo(DataRowView drvfrom, DataRowView drvto)
        {
            if (drvfrom == null || drvto == null) return;
            if (!drvfrom.Row.GetType().Equals(drvto.Row.GetType())) return;

            DataRow row_from = drvfrom.Row;
            DataRow row_to = drvto.Row;
            DataTable table = row_from.Table;

            drvto.BeginEdit();
            for (int i = 0; i < drvto.Row.ItemArray.Length; i++)
            {
                if (table.Columns[i].ReadOnly) continue;
                if (table.Columns[i].AutoIncrement) continue;
                drvto[i] = row_from[i];
            }
            drvto.EndEdit();
        }

        /// <summary>Fires the CurrencyManager's CurrentItemChanged through its private handler field (reflection).</summary>
        protected void RaiseCurrentItemChanged()
        {
            var field = Utils.GetField(CurrencyManager.GetType(), "onCurrentItemChangedHandler");
            EventHandler evh = field.GetValue(CurrencyManager) as EventHandler;
            if (evh != null)
                evh(CurrencyManager, new EventArgs());
        }

        public virtual EBsSaveResult SaveItem(object row)
        {
            DataRowView rowview = row as DataRowView;
            if (rowview == null)
            {
                throw new Exception("Not supported item type.");
            }

            return SaveDataRow(rowview.Row);
        }

        /// <summary>The row whose before-save event is running; a save of the same row from inside that handler is skipped.</summary>
        private DataRow processingrow = null;



        public virtual EBsSaveResult SaveDataRow(DataRow row)
        {
            if (!SaveEnabled) return EBsSaveResult.SaveSkipped;
            return SaveDataRow_(row);
        }

        protected virtual EBsSaveResult SaveDataRow_(DataRow row)
        {
            return SaveDataRowA_(row);
        }

        /// <summary>
        /// Saves one row through the table's adapter. Skips detached and unchanged rows and rows whose parent is still new; a
        /// Modified row with no real change is just accepted. On a database error the row's changes are rejected (a deletion is
        /// undone, an edit reverted, a new row removed) and the translated error is shown. In practice it is only reached for
        /// deleted rows (AutoSaveOnDelete), where reverting is what the user expects.
        /// </summary>
        protected virtual EBsSaveResult SaveDataRowA_(DataRow row, bool onlydeleted = false)
        {
            if (processingrow == row) return EBsSaveResult.SaveSkipped;
            if (DataSource == null)
                throw new Exception("DataSource not set.");

            if(row == null)
            {
                throw new Exception("row = null.");
            }

            if (row.RowState == DataRowState.Detached)
            {
                return EBsSaveResult.SaveSkipped;
            }

            bool b;
            if (onlydeleted)
                b = row.RowState == DataRowState.Deleted;
            else
                b = row.RowState == DataRowState.Added ||
                    row.RowState == DataRowState.Deleted ||
                    row.RowState == DataRowState.Modified;

            if (!b) return EBsSaveResult.SaveSkipped;

            if (row.RowState == DataRowState.Modified &&
                !IsRowChanged(row))
            {
                row.AcceptChanges();
                return EBsSaveResult.Saved;
            }

            if (HasNewParent(row)) return EBsSaveResult.SaveSkipped;

            var sqlad = KlonsDataModule.St.GetSqlDataAdapter(row.Table);
            if (sqlad == null)
                throw new Exception("SaveCurrentRow failed");

            try
            {
                OnMyBeforeRowUpdateA(row);

                sqlad.Update(new DataRow[] { row });
                if(row.HasErrors)
                    row.ClearErrors();
                OnMyRowSaved(row);
                //Debug.Print("MyBindingSource {0}  row saved", Name2);
                return EBsSaveResult.Saved;
            }
            catch (Exception ex)
            {
                MyException ex2 = ExceptionHelper.TranslateException(ex, row.Table);
                if (ex2.Message == ex.Message)
                {
                    ex2 = new MyException("Neizdevās saglabāt izmaiņas.", ex);
                }
                row.RejectChanges();
                if (row.HasErrors)
                    row.ClearErrors();
                //row.RowError = ex2.Message;
                Form_Error.ShowException(ex2);
                return EBsSaveResult.Error;
            }
        }

        /// <summary>True if a parent row in any parent relation is still Added (not saved), so this row must wait for it.</summary>
        public bool HasNewParent(DataRow dr)
        {
            if (dr == null || dr.RowState == DataRowState.Deleted) return false;
            if (dr.Table.ParentRelations.Count == 0) return false;
            DataRow drp;
            foreach (DataRelation rel in dr.Table.ParentRelations)
            {
                drp = dr.GetParentRow(rel);
                if (drp != null && drp.RowState == DataRowState.Added)
                {
                    return true;
                }
            }
            return false;
        }


        /// <summary>Raises the before-save events for all new rows of the table without saving them.</summary>
        public void DoBeforeInsertAll()
        {
            DataTable table = GetTable();

            DataRow[] rows = table.Select(null, null, DataViewRowState.Added);

            OnMyBeforeRowUpdateA(rows);
        }

        public static void ClearAllErrors(DataRow[] rows)
        {
            if (rows == null) return;
            foreach (var dr in rows)
            {
                if(dr.HasErrors)
                    dr.ClearErrors();
            }
        }
        public static void ClearAllErrors(DataTable table)
        {
            if (table == null) return;
            if (table.HasErrors)
            {
                var rows = table.GetErrors();
                foreach (var r in rows)
                {
                    r.ClearErrors();
                }
            }
        }

        public virtual EBsSaveResult SaveTable()
        {
            if (!SaveEnabled) return EBsSaveResult.SaveSkipped;
            return SaveTable_();
        }

        protected virtual EBsSaveResult SaveTable_()
        {
            return SaveTableA_();
        }

        public virtual EBsSaveResult SaveTableA(bool onlydeleted = false)
        {
            if (!SaveEnabled) return EBsSaveResult.SaveSkipped;
            return SaveTableA_(onlydeleted);
        }

        /// <summary>
        /// Saves all added, modified and deleted rows of the table (or only the deleted ones) in one adapter call, after the
        /// before-save events. Rows with a still-new parent are left for later (the caller saves the parent table first). On
        /// error the user can roll back, which rejects every pending change of the table; otherwise the changes stay in memory
        /// (rows the adapter already wrote are accepted) and Error is returned.
        /// </summary>
        protected virtual EBsSaveResult SaveTableA_(bool onlydeleted = false)
        {
            DataTable table = GetTable();
            if (table == null) return EBsSaveResult.SaveSkipped;
            var sqlad = KlonsDataModule.St.GetSqlDataAdapter(table);
            if (sqlad == null)
                throw new Exception("SaveTable failed");

            DataViewRowState st;
            
            if(onlydeleted) st = DataViewRowState.Deleted;
            else st = DataViewRowState.Added | DataViewRowState.ModifiedCurrent | DataViewRowState.Deleted;

            DataRow[] rows = table.Select(null, null, st);
            List<DataRow> rows2 = new List<DataRow>();
            foreach (var dr1 in rows)
            {
                if (dr1.RowState != DataRowState.Detached && !HasNewParent(dr1))
                {
                    rows2.Add(dr1);
                }
            }
            rows = rows2.ToArray();

            OnMyBeforeRowUpdateA(rows);
            
            try
            {
                sqlad.Update(rows);
                ClearAllErrors(rows);
                //Debug.Print("MyBindingSource2.SaveTableA {1} onlydeleted:{0}", onlydeleted, Name2);
                return EBsSaveResult.Saved;
            }
            catch (Exception ex)
            {
                MyException ex2 = ExceptionHelper.TranslateException(ex, table);
                ex2 = new MyException("Neizdevās saglabāt izmaiņas.", ex2);
                var rt = Form_Error.ShowException(ex2, Form_Error.EPromptType.CanRollBack);
                if (rt == Form_Error.EResult.RollBack)
                {
                    try
                    {
                        table.RejectChanges();
                        ClearAllErrors(rows);
                    }
                    catch (Exception)
                    {
                        MyMainFormBase.MyInstance.ShowWarning("Neizdevās atecelt veiktās izmaiņas.");
                        return EBsSaveResult.Error;
                    }
                    return EBsSaveResult.RolledBack;
                }
                return EBsSaveResult.Error;
            }
        }

        /// <summary>Raises the before-save events for all pending rows, as SaveTable would, without saving.</summary>
        public virtual void DoRowEvents()
        {
            DataTable table = GetTable();
            if (table == null) return;

            DataViewRowState st = DataViewRowState.Added | 
                DataViewRowState.ModifiedCurrent | DataViewRowState.Deleted;

            DataRow[] rows = table.Select(null, null, st);
            List<DataRow> rows2 = new List<DataRow>();
            foreach (var dr1 in rows)
            {
                if (dr1.RowState != DataRowState.Detached && !HasNewParent(dr1))
                {
                    rows2.Add(dr1);
                }
            }
            rows = rows2.ToArray();

            OnMyBeforeRowUpdateA(rows);

        }
        /// <summary>Reloads the whole table from the database; -1 (after showing the error) on failure.</summary>
        public int Fill()
        {
            DataTable table = GetTable();
            if (table == null)
                throw new Exception("DataSource not set");

            try
            {
                int k = KlonsDataModule.St.FillTable(table);
                return k;
            }
            catch (Exception ex)
            {
                Exception ex2 = new Exception("Neizdevās nolasīt datus.", ex);
                Form_Error.ShowException(ex2);
                return -1;
            }
        }

        public DbDataAdapter GetSqlDataAdapter()
        {
            DataTable dt = GetTable();
            if (dt == null) return null;

            return KlonsDataModule.St.GetSqlDataAdapter(dt);
        }

        /// <summary>
        /// The table behind this source: the DataView's or JoinView's table, the DataMember table of a DataSet, or the child
        /// table of the relation named by DataMember when the source is chained to another binding source. Resolved through
        /// KlonsDataModule by dataset and table name.
        /// </summary>
        public virtual DataTable GetTable()
        {
            if (DataSource == null) return null;
            
            if (DataSource is DataView)
            {
                var dv = DataSource as DataView;
                return dv.Table;
            }
            if (DataSource is JoinView)
            {
                var jv = DataSource as JoinView;
                return jv.Table;
            }

            if (DataSource == null || string.IsNullOrEmpty(DataMember)) 
                return null;

            string tablename = null;
            DataTable table = null;
            
            DataSet dataset = DataSource as DataSet;

            if (dataset != null)
            {
                tablename = DataMember;
            }
            else
            {
                if (DataSource is MyBindingSource2)
                {
                    table = (DataSource as MyBindingSource2).GetTable();
                    dataset = table.DataSet;  // table is used before the null check below (NullReferenceException instead of null)
                    if (table == null) return null;
                    var relation = table.ChildRelations[DataMember];
                    if (relation == null) return null;
                    tablename = relation.ChildTable.TableName;
                }
                else if (DataSource is BindingSource)
                {
                    dataset = (DataSource as BindingSource).DataSource as DataSet;
                    if (dataset == null) return null;
                    tablename = (DataSource as BindingSource).DataMember;
                    table = dataset.Tables[tablename];
                    var relation = table.ChildRelations[DataMember];
                    if (relation == null) return null;
                    tablename = relation.ChildTable.TableName;
                }
                else
                {
                    return null;
                }
            }

            string datasetname = KlonsDataModule.St.GetDataSetName(dataset);
            if (datasetname == null)
                return null;

            return KlonsDataModule.St.GetDataTable(datasetname, tablename);
        }

        /// <summary>True if the table has any added, modified or deleted row (the whole table, not only the rows this source shows).</summary>
        public bool HasChanges()
        {
            int k1, k2, k3;
            GetStats(out k1, out k2, out k3);
            return (k1 + k2 + k3) > 0;
        }

        public string GetStats()
        {
            DataTable table = GetTable();
            if (table == null) return null;

            int kmod, kadd, kdel;
            GetStats(out kadd, out kmod, out kdel);
            
            return string.Format(
                "mainīti - {0},  jauni - {1},  dzēsti - {2}"
                , kmod, kadd, kdel);
        }

        public void GetStats(out int added, out int modified, out int deleted)
        {
            DataTable table = GetTable();
            DataSetHelper.GetStats(GetTable(), out added, out modified, out deleted);
        }

        public void ShowStats()
        {
            string s = GetStats();
            if (s == null) return;
            MessageBox.Show("Nesaglabātie ieraksti\n  " + s, "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public override void Remove(object value)
        {
            int index = ((IList)this).IndexOf(value);
            if (index != -1)
            {
                RemoveAt(index);
            }
        }
        /// <summary>Deletes the row, then saves it at once if AutoSaveOnDelete and raises MyItemRemoved and MyUpForChecks.</summary>
        public override void RemoveAt(int index)
        {
            object item = ((IList)this)[index];
            base.RemoveAt(index);
            OnMyItemRemoved(new MyItemRemovedEventArgs(item));
            OnMyUpForChecks();
        }

        protected void OnMyItemRemoved(MyItemRemovedEventArgs e)
        {
            if (AutoSaveOnDelete)
            {
                SaveItem(e.Item);
            }
            if (MyItemRemoved != null)
            {
                MyItemRemoved(this, e);
            }
        }

        /// <summary>MyBeforeRowInsert for an Added row, MyBeforeRowSave for a Modified one (nothing for deleted rows).</summary>
        protected void OnMyBeforeRowUpdateA(DataRow datarow)
        {
            if (datarow.RowState == DataRowState.Added)
            {
                OnMyBeforeRowInsert(datarow);
            }
            if (datarow.RowState == DataRowState.Modified)
            {
                OnMyBeforeRowUpdate(datarow);
            }
        }
        protected void OnMyBeforeRowUpdateA(DataRow[] datarow)
        {
            if (datarow == null) return;
            if (MyBeforeRowInsert == null && MyBeforeRowSave == null) return;
            
            foreach (var dr in datarow)
            {
                OnMyBeforeRowUpdateA(dr);
            }
        }

        protected void OnMyBeforeRowInsert(DataRow datarow)
        {
            processingrow = datarow;
            try
            {
                if (MyBeforeRowInsert == null) return;
                MyBeforeRowInsert(new MyRowUpdateEventArgs(datarow));
            }
            finally
            {
                processingrow = null;
            }
        }
        /// <summary>Raises MyRowSaved; exceptions from the handler are swallowed.</summary>
        protected void OnMyRowSaved(DataRow datarow)
        {
            try
            {
                if (MyRowSaved == null) return;
                MyRowSaved(new MyRowSavedEventArgs(datarow));
            }
            catch (Exception) { }
        }

        protected void OnMyBeforeRowUpdate(DataRow datarow)
        {
            processingrow = datarow;
            try
            {
                if (MyBeforeRowSave == null) return;
                MyBeforeRowSave(new MyRowUpdateEventArgs(datarow));
            }
            finally
            {
                processingrow = null;
            }
        }

        protected void OnMyUpForChecks()
        {
            if (MyUpForChecks != null) 
                MyUpForChecks(this, null);
        }

    }


    public class MyItemRemovedEventArgs : EventArgs
    {
        public Object Item { get; private set; }

        public MyItemRemovedEventArgs(Object item)
        {
            this.Item = item;
        }
    }
    public delegate void ItemRmoveEventHandler(Object sender, MyItemRemovedEventArgs e);

    public enum EBsSaveResult
    {
        Saved, SaveSkipped, Error, RolledBack
    }

    public delegate void MyRowUpdateEventHandler(MyRowUpdateEventArgs e);
    public delegate void MyRowSavedEventHandler(MyRowSavedEventArgs e);

    public class MyRowUpdateEventArgs : EventArgs
    {
        public DataRow DataRow { get; private set; }

        public MyRowUpdateEventArgs(DataRow datarow)
        {
            DataRow = datarow;
        }
    }
    public class MyRowSavedEventArgs : EventArgs
    {
        public DataRow DataRow { get; private set; }

        public MyRowSavedEventArgs(DataRow datarow)
        {
            DataRow = datarow;
        }
    }

}
