namespace KlonsM.FormsEI
{
    partial class Form_EdsEinvoiceList
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle1 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle2 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle3 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle4 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle5 = new System.Windows.Forms.DataGridViewCellStyle();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form_EdsEinvoiceList));
            dgvRows = new KlonsLIB.Components.MyDataGridView();
            dgcIssueDate = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcCustomerCompanyId = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcCustomerCompanyName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcSupplierCompanyId = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcSupplierCompanyName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcTotalPayableAmount = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcSource = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcTypeCode = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcReceivedAt = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcMarkSuitableAt = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcMarkUnsuitableAt = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcMarkUnsuitableComment = new System.Windows.Forms.DataGridViewTextBoxColumn();
            cbPartyType = new KlonsLIB.Components.FlatComboBox();
            panel1 = new System.Windows.Forms.Panel();
            toolStrip2 = new System.Windows.Forms.ToolStrip();
            tsbGetList = new System.Windows.Forms.ToolStripDropDownButton();
            tsmiGetByIssueDate = new System.Windows.Forms.ToolStripMenuItem();
            tsmiGetByReceivedAt = new System.Windows.Forms.ToolStripMenuItem();
            tsbMarkAs = new System.Windows.Forms.ToolStripDropDownButton();
            tsbMarkUnsuitable = new System.Windows.Forms.ToolStripMenuItem();
            tsbMarkSuitable = new System.Windows.Forms.ToolStripMenuItem();
            tsbDownloadXml = new System.Windows.Forms.ToolStripButton();
            tsbSetKey = new System.Windows.Forms.ToolStripButton();
            label1 = new System.Windows.Forms.Label();
            cbSuitable = new KlonsLIB.Components.FlatComboBox();
            tbDt2 = new KlonsLIB.Components.MyTextBox();
            tbDt1 = new KlonsLIB.Components.MyTextBox();
            bsRows = new System.Windows.Forms.BindingSource(components);
            ((System.ComponentModel.ISupportInitialize)dgvRows).BeginInit();
            panel1.SuspendLayout();
            toolStrip2.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)bsRows).BeginInit();
            SuspendLayout();
            // 
            // dgvRows
            // 
            dgvRows.AllowUserToAddRows = false;
            dgvRows.AllowUserToDeleteRows = false;
            dgvRows.BackgroundColor = System.Drawing.SystemColors.Control;
            dgvRows.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvRows.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] { dgcIssueDate, dgcCustomerCompanyId, dgcCustomerCompanyName, dgcSupplierCompanyId, dgcSupplierCompanyName, dgcTotalPayableAmount, dgcSource, dgcTypeCode, dgcReceivedAt, dgcMarkSuitableAt, dgcMarkUnsuitableAt, dgcMarkUnsuitableComment });
            dgvRows.Dock = System.Windows.Forms.DockStyle.Fill;
            dgvRows.Location = new System.Drawing.Point(0, 57);
            dgvRows.Name = "dgvRows";
            dgvRows.ReadOnly = true;
            dgvRows.Size = new System.Drawing.Size(927, 338);
            dgvRows.TabIndex = 1;
            // 
            // dgcIssueDate
            // 
            dgcIssueDate.DataPropertyName = "IssueDate";
            dataGridViewCellStyle1.Format = "dd.MM.yyyy";
            dgcIssueDate.DefaultCellStyle = dataGridViewCellStyle1;
            dgcIssueDate.HeaderText = "datums";
            dgcIssueDate.Name = "dgcIssueDate";
            dgcIssueDate.ReadOnly = true;
            dgcIssueDate.Width = 80;
            // 
            // dgcCustomerCompanyId
            // 
            dgcCustomerCompanyId.DataPropertyName = "CustomerCompanyId";
            dgcCustomerCompanyId.HeaderText = "pircēja reģ.nr.";
            dgcCustomerCompanyId.Name = "dgcCustomerCompanyId";
            dgcCustomerCompanyId.ReadOnly = true;
            dgcCustomerCompanyId.Width = 120;
            // 
            // dgcCustomerCompanyName
            // 
            dgcCustomerCompanyName.DataPropertyName = "CustomerCompanyName";
            dgcCustomerCompanyName.HeaderText = "pircējs";
            dgcCustomerCompanyName.Name = "dgcCustomerCompanyName";
            dgcCustomerCompanyName.ReadOnly = true;
            dgcCustomerCompanyName.Width = 200;
            // 
            // dgcSupplierCompanyId
            // 
            dgcSupplierCompanyId.DataPropertyName = "SupplierCompanyId";
            dgcSupplierCompanyId.HeaderText = "piegādātāja reģ.nr.";
            dgcSupplierCompanyId.Name = "dgcSupplierCompanyId";
            dgcSupplierCompanyId.ReadOnly = true;
            dgcSupplierCompanyId.Width = 120;
            // 
            // dgcSupplierCompanyName
            // 
            dgcSupplierCompanyName.DataPropertyName = "SupplierCompanyName";
            dgcSupplierCompanyName.HeaderText = "piegādātājs";
            dgcSupplierCompanyName.Name = "dgcSupplierCompanyName";
            dgcSupplierCompanyName.ReadOnly = true;
            dgcSupplierCompanyName.Width = 200;
            // 
            // dgcTotalPayableAmount
            // 
            dgcTotalPayableAmount.DataPropertyName = "TotalPayableAmount";
            dataGridViewCellStyle2.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle2.Format = "N2";
            dgcTotalPayableAmount.DefaultCellStyle = dataGridViewCellStyle2;
            dgcTotalPayableAmount.HeaderText = "kopā apmaksai";
            dgcTotalPayableAmount.Name = "dgcTotalPayableAmount";
            dgcTotalPayableAmount.ReadOnly = true;
            dgcTotalPayableAmount.Width = 80;
            // 
            // dgcSource
            // 
            dgcSource.DataPropertyName = "Source";
            dgcSource.HeaderText = "kanāls";
            dgcSource.Name = "dgcSource";
            dgcSource.ReadOnly = true;
            dgcSource.Width = 90;
            // 
            // dgcTypeCode
            // 
            dgcTypeCode.DataPropertyName = "TypeCode";
            dgcTypeCode.HeaderText = "kods";
            dgcTypeCode.Name = "dgcTypeCode";
            dgcTypeCode.ReadOnly = true;
            dgcTypeCode.Width = 60;
            // 
            // dgcReceivedAt
            // 
            dgcReceivedAt.DataPropertyName = "ReceivedAt";
            dataGridViewCellStyle3.Format = "dd.MM.yyyy";
            dgcReceivedAt.DefaultCellStyle = dataGridViewCellStyle3;
            dgcReceivedAt.HeaderText = "nosūtīts: datums";
            dgcReceivedAt.Name = "dgcReceivedAt";
            dgcReceivedAt.ReadOnly = true;
            dgcReceivedAt.Width = 80;
            // 
            // dgcMarkSuitableAt
            // 
            dgcMarkSuitableAt.DataPropertyName = "MarkSuitableAt";
            dataGridViewCellStyle4.Format = "dd.MM.yyyy";
            dgcMarkSuitableAt.DefaultCellStyle = dataGridViewCellStyle4;
            dgcMarkSuitableAt.HeaderText = "derīgs: datums";
            dgcMarkSuitableAt.Name = "dgcMarkSuitableAt";
            dgcMarkSuitableAt.ReadOnly = true;
            dgcMarkSuitableAt.Width = 80;
            // 
            // dgcMarkUnsuitableAt
            // 
            dgcMarkUnsuitableAt.DataPropertyName = "MarkUnsuitableAt";
            dataGridViewCellStyle5.Format = "dd.MM.yyyy";
            dgcMarkUnsuitableAt.DefaultCellStyle = dataGridViewCellStyle5;
            dgcMarkUnsuitableAt.HeaderText = "nederīgs: datums";
            dgcMarkUnsuitableAt.Name = "dgcMarkUnsuitableAt";
            dgcMarkUnsuitableAt.ReadOnly = true;
            dgcMarkUnsuitableAt.Width = 80;
            // 
            // dgcMarkUnsuitableComment
            // 
            dgcMarkUnsuitableComment.DataPropertyName = "MarkUnsuitableComment";
            dgcMarkUnsuitableComment.HeaderText = "nederīgs: iemesls";
            dgcMarkUnsuitableComment.Name = "dgcMarkUnsuitableComment";
            dgcMarkUnsuitableComment.ReadOnly = true;
            dgcMarkUnsuitableComment.Width = 200;
            // 
            // cbPartyType
            // 
            cbPartyType.BorderColor = System.Drawing.SystemColors.ControlDarkDark;
            cbPartyType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            cbPartyType.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            cbPartyType.FormattingEnabled = true;
            cbPartyType.Items.AddRange(new object[] { "Visi", "Pircēji", "Piegādātāji" });
            cbPartyType.Location = new System.Drawing.Point(348, 2);
            cbPartyType.Name = "cbPartyType";
            cbPartyType.Size = new System.Drawing.Size(144, 24);
            cbPartyType.TabIndex = 4;
            cbPartyType.SelectedIndexChanged += cbPartyType_SelectedIndexChanged;
            // 
            // panel1
            // 
            panel1.Controls.Add(toolStrip2);
            panel1.Controls.Add(label1);
            panel1.Controls.Add(cbSuitable);
            panel1.Controls.Add(cbPartyType);
            panel1.Controls.Add(tbDt2);
            panel1.Controls.Add(tbDt1);
            panel1.Dock = System.Windows.Forms.DockStyle.Top;
            panel1.Location = new System.Drawing.Point(0, 0);
            panel1.Name = "panel1";
            panel1.Size = new System.Drawing.Size(927, 57);
            panel1.TabIndex = 0;
            // 
            // toolStrip2
            // 
            toolStrip2.Dock = System.Windows.Forms.DockStyle.None;
            toolStrip2.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { tsbGetList, tsbMarkAs, tsbDownloadXml, tsbSetKey });
            toolStrip2.Location = new System.Drawing.Point(0, 30);
            toolStrip2.Name = "toolStrip2";
            toolStrip2.Size = new System.Drawing.Size(452, 27);
            toolStrip2.TabIndex = 0;
            toolStrip2.Text = "toolStrip2";
            // 
            // tsbGetList
            // 
            tsbGetList.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            tsbGetList.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { tsmiGetByIssueDate, tsmiGetByReceivedAt });
            tsbGetList.Image = (System.Drawing.Image)resources.GetObject("tsbGetList.Image");
            tsbGetList.ImageTransparentColor = System.Drawing.Color.Magenta;
            tsbGetList.Name = "tsbGetList";
            tsbGetList.Size = new System.Drawing.Size(92, 24);
            tsbGetList.Text = "Lejuplādēt";
            // 
            // tsmiGetByIssueDate
            // 
            tsmiGetByIssueDate.Name = "tsmiGetByIssueDate";
            tsmiGetByIssueDate.Size = new System.Drawing.Size(243, 24);
            tsmiGetByIssueDate.Text = "pēc izrakstīšanas datuma";
            tsmiGetByIssueDate.Click += tsmiGetByIssueDate_Click;
            // 
            // tsmiGetByReceivedAt
            // 
            tsmiGetByReceivedAt.Name = "tsmiGetByReceivedAt";
            tsmiGetByReceivedAt.Size = new System.Drawing.Size(243, 24);
            tsmiGetByReceivedAt.Text = "pēc nosūtīšanas datuma";
            tsmiGetByReceivedAt.Click += tsmiGetByReceivedAt_Click;
            // 
            // tsbMarkAs
            // 
            tsbMarkAs.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            tsbMarkAs.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { tsbMarkUnsuitable, tsbMarkSuitable });
            tsbMarkAs.Image = (System.Drawing.Image)resources.GetObject("tsbMarkAs.Image");
            tsbMarkAs.ImageTransparentColor = System.Drawing.Color.Magenta;
            tsbMarkAs.Name = "tsbMarkAs";
            tsbMarkAs.Size = new System.Drawing.Size(74, 24);
            tsbMarkAs.Text = "Atzīmēt";
            // 
            // tsbMarkUnsuitable
            // 
            tsbMarkUnsuitable.Name = "tsbMarkUnsuitable";
            tsbMarkUnsuitable.Size = new System.Drawing.Size(156, 24);
            tsbMarkUnsuitable.Text = "kā nederīgu";
            tsbMarkUnsuitable.Click += tsbMarkUnsuitable_Click;
            // 
            // tsbMarkSuitable
            // 
            tsbMarkSuitable.Name = "tsbMarkSuitable";
            tsbMarkSuitable.Size = new System.Drawing.Size(156, 24);
            tsbMarkSuitable.Text = "kā derīgu";
            tsbMarkSuitable.Click += tsbMarkSuitable_Click;
            // 
            // tsbDownloadXml
            // 
            tsbDownloadXml.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            tsbDownloadXml.Name = "tsbDownloadXml";
            tsbDownloadXml.Size = new System.Drawing.Size(111, 24);
            tsbDownloadXml.Text = "Lejuplādēt xml";
            tsbDownloadXml.Click += tsbDownloadXml_Click;
            // 
            // tsbSetKey
            // 
            tsbSetKey.Alignment = System.Windows.Forms.ToolStripItemAlignment.Right;
            tsbSetKey.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            tsbSetKey.Image = (System.Drawing.Image)resources.GetObject("tsbSetKey.Image");
            tsbSetKey.ImageTransparentColor = System.Drawing.Color.Magenta;
            tsbSetKey.Margin = new System.Windows.Forms.Padding(100, 1, 0, 2);
            tsbSetKey.Name = "tsbSetKey";
            tsbSetKey.Size = new System.Drawing.Size(63, 24);
            tsbSetKey.Text = "Atslēga";
            tsbSetKey.Click += tsbSetKey_Click;
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new System.Drawing.Point(3, 5);
            label1.Name = "label1";
            label1.Size = new System.Drawing.Size(114, 17);
            label1.TabIndex = 1;
            label1.Text = "Datums no - līdz:";
            // 
            // cbSuitable
            // 
            cbSuitable.BorderColor = System.Drawing.SystemColors.ControlDarkDark;
            cbSuitable.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            cbSuitable.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            cbSuitable.FormattingEnabled = true;
            cbSuitable.Items.AddRange(new object[] { "Nenoteikts", "Derīgs", "Nederīgs" });
            cbSuitable.Location = new System.Drawing.Point(508, 3);
            cbSuitable.Name = "cbSuitable";
            cbSuitable.Size = new System.Drawing.Size(144, 24);
            cbSuitable.TabIndex = 5;
            cbSuitable.SelectedIndexChanged += cbSuitable_SelectedIndexChanged;
            // 
            // tbDt2
            // 
            tbDt2.BorderColor = System.Drawing.SystemColors.ControlDarkDark;
            tbDt2.IsDate = true;
            tbDt2.Location = new System.Drawing.Point(228, 3);
            tbDt2.Name = "tbDt2";
            tbDt2.Size = new System.Drawing.Size(99, 23);
            tbDt2.TabIndex = 3;
            // 
            // tbDt1
            // 
            tbDt1.BorderColor = System.Drawing.SystemColors.ControlDarkDark;
            tbDt1.IsDate = true;
            tbDt1.Location = new System.Drawing.Point(123, 3);
            tbDt1.Name = "tbDt1";
            tbDt1.Size = new System.Drawing.Size(99, 23);
            tbDt1.TabIndex = 2;
            // 
            // Form_EdsEinvoiceList
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(927, 395);
            Controls.Add(dgvRows);
            Controls.Add(panel1);
            Name = "Form_EdsEinvoiceList";
            Text = "EDS e-rēķinu saraksts";
            Load += Form_EdsEinvoiceList_Load;
            ((System.ComponentModel.ISupportInitialize)dgvRows).EndInit();
            panel1.ResumeLayout(false);
            panel1.PerformLayout();
            toolStrip2.ResumeLayout(false);
            toolStrip2.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)bsRows).EndInit();
            ResumeLayout(false);
        }

        #endregion

        private KlonsLIB.Components.MyDataGridView dgvRows;
        private KlonsLIB.Components.FlatComboBox cbPartyType;
        private System.Windows.Forms.Panel panel1;
        private System.Windows.Forms.Label label1;
        private KlonsLIB.Components.MyTextBox tbDt2;
        private KlonsLIB.Components.MyTextBox tbDt1;
        private KlonsLIB.Components.FlatComboBox cbSuitable;
        private System.Windows.Forms.BindingSource bsRows;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcIssueDate;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcCustomerCompanyId;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcCustomerCompanyName;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcSupplierCompanyId;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcSupplierCompanyName;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcTotalPayableAmount;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcSource;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcTypeCode;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcReceivedAt;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcMarkSuitableAt;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcMarkUnsuitableAt;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcMarkUnsuitableComment;
        private System.Windows.Forms.ToolStrip toolStrip2;
        private System.Windows.Forms.ToolStripDropDownButton tsbGetList;
        private System.Windows.Forms.ToolStripMenuItem tsmiGetByIssueDate;
        private System.Windows.Forms.ToolStripMenuItem tsmiGetByReceivedAt;
        private System.Windows.Forms.ToolStripButton tsbDownloadXml;
        private System.Windows.Forms.ToolStripButton tsbSetKey;
        private System.Windows.Forms.ToolStripDropDownButton tsbMarkAs;
        private System.Windows.Forms.ToolStripMenuItem tsbMarkUnsuitable;
        private System.Windows.Forms.ToolStripMenuItem tsbMarkSuitable;
    }
}