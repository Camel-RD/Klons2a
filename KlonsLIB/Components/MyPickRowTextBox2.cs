using System;
using System.ComponentModel;
using System.Data;
using System.Diagnostics.Contracts;
using System.Globalization;
using System.Windows.Forms;
using KlonsLIB.Data;
using KlonsLIB.Misc;

namespace KlonsLIB.Components
{
    /// <summary>
    /// Text box that picks a row from a list (a BindingSource over a DataTable): the code pickers for accounts, partners,
    /// stores, document types etc., standalone and as the editing control of MyDgvTextboxColumn2 and the MySourceGrid
    /// pick-row cells. Typing autocompletes from the first item whose DisplayMember starts with the text (case-insensitive)
    /// and selects it; after Delete/Backspace only an exact match counts, so deleting the completed tail leaves no selection.
    /// With LimitToList, text that matches no item clears the selection (SelectedIndex = -1); without it the text stays as
    /// free input. SelectedValue is the ValueMember of the selected row. SyncPosition moves the list's position along with
    /// the selection (and follows it back). F4 or the button raises ButtonClicked (forms open the full picker); Esc clears;
    /// Enter on an exact match raises RowSelectedEvent; Up/Down step through the list.
    /// </summary>
    public class MyPickRowTextBox2 : TextBoxWithButton
    {

        private int selectedIndex = -1;
        private object dataSource = null;
        private string dataMember = null;
        private string valueMember = "";
        private string displayMember = "";
        private bool syncPosition = true;
        private int valueColumnNr = -1;
        private int displayColumnNr = -1;

        private ListChangedEventHandler listChangedHandler;
        private EventHandler positionChangedHandler;


        public MyPickRowTextBox2()
        {
            listChangedHandler = new ListChangedEventHandler(dataManager_ListChanged);
            positionChangedHandler = new EventHandler(dataManager_PositionChanged);
        }

        //[TypeConverter("System.Windows.Forms.Design.DataSourceConverter, System.Design")]
        [Category("Data")]
        [DefaultValue(null)]
        [AttributeProvider(typeof(IListSource))]
        public object DataSource
        {
            get
            {
                return this.dataSource;
            }
            set
            {
                if (this.dataSource != value)
                {
                    this.dataSource = value;
                    tryDataBinding();
                }
            }
        }


        [Category("Data")]
        [Editor("System.Windows.Forms.Design.DataMemberListEditor, System.Design", "System.Drawing.Design.UITypeEditor, System.Drawing")]
        [DefaultValue("")]
        public string DataMember
        {
            get { return this.dataMember; }
            set
            {
                if (this.dataMember != value)
                {
                    this.dataMember = value;
                    tryDataBinding();
                }
            }
        }

        [DefaultValue("")]
        [Editor("System.Windows.Forms.Design.DataMemberFieldEditor, System.Design", "System.Drawing.Design.UITypeEditor, System.Drawing")]
        [Category("Data")]
        public string ValueMember
        {
            get { return valueMember; }
            set
            {
                valueMember = value;
                valueColumnNr = -1;
            }
        }

        [DefaultValue("")]
        [Editor("System.Windows.Forms.Design.DataMemberFieldEditor, System.Design", "System.Drawing.Design.UITypeEditor, System.Drawing")]
        [Category("Data")]
        public string DisplayMember 
        { 
            get { return displayMember; }
            set
            {
                displayMember = value;
                displayColumnNr = -1;
            }
        }

        [DefaultValue(true)]
        [Category("Data")]
        public bool SyncPosition
        {
            get { return syncPosition; }
            set { syncPosition = value; }
        }

        [DefaultValue(true)]
        [Category("Data")]
        public bool LimitToList { get; set; } = true;

        protected override void OnBindingContextChanged(EventArgs e)
        {
            this.tryDataBinding();
            base.OnBindingContextChanged(e);
        }

        private bool IsInPositionChanged = false;
        private bool isInSetSelectedIndex = false;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        /// <summary>
        /// Index of the selected item in the list, -1 for none. Setting it updates Text (and the list position with SyncPosition)
        /// and raises SelectedIndexChanged. Needs the data manager: the range check runs before the null check, so a new value
        /// with no list bound throws.
        /// </summary>
        public int SelectedIndex
        {
            get { return selectedIndex; }
            set
            {
                if (selectedIndex == value) return;
                selectedIndex = value;

                if (selectedIndex < 0) selectedIndex = -1;
                if (selectedIndex >= dataManager.Count)
                    selectedIndex = dataManager.Count - 1;

                if (dataManager == null || isInSetSelectedIndex || IsInPositionChanged) return;

                isInSetSelectedIndex = true;

                if (SyncPosition)
                {
                    int k = selectedIndex;
                    if (k == -1) k = 0;
                    try
                    {
                        dataManager.Position = k;
                    }
                    catch (Exception)
                    {
                    }
                }

                if (selectedIndex == -1 && Text != null)
                {
                    Text = null;
                }
                if (selectedIndex > -1)
                {
                    var s = GetDisplayText(selectedIndex);
                    if (Text != s) Text = s;
                }

                isInSetSelectedIndex = false;

                OnSelectedIndexChanged();
            }
        }

        /// <summary>With SyncPosition, a position change of the list (e.g. from a picker grid on the same source) selects that item.</summary>
        private void dataManager_PositionChanged(object sender, EventArgs e)
        {
            if (!SyncPosition) return;
            if (IsInPositionChanged || isInSetSelectedIndex) return;
            IsInPositionChanged = true;
            try
            {
                Text = GetDisplayText(dataManager.Position);
                if (SelectedIndex != dataManager.Position)
                    SelectedIndex = dataManager.Position;
            }
            finally
            {
                IsInPositionChanged = false;
            }
        }

        public event EventHandler SelectedIndexChanged;

        protected virtual void OnSelectedIndexChanged()
        {
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }

        private CurrencyManager dataManager;

        private void tryDataBinding()
        {
            if (this.DataSource == null ||
                base.BindingContext == null)
                return;
            
            CurrencyManager cm;
            try
            {
                cm = (CurrencyManager)
                      base.BindingContext[this.DataSource,
                                          this.DataMember];
            }
            catch (System.ArgumentException)
            {
                // If no CurrencyManager was found
                return;
            }

            if (this.dataManager != cm)
            {
                if (this.dataManager != null)
                {
                    this.dataManager.ListChanged -= listChangedHandler;
                    this.dataManager.PositionChanged -= positionChangedHandler;
                    valueColumnNr = -1;
                    displayColumnNr = -1;
                }

                this.dataManager = cm;

                if (this.dataManager != null)
                {
                    this.dataManager.ListChanged += listChangedHandler;
                    this.dataManager.PositionChanged += positionChangedHandler;
                }
            }
        }


        /// <summary>
        /// A list reset (refill, filter or sort change) clears the text and the selection without raising SelectedIndexChanged;
        /// the owner has to set the value again.
        /// </summary>
        private void dataManager_ListChanged(object sender, ListChangedEventArgs e)
        {
            if (e.ListChangedType == ListChangedType.Reset)
            {
                Text = "";
                selectedIndex = -1;
            }
        }

        /// <summary>True if the list is a BindingSource sorted ascending by DisplayMember (then FindString can use binary search).</summary>
        protected virtual bool IsDataSourceSortedByDisplayMember()
        {
            if (!((dataSource is BindingSource bs) && bs.IsSorted)) return false;
            if (bs.SortDescriptions.Count == 0) return false;
            if (bs.SortDescriptions[0].PropertyDescriptor.Name != displayMember) return false;
            if (bs.SortDescriptions[0].SortDirection != ListSortDirection.Ascending) return false;
            return true;
        }

        /// <summary>
        /// Index of the first item whose display text starts with s (case-insensitive), -1 if none. The last item is tried first
        /// for an exact match; binary search only when the list is sorted by DisplayMember.
        /// </summary>
        private int FindString(string s)
        {
            if (dataManager == null || s == null) return -1;
            int k = dataManager.List.Count;
            if (string.Compare(s, GetDisplayText(k - 1), true) == 0)
                return k - 1;
            if (IsDataSourceSortedByDisplayMember())
                return FindStringSorted(s);
            return FindStringSimple(s);
        }

        /// <summary>
        /// Index of the item whose display text equals s (case-insensitive). Binary search only when the list is sorted by
        /// DisplayMember; a list sorted by something else (e.g. document types sorted by ID, shown by CODE) is searched item
        /// by item.
        /// </summary>
        private int FindStringExact(string s)
        {
            if (dataManager == null || string.IsNullOrEmpty(s)) return -1;
            int k = dataManager.List.Count;
            if (string.Compare(s, GetDisplayText(k - 1), true) == 0)
                return k - 1;
            if (IsDataSourceSortedByDisplayMember())
                return FindStringExactSorted(s);
            return FindStringExactSimple(s);
        }

        private int FindStringSimple(string s)
        {

            if (dataManager == null) return -1;
            string s1;
            for (int i = 0; i < dataManager.List.Count; i++)
            {
                s1 = GetDisplayText(i);
                if (s.Length > s1.Length) continue;
                if (string.Compare(s, s1.Substring(0, s.Length), true) == 0)
                {
                    return i;
                }
            }
            return -1;
        }

        private int FindStringExactSimple(string s)
        {
            if (dataManager == null) return -1;
            for (int i = 0; i < dataManager.List.Count; i++)
            {
                if (string.Compare(s, GetDisplayText(i), true) == 0)
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>
        /// Comparison for the binary searches: current culture, ignoring case, kana type and width, the options a
        /// case-insensitive DataTable sorts with, so the search follows the list's order (diacritics count: ā after a).
        /// </summary>
        int MyCompare(string s1, string s2)
        {
            int ret = string.Compare(s1, s2, CultureInfo.CurrentCulture, CompareOptions.IgnoreCase | CompareOptions.IgnoreKanaType | CompareOptions.IgnoreWidth);
            return ret;
        }

        /// <summary>Binary search: exact match, else the item at the insertion point if it starts with s.</summary>
        private int FindStringSorted(string s)
        {
            if (dataManager == null) return -1;
            if (string.IsNullOrEmpty(s)) return -1;
            int k1 = 0;
            int k2 = dataManager.List.Count - 1;
            int khi = k2;
            if (k2 == -1) return -1;
            string s1;
            int m;
            while (k1 <= k2)
            {
                int k3 = (k1 + k2) / 2;
                s1 = GetDisplayText(k3);
                m = MyCompare(s, s1);
                if (m == 0) return k3;
                if (m < 0)
                {
                    k2 = k3 - 1;
                }
                else
                {
                    k1 = k3 + 1;
                }
            }
            if (k1 > khi) return -1;
            s1 = GetDisplayText(k1);
            if (s1.Length < s.Length) return -1;
            s1 = s1.Substring(0, s.Length);
            m = MyCompare(s, s1);
            if (m == 0) return k1;
            return -1;
        }

        private int FindStringExactSorted(string s)
        {
            if (dataManager == null) return -1;
            if (string.IsNullOrEmpty(s)) return -1;
            int k1 = 0;
            int k2 = dataManager.List.Count - 1;
            int khi = k2;
            if (k2 == -1) return -1;
            string s1;
            while (k1 <= k2)
            {
                int k3 = (k1 + k2) / 2;
                s1 = GetDisplayText(k3);
                int m = MyCompare(s, s1);
                if (m == 0) return k3;
                if (m < 0)
                {
                    k2 = k3 - 1;
                }
                else
                {
                    k1 = k3 + 1;
                }
            }
            return -1;
        }

        public int FindValueSimple(object value)
        {
            if (dataManager == null) return -1;
            for (int i = 0; i < dataManager.List.Count; i++)
            {
                if (object.Equals(value, GetValue(i)))
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>
        /// Display text for a value: by primary-key lookup in the table when ValueMember is its single-column key (true with
        /// null text for a DBNull display value), otherwise by a linear search of the list; false if the value is not there.
        /// </summary>
        public bool GetDisplayTextX(object value, out string displaytext)
        {
            displaytext = null;
            var rt = GetDisplayValueXa(value, out object displayvalue);
            if (rt == EFindDisplayValueXaResult.NoMatch) return false;
            if (rt == EFindDisplayValueXaResult.OK)
            {
                if (displayvalue == DBNull.Value || displayvalue == null)
                    return true;
                displaytext = displayvalue.ToString();
                return true;
            }
            if (rt == EFindDisplayValueXaResult.NotTable)
            {
                int k = FindValueSimple(value);
                if (k == -1) return false;
                displaytext = GetDisplayText(k);
            }
            return true;
        }

        public enum EFindDisplayValueXaResult { NotTable, NoMatch, OK}
        public EFindDisplayValueXaResult GetDisplayValueXa(object value, out object displayvalue)
        {
            displayvalue = null;
            if (DataSource == null || ValueMember.IsNOE() || displayMember.IsNOE()) 
                return EFindDisplayValueXaResult.NotTable;
            if (!(DataSource is BindingSource bs)) return EFindDisplayValueXaResult.NotTable;
            DataTable table = null;
            if ((bs.DataSource is DataTable dt)) table = dt;
            else if (bs is MyBindingSource2 bs2) table = bs2.GetTable();
            else if (bs.DataSource is DataView dv) table = dv.Table;
            if (table == null) return EFindDisplayValueXaResult.NotTable;
            if (table.PrimaryKey.Length != 1) return EFindDisplayValueXaResult.NotTable;
            if (table.PrimaryKey[0].ColumnName != ValueMember) return EFindDisplayValueXaResult.NotTable;
            if (!table.Columns.Contains(DisplayMember)) return EFindDisplayValueXaResult.NotTable;
            var dr = table.Rows.Find(value);
            if (dr == null) return EFindDisplayValueXaResult.NoMatch;
            displayvalue = dr[displayMember];
            return EFindDisplayValueXaResult.OK;
        }

        private int FindValueAsString(string value)
        {
            if (string.IsNullOrEmpty(value)) return -1;
            if (dataManager == null) return -1;
            for (int i = 0; i < dataManager.List.Count; i++)
            {
                object o = GetValue(i);
                if (o == null) continue;
                if (value == o.ToString())
                    return i;
            }
            return -1;
        }

        /// <summary>
        /// Display text of list item nr ("" if out of range). DisplayMember/ValueMember are resolved to a column index once; an
        /// unknown name falls back to column 0.
        /// </summary>
        public string GetDisplayText(int nr)
        {
            try
            {
                string s = GetDisplayTextA(nr);
                return s == null ? "" : s;
            }
            catch (Exception)
            {
                return "";
            }
        }

        private string GetDisplayTextA(int nr)
        {
            if (dataManager == null || nr == -1 || nr >= dataManager.List.Count) return null;
            DataRowView rv = dataManager.List[nr] as DataRowView;
            if (rv == null) return null;
            if (displayColumnNr == -1)
                displayColumnNr = rv.Row.Table.Columns.IndexOf(DisplayMember);
            if(displayColumnNr == -1) displayColumnNr = 0;
            return rv.Row[displayColumnNr].ToString();
        }

        private object GetValue(int nr)
        {
            if (dataManager == null || nr == -1 || nr >= dataManager.List.Count) return null;
            try
            {
                DataRowView rv = dataManager.List[nr] as DataRowView;
                if (rv == null) return null;
                if (valueColumnNr == -1)
                    valueColumnNr = rv.Row.Table.Columns.IndexOf(ValueMember);
                if (valueColumnNr == -1) valueColumnNr = 0;
                return rv.Row[valueColumnNr];
            }
            catch (Exception)
            {
                return null;
            }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public object SelectedItem
        {
            get
            {
                if (dataManager == null || SelectedIndex == -1 || SelectedIndex >= dataManager.List.Count) return null;
                var rv = dataManager.List[SelectedIndex];
                return rv;
            }
        }

        [
            DefaultValue(null),
            Browsable(false),
            DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden),
            Bindable(true),
            Category("Data")
        ]
        public object SelectedValue
        {
            get
            {
                if (SelectedIndex == -1) return null;
                var o = GetValue(SelectedIndex);
                if (o == null) return null;
                return o;
            }
            set
            {
                if (value == null)
                {
                    SelectedIndex = -1;
                    if(Text != null) 
                        Text = null;
                    return;
                }
                int k = FindValueSimple(value);
                SelectedIndex = k;
            }
        }

        [
            DefaultValue(null),
            Browsable(false),
            DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden),
            Bindable(true),
            Category("Data")
        ]
        /// <summary>
        /// The selected value as text. The setter looks the value up by its ToString() and sets only the index field: no Text
        /// update and no SelectedIndexChanged.
        /// </summary>
        public object SelectedValueAsString
        {
            get
            {
                if (SelectedIndex == -1) return null;
                var o = GetValue(SelectedIndex);
                if (o == null) return null;
                return o.ToString();
            }
            set
            {
                if (value == null)
                {
                    SelectedIndex = -1;
                    return;
                }
                int k = FindValueAsString(value as string);
                selectedIndex = k;
            }
        }

        /// <summary>Esc clears the text and raises RowSelectedEvent with -1.</summary>
        protected override void OnPreviewKeyDown(PreviewKeyDownEventArgs e)
        {
            if (ReadOnly)
            {
                base.OnPreviewKeyDown(e);
                return;
            }
            if (e.KeyCode == Keys.Escape)
            {
                Text = "";
                OnRowSelectedEvent(-1, null);
                return;
            }
            base.OnPreviewKeyDown(e);
        }

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Return)
            {
                int k = FindStringExact(Text);
                if (k > -1)
                {
                    OnRowSelectedEvent(k, Text);
                    e.Handled = true;
                    return;
                }
            }
            base.OnKeyPress(e);
        }

        /// <summary>F4 = button click (picker); Up/Down move the list position (SyncPosition) or the selected index.</summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F4)
            {
                OnButtonClicked(EventArgs.Empty);
                e.Handled = true;
            }

            if (ReadOnly)
            {
                base.OnKeyDown(e);
                return;
            }

            if (e.KeyCode == Keys.Delete || e.KeyCode == Keys.Back)
            {
                doOnTextChangedDelBackKey = true;
            }

            int k = 0;
            if (e.KeyCode == Keys.Up) k = -1;
            if (e.KeyCode == Keys.Down) k = 1;
            if (dataManager != null && k != 0)
            {
                base.OnKeyDown(e);
                if (e.Handled) return;
                if (SyncPosition)
                    dataManager.Position = dataManager.Position + k;
                else
                    SelectedIndex = SelectedIndex + k;
                e.Handled = true;
                return;
            }
            base.OnKeyDown(e);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            if (ReadOnly)
            {
                base.OnKeyUp(e);
                return;
            }
            if (e.KeyCode == Keys.Delete || e.KeyCode == Keys.Back)
            {
                doOnTextChangedDelBackKey = false;

            }
            base.OnKeyUp(e);
        }

        private bool isInOnTextChanged = false;
        private bool doOnTextChangedDelBackKey = false;

        /// <summary>
        /// Autocomplete: after typing, the first item starting with the text is selected and its rest appended as selected text;
        /// after Delete/Backspace only an exact match is selected. No match: with LimitToList the selection is cleared (raises
        /// SelectedIndexChanged), without it only the index field is reset.
        /// </summary>
        protected override void OnTextChanged(EventArgs e)
        {
            if (IsInPositionChanged || isInSetSelectedIndex || isInOnTextChanged)
            {
                base.OnTextChanged(e);
                return;
            }

            isInOnTextChanged = true;

            string sTypedText = Text;
            int iFoundIndex;

            if (doOnTextChangedDelBackKey)
            {
                doOnTextChangedDelBackKey = false;
                iFoundIndex = FindStringExact(sTypedText);
            }
            else
            {
                iFoundIndex = FindString(sTypedText);
            }
            if (iFoundIndex >= 0 && !Text.IsNOE())
            {
                string sFoundText = GetDisplayText(iFoundIndex);
                string sAppendText = sFoundText.Substring(sTypedText.Length);
                AppendText(sAppendText);
                SelectedIndex = iFoundIndex;
                SelectionStart = sTypedText.Length;
                SelectionLength = sAppendText.Length;
            }
            else
            {
                if (LimitToList)
                {
                    SelectedIndex = -1;
                }
                else
                {
                    selectedIndex = -1;
                }
            }

            isInOnTextChanged = false;
         
            base.OnTextChanged(e);
        }

        protected override void OnEnter(EventArgs e)
        {
            base.OnEnter(e);
            SelectAll();
        }

        public event RowSelectedEventHandler RowSelectedEvent;
        protected void OnRowSelectedEvent(int rownr, string value)
        {
            if (RowSelectedEvent != null)
                RowSelectedEvent(this, new RowSelectedEventArgs(rownr, value));
        }
    }


}
