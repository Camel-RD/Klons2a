namespace KlonsF.FormsReportParams
{
    partial class FormRep_SalAkts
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormRep_SalAkts));
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle1 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle2 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle3 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle4 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle5 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle6 = new System.Windows.Forms.DataGridViewCellStyle();
            bsRows = new System.Windows.Forms.BindingSource(components);
            panel1 = new System.Windows.Forms.Panel();
            toolStrip1 = new System.Windows.Forms.ToolStrip();
            tsiSelect = new System.Windows.Forms.ToolStripDropDownButton();
            tsiSelectNone = new System.Windows.Forms.ToolStripMenuItem();
            tsiSelectAll = new System.Windows.Forms.ToolStripMenuItem();
            tsiPrint = new System.Windows.Forms.ToolStripDropDownButton();
            tsiPrintAll = new System.Windows.Forms.ToolStripMenuItem();
            tsiPrintSelected = new System.Windows.Forms.ToolStripMenuItem();
            tsiPrintCurrent = new System.Windows.Forms.ToolStripMenuItem();
            tsiExport = new System.Windows.Forms.ToolStripDropDownButton();
            tsiExportAll = new System.Windows.Forms.ToolStripMenuItem();
            tsiExportSelected = new System.Windows.Forms.ToolStripMenuItem();
            tsiExportCurrent = new System.Windows.Forms.ToolStripMenuItem();
            lbTitle = new System.Windows.Forms.Label();
            label5 = new System.Windows.Forms.Label();
            label4 = new System.Windows.Forms.Label();
            label3 = new System.Windows.Forms.Label();
            label2 = new System.Windows.Forms.Label();
            label1 = new System.Windows.Forms.Label();
            cbSignature = new System.Windows.Forms.ComboBox();
            tbDaysWait = new KlonsLIB.Components.MyTextBox();
            tbEmail = new KlonsLIB.Components.MyTextBox();
            tbPhone = new KlonsLIB.Components.MyTextBox();
            tbDate1 = new KlonsLIB.Components.MyTextBox();
            dgvRows = new KlonsLIB.Components.MyDataGridView();
            dgcSelected = new KlonsLIB.Components.MyDgvCheckBoxColumn();
            dgcAc = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcRegNr = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcDb0 = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcCr0 = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcDb1 = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcCr1 = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcDb2 = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcCr2 = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcAddr = new System.Windows.Forms.DataGridViewTextBoxColumn();
            ((System.ComponentModel.ISupportInitialize)bsRows).BeginInit();
            panel1.SuspendLayout();
            toolStrip1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dgvRows).BeginInit();
            SuspendLayout();
            // 
            // panel1
            // 
            panel1.Controls.Add(toolStrip1);
            panel1.Controls.Add(lbTitle);
            panel1.Controls.Add(label5);
            panel1.Controls.Add(label4);
            panel1.Controls.Add(label3);
            panel1.Controls.Add(label2);
            panel1.Controls.Add(label1);
            panel1.Controls.Add(cbSignature);
            panel1.Controls.Add(tbDaysWait);
            panel1.Controls.Add(tbEmail);
            panel1.Controls.Add(tbPhone);
            panel1.Controls.Add(tbDate1);
            panel1.Dock = System.Windows.Forms.DockStyle.Top;
            panel1.Location = new System.Drawing.Point(0, 0);
            panel1.Name = "panel1";
            panel1.Size = new System.Drawing.Size(918, 138);
            panel1.TabIndex = 0;
            // 
            // toolStrip1
            // 
            toolStrip1.Dock = System.Windows.Forms.DockStyle.Bottom;
            toolStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { tsiSelect, tsiPrint, tsiExport });
            toolStrip1.Location = new System.Drawing.Point(0, 111);
            toolStrip1.Name = "toolStrip1";
            toolStrip1.Size = new System.Drawing.Size(918, 27);
            toolStrip1.TabIndex = 9;
            toolStrip1.Text = "toolStrip1";
            // 
            // tsiSelect
            // 
            tsiSelect.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            tsiSelect.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { tsiSelectNone, tsiSelectAll });
            tsiSelect.Image = (System.Drawing.Image)resources.GetObject("tsiSelect.Image");
            tsiSelect.ImageTransparentColor = System.Drawing.Color.Magenta;
            tsiSelect.Name = "tsiSelect";
            tsiSelect.Size = new System.Drawing.Size(74, 24);
            tsiSelect.Text = "Atzīmēt";
            // 
            // tsiSelectNone
            // 
            tsiSelectNone.Name = "tsiSelectNone";
            tsiSelectNone.Size = new System.Drawing.Size(132, 24);
            tsiSelectNone.Text = "Nevienu";
            tsiSelectNone.Click += tsiSelectNone_Click;
            // 
            // tsiSelectAll
            // 
            tsiSelectAll.Name = "tsiSelectAll";
            tsiSelectAll.Size = new System.Drawing.Size(132, 24);
            tsiSelectAll.Text = "Visus";
            tsiSelectAll.Click += tsiSelectAll_Click;
            // 
            // tsiPrint
            // 
            tsiPrint.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            tsiPrint.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { tsiPrintAll, tsiPrintSelected, tsiPrintCurrent });
            tsiPrint.Image = (System.Drawing.Image)resources.GetObject("tsiPrint.Image");
            tsiPrint.ImageTransparentColor = System.Drawing.Color.Magenta;
            tsiPrint.Name = "tsiPrint";
            tsiPrint.Size = new System.Drawing.Size(74, 24);
            tsiPrint.Text = "Izdrukai";
            // 
            // tsiPrintAll
            // 
            tsiPrintAll.Name = "tsiPrintAll";
            tsiPrintAll.Size = new System.Drawing.Size(145, 24);
            tsiPrintAll.Text = "Visus";
            tsiPrintAll.Click += tsiPrintAll_Click;
            // 
            // tsiPrintSelected
            // 
            tsiPrintSelected.Name = "tsiPrintSelected";
            tsiPrintSelected.Size = new System.Drawing.Size(145, 24);
            tsiPrintSelected.Text = "Atzīmētos";
            tsiPrintSelected.Click += tsiPrintSelected_Click;
            // 
            // tsiPrintCurrent
            // 
            tsiPrintCurrent.Name = "tsiPrintCurrent";
            tsiPrintCurrent.Size = new System.Drawing.Size(145, 24);
            tsiPrintCurrent.Text = "Tekošo";
            tsiPrintCurrent.Click += tsiPrintCurrent_Click;
            // 
            // tsiExport
            // 
            tsiExport.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            tsiExport.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { tsiExportAll, tsiExportSelected, tsiExportCurrent });
            tsiExport.Image = (System.Drawing.Image)resources.GetObject("tsiExport.Image");
            tsiExport.ImageTransparentColor = System.Drawing.Color.Magenta;
            tsiExport.Name = "tsiExport";
            tsiExport.Size = new System.Drawing.Size(128, 24);
            tsiExport.Text = "Eksportēt uz Pdf";
            // 
            // tsiExportAll
            // 
            tsiExportAll.Name = "tsiExportAll";
            tsiExportAll.Size = new System.Drawing.Size(145, 24);
            tsiExportAll.Text = "Visus";
            tsiExportAll.Click += tsiExportAll_Click;
            // 
            // tsiExportSelected
            // 
            tsiExportSelected.Name = "tsiExportSelected";
            tsiExportSelected.Size = new System.Drawing.Size(145, 24);
            tsiExportSelected.Text = "Atzīmētos";
            tsiExportSelected.Click += tsiExportSelected_Click;
            // 
            // tsiExportCurrent
            // 
            tsiExportCurrent.Name = "tsiExportCurrent";
            tsiExportCurrent.Size = new System.Drawing.Size(145, 24);
            tsiExportCurrent.Text = "Tekošo";
            tsiExportCurrent.Click += tsiExportCurrent_Click;
            // 
            // lbTitle
            // 
            lbTitle.AutoSize = true;
            lbTitle.Location = new System.Drawing.Point(6, 2);
            lbTitle.Name = "lbTitle";
            lbTitle.Size = new System.Drawing.Size(16, 17);
            lbTitle.TabIndex = 8;
            lbTitle.Text = "1";
            // 
            // label5
            // 
            label5.AutoSize = true;
            label5.Location = new System.Drawing.Point(6, 58);
            label5.Name = "label5";
            label5.Size = new System.Drawing.Size(105, 17);
            label5.TabIndex = 6;
            label5.Text = "Dienas atbildei:";
            // 
            // label4
            // 
            label4.AutoSize = true;
            label4.Location = new System.Drawing.Point(6, 86);
            label4.Name = "label4";
            label4.Size = new System.Drawing.Size(67, 17);
            label4.TabIndex = 7;
            label4.Text = "Paraksts:";
            // 
            // label3
            // 
            label3.AutoSize = true;
            label3.Location = new System.Drawing.Point(268, 58);
            label3.Name = "label3";
            label3.Size = new System.Drawing.Size(60, 17);
            label3.TabIndex = 11;
            label3.Text = "E-pasts:";
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Location = new System.Drawing.Point(268, 32);
            label2.Name = "label2";
            label2.Size = new System.Drawing.Size(89, 17);
            label2.TabIndex = 10;
            label2.Text = "Telefona nr.:";
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new System.Drawing.Point(6, 32);
            label1.Name = "label1";
            label1.Size = new System.Drawing.Size(144, 17);
            label1.TabIndex = 5;
            label1.Text = "Izrakstīšanas datums:";
            // 
            // cbSignature
            // 
            cbSignature.FormattingEnabled = true;
            cbSignature.Items.AddRange(new object[] { "Grāmatvedis Jānis Bērziņš: _______________________", "Dokuments ir sagatavots elektroniski un ir derīgs bez paraksta." });
            cbSignature.Location = new System.Drawing.Point(85, 83);
            cbSignature.Name = "cbSignature";
            cbSignature.Size = new System.Drawing.Size(475, 24);
            cbSignature.TabIndex = 4;
            // 
            // tbDaysWait
            // 
            tbDaysWait.BorderColor = System.Drawing.SystemColors.ControlDarkDark;
            tbDaysWait.Location = new System.Drawing.Point(156, 56);
            tbDaysWait.Name = "tbDaysWait";
            tbDaysWait.Size = new System.Drawing.Size(101, 23);
            tbDaysWait.TabIndex = 1;
            // 
            // tbEmail
            // 
            tbEmail.BorderColor = System.Drawing.SystemColors.ControlDarkDark;
            tbEmail.Location = new System.Drawing.Point(360, 56);
            tbEmail.Name = "tbEmail";
            tbEmail.Size = new System.Drawing.Size(183, 23);
            tbEmail.TabIndex = 3;
            // 
            // tbPhone
            // 
            tbPhone.BorderColor = System.Drawing.SystemColors.ControlDarkDark;
            tbPhone.Location = new System.Drawing.Point(360, 30);
            tbPhone.Name = "tbPhone";
            tbPhone.Size = new System.Drawing.Size(101, 23);
            tbPhone.TabIndex = 2;
            // 
            // tbDate1
            // 
            tbDate1.BorderColor = System.Drawing.SystemColors.ControlDarkDark;
            tbDate1.Location = new System.Drawing.Point(156, 30);
            tbDate1.Name = "tbDate1";
            tbDate1.Size = new System.Drawing.Size(101, 23);
            tbDate1.TabIndex = 0;
            // 
            // dgvRows
            // 
            dgvRows.AllowUserToAddRows = false;
            dgvRows.AllowUserToDeleteRows = false;
            dgvRows.AutoGenerateColumns = false;
            dgvRows.BackgroundColor = System.Drawing.SystemColors.Control;
            dgvRows.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvRows.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] { dgcSelected, dgcAc, dgcName, dgcRegNr, dgcDb0, dgcCr0, dgcDb1, dgcCr1, dgcDb2, dgcCr2, dgcAddr });
            dgvRows.DataSource = bsRows;
            dgvRows.Dock = System.Windows.Forms.DockStyle.Fill;
            dgvRows.Location = new System.Drawing.Point(0, 138);
            dgvRows.Name = "dgvRows";
            dgvRows.Size = new System.Drawing.Size(918, 228);
            dgvRows.TabIndex = 1;
            // 
            // dgcSelected
            // 
            dgcSelected.DataPropertyName = "Selected";
            dgcSelected.Frozen = true;
            dgcSelected.HeaderText = "x";
            dgcSelected.Name = "dgcSelected";
            dgcSelected.Resizable = System.Windows.Forms.DataGridViewTriState.True;
            dgcSelected.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.Automatic;
            dgcSelected.Width = 30;
            // 
            // dgcAc
            // 
            dgcAc.DataPropertyName = "Ac";
            dgcAc.Frozen = true;
            dgcAc.HeaderText = "konts";
            dgcAc.Name = "dgcAc";
            dgcAc.ReadOnly = true;
            dgcAc.Width = 60;
            // 
            // dgcName
            // 
            dgcName.DataPropertyName = "Name";
            dgcName.Frozen = true;
            dgcName.HeaderText = "nosaukums";
            dgcName.Name = "dgcName";
            dgcName.ReadOnly = true;
            dgcName.Width = 200;
            // 
            // dgcRegNr
            // 
            dgcRegNr.DataPropertyName = "RegNr";
            dgcRegNr.HeaderText = "reģ.nr.";
            dgcRegNr.Name = "dgcRegNr";
            dgcRegNr.ReadOnly = true;
            dgcRegNr.Width = 99;
            // 
            // dgcDb0
            // 
            dgcDb0.DataPropertyName = "Deb0";
            dataGridViewCellStyle1.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle1.Format = "N2";
            dgcDb0.DefaultCellStyle = dataGridViewCellStyle1;
            dgcDb0.HeaderText = "sāk.atl. debets";
            dgcDb0.Name = "dgcDb0";
            dgcDb0.ReadOnly = true;
            dgcDb0.ToolTipText = "debeta sākuma atlikums";
            dgcDb0.Width = 85;
            // 
            // dgcCr0
            // 
            dgcCr0.DataPropertyName = "Cred0";
            dataGridViewCellStyle2.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle2.Format = "N2";
            dgcCr0.DefaultCellStyle = dataGridViewCellStyle2;
            dgcCr0.HeaderText = "sāk.atl. kredīts";
            dgcCr0.Name = "dgcCr0";
            dgcCr0.ReadOnly = true;
            dgcCr0.ToolTipText = "kredīta sākuma atlikums";
            dgcCr0.Width = 85;
            // 
            // dgcDb1
            // 
            dgcDb1.DataPropertyName = "DebCh";
            dataGridViewCellStyle3.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle3.Format = "N2";
            dgcDb1.DefaultCellStyle = dataGridViewCellStyle3;
            dgcDb1.HeaderText = "apgroz. debets";
            dgcDb1.Name = "dgcDb1";
            dgcDb1.ReadOnly = true;
            dgcDb1.ToolTipText = "debeta apgrozījums";
            dgcDb1.Width = 85;
            // 
            // dgcCr1
            // 
            dgcCr1.DataPropertyName = "CredCh";
            dataGridViewCellStyle4.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle4.Format = "N2";
            dgcCr1.DefaultCellStyle = dataGridViewCellStyle4;
            dgcCr1.HeaderText = "apgroz. kredīts";
            dgcCr1.Name = "dgcCr1";
            dgcCr1.ReadOnly = true;
            dgcCr1.ToolTipText = "kredīta apgrozījums";
            dgcCr1.Width = 85;
            // 
            // dgcDb2
            // 
            dgcDb2.DataPropertyName = "Deb1";
            dataGridViewCellStyle5.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle5.Format = "N2";
            dgcDb2.DefaultCellStyle = dataGridViewCellStyle5;
            dgcDb2.HeaderText = "beigās debets";
            dgcDb2.Name = "dgcDb2";
            dgcDb2.ReadOnly = true;
            dgcDb2.ToolTipText = "debeta beigu atlikums";
            dgcDb2.Width = 85;
            // 
            // dgcCr2
            // 
            dgcCr2.DataPropertyName = "Cred1";
            dataGridViewCellStyle6.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle6.Format = "N2";
            dgcCr2.DefaultCellStyle = dataGridViewCellStyle6;
            dgcCr2.HeaderText = "beigās kredīts";
            dgcCr2.Name = "dgcCr2";
            dgcCr2.ReadOnly = true;
            dgcCr2.ToolTipText = "kredīta beigu atlikums";
            dgcCr2.Width = 85;
            // 
            // dgcAddr
            // 
            dgcAddr.DataPropertyName = "Address";
            dgcAddr.HeaderText = "adrese";
            dgcAddr.Name = "dgcAddr";
            dgcAddr.ReadOnly = true;
            dgcAddr.Width = 300;
            // 
            // FormRep_SalAkts
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(918, 366);
            Controls.Add(dgvRows);
            Controls.Add(panel1);
            Name = "FormRep_SalAkts";
            Text = "Salīdzināšanas akti";
            Load += FormRep_SalAkts_Load;
            ((System.ComponentModel.ISupportInitialize)bsRows).EndInit();
            panel1.ResumeLayout(false);
            panel1.PerformLayout();
            toolStrip1.ResumeLayout(false);
            toolStrip1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)dgvRows).EndInit();
            ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.BindingSource bsRows;
        private System.Windows.Forms.Panel panel1;
        private KlonsLIB.Components.MyDataGridView dgvRows;
        private KlonsLIB.Components.MyTextBox tbDaysWait;
        private KlonsLIB.Components.MyTextBox tbEmail;
        private KlonsLIB.Components.MyTextBox tbPhone;
        private KlonsLIB.Components.MyTextBox tbDate1;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.ComboBox cbSignature;
        private System.Windows.Forms.Label lbTitle;
        private System.Windows.Forms.ToolStripMenuItem tsiSelectAll;
        private System.Windows.Forms.ToolStrip toolStrip1;
        private System.Windows.Forms.ToolStripDropDownButton tsiSelect;
        private System.Windows.Forms.ToolStripDropDownButton tsiExport;
        private System.Windows.Forms.ToolStripDropDownButton tsiPrint;
        private System.Windows.Forms.ToolStripMenuItem tsiSelectNone;
        private System.Windows.Forms.ToolStripMenuItem tsiPrintAll;
        private System.Windows.Forms.ToolStripMenuItem tsiPrintSelected;
        private System.Windows.Forms.ToolStripMenuItem tsiPrintCurrent;
        private System.Windows.Forms.ToolStripMenuItem tsiExportAll;
        private System.Windows.Forms.ToolStripMenuItem tsiExportSelected;
        private System.Windows.Forms.ToolStripMenuItem tsiExportCurrent;
        private KlonsLIB.Components.MyDgvCheckBoxColumn dgcSelected;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcAc;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcName;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcRegNr;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcDb0;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcCr0;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcDb1;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcCr1;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcDb2;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcCr2;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcAddr;
    }
}