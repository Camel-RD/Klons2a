namespace KlonsF.FormsF_rep
{
    partial class FormRep_EdsTp2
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
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle10 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle6 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle7 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle8 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle9 = new System.Windows.Forms.DataGridViewCellStyle();
            dgvRows = new KlonsLIB.Components.MyDataGridView();
            dgcDatums = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcSaistibasDokumentaNr = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcAprekins = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcAprekinaPamatojums = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcSaistibasVeids = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcIenemumuVeids = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcBudzetaKlasifikacijasKods = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcSummasVeids = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcSumma = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcSaistitaDokumentaNr = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcMaksajumaUzdevumaNr = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcInfo = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcPeriodsNo = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcPeriodsLidz = new System.Windows.Forms.DataGridViewTextBoxColumn();
            ((System.ComponentModel.ISupportInitialize)dgvRows).BeginInit();
            SuspendLayout();
            // 
            // dgvRows
            // 
            dgvRows.AllowUserToAddRows = false;
            dgvRows.AllowUserToDeleteRows = false;
            dgvRows.BackgroundColor = System.Drawing.SystemColors.Control;
            dgvRows.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvRows.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] { dgcDatums, dgcSaistibasDokumentaNr, dgcAprekins, dgcAprekinaPamatojums, dgcSaistibasVeids, dgcIenemumuVeids, dgcBudzetaKlasifikacijasKods, dgcSummasVeids, dgcSumma, dgcSaistitaDokumentaNr, dgcMaksajumaUzdevumaNr, dgcInfo, dgcPeriodsNo, dgcPeriodsLidz });
            dgvRows.Dock = System.Windows.Forms.DockStyle.Fill;
            dgvRows.Location = new System.Drawing.Point(0, 0);
            dgvRows.Name = "dgvRows";
            dgvRows.ReadOnly = true;
            dataGridViewCellStyle10.WrapMode = System.Windows.Forms.DataGridViewTriState.True;
            dgvRows.RowsDefaultCellStyle = dataGridViewCellStyle10;
            dgvRows.Size = new System.Drawing.Size(768, 291);
            dgvRows.TabIndex = 0;
            // 
            // dgcDatums
            // 
            dgcDatums.DataPropertyName = "Datums";
            dataGridViewCellStyle6.Format = "dd.MM.yyyy";
            dgcDatums.DefaultCellStyle = dataGridViewCellStyle6;
            dgcDatums.HeaderText = "datums";
            dgcDatums.Name = "dgcDatums";
            dgcDatums.ReadOnly = true;
            dgcDatums.Width = 85;
            // 
            // dgcSaistibasDokumentaNr
            // 
            dgcSaistibasDokumentaNr.DataPropertyName = "SaistibasDokumentaNr";
            dgcSaistibasDokumentaNr.HeaderText = "saistības dokumenta nr";
            dgcSaistibasDokumentaNr.Name = "dgcSaistibasDokumentaNr";
            dgcSaistibasDokumentaNr.ReadOnly = true;
            dgcSaistibasDokumentaNr.Width = 120;
            // 
            // dgcAprekins
            // 
            dgcAprekins.DataPropertyName = "Aprekins";
            dgcAprekins.HeaderText = "aprēkins";
            dgcAprekins.Name = "dgcAprekins";
            dgcAprekins.ReadOnly = true;
            dgcAprekins.Width = 120;
            // 
            // dgcAprekinaPamatojums
            // 
            dgcAprekinaPamatojums.DataPropertyName = "AprekinaPamatojums";
            dgcAprekinaPamatojums.HeaderText = "aprēķina pamatojums";
            dgcAprekinaPamatojums.Name = "dgcAprekinaPamatojums";
            dgcAprekinaPamatojums.ReadOnly = true;
            dgcAprekinaPamatojums.Width = 180;
            // 
            // dgcSaistibasVeids
            // 
            dgcSaistibasVeids.DataPropertyName = "SaistibasVeids";
            dgcSaistibasVeids.HeaderText = "saistibas veids";
            dgcSaistibasVeids.Name = "dgcSaistibasVeids";
            dgcSaistibasVeids.ReadOnly = true;
            dgcSaistibasVeids.Width = 300;
            // 
            // dgcIenemumuVeids
            // 
            dgcIenemumuVeids.DataPropertyName = "IenemumuVeids";
            dgcIenemumuVeids.HeaderText = "ieņēmumu veids";
            dgcIenemumuVeids.Name = "dgcIenemumuVeids";
            dgcIenemumuVeids.ReadOnly = true;
            dgcIenemumuVeids.Width = 300;
            // 
            // dgcBudzetaKlasifikacijasKods
            // 
            dgcBudzetaKlasifikacijasKods.DataPropertyName = "BudzetaKlasifikacijasKods";
            dgcBudzetaKlasifikacijasKods.HeaderText = "budžeta klasifikācijas kods";
            dgcBudzetaKlasifikacijasKods.Name = "dgcBudzetaKlasifikacijasKods";
            dgcBudzetaKlasifikacijasKods.ReadOnly = true;
            // 
            // dgcSummasVeids
            // 
            dgcSummasVeids.DataPropertyName = "SummasVeids";
            dgcSummasVeids.HeaderText = "summas veids";
            dgcSummasVeids.Name = "dgcSummasVeids";
            dgcSummasVeids.ReadOnly = true;
            // 
            // dgcSumma
            // 
            dgcSumma.DataPropertyName = "Summa";
            dataGridViewCellStyle7.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle7.Format = "N2";
            dgcSumma.DefaultCellStyle = dataGridViewCellStyle7;
            dgcSumma.HeaderText = "summa";
            dgcSumma.Name = "dgcSumma";
            dgcSumma.ReadOnly = true;
            dgcSumma.Width = 90;
            // 
            // dgcSaistitaDokumentaNr
            // 
            dgcSaistitaDokumentaNr.DataPropertyName = "SaistitaDokumentaNr";
            dgcSaistitaDokumentaNr.HeaderText = "saistitā dokumenta nr";
            dgcSaistitaDokumentaNr.Name = "dgcSaistitaDokumentaNr";
            dgcSaistitaDokumentaNr.ReadOnly = true;
            // 
            // dgcMaksajumaUzdevumaNr
            // 
            dgcMaksajumaUzdevumaNr.DataPropertyName = "MaksajumaUzdevumaNr";
            dgcMaksajumaUzdevumaNr.HeaderText = "maksājuma uzdevuma nr";
            dgcMaksajumaUzdevumaNr.Name = "dgcMaksajumaUzdevumaNr";
            dgcMaksajumaUzdevumaNr.ReadOnly = true;
            // 
            // dgcInfo
            // 
            dgcInfo.DataPropertyName = "Info";
            dgcInfo.HeaderText = "info";
            dgcInfo.Name = "dgcInfo";
            dgcInfo.ReadOnly = true;
            dgcInfo.Width = 200;
            // 
            // dgcPeriodsNo
            // 
            dgcPeriodsNo.DataPropertyName = "PeriodsNo";
            dataGridViewCellStyle8.Format = "dd.MM.yyyy";
            dgcPeriodsNo.DefaultCellStyle = dataGridViewCellStyle8;
            dgcPeriodsNo.HeaderText = "periods no";
            dgcPeriodsNo.Name = "dgcPeriodsNo";
            dgcPeriodsNo.ReadOnly = true;
            dgcPeriodsNo.Width = 85;
            // 
            // dgcPeriodsLidz
            // 
            dgcPeriodsLidz.DataPropertyName = "PeriodsLidz";
            dataGridViewCellStyle9.Format = "dd.MM.yyyy";
            dgcPeriodsLidz.DefaultCellStyle = dataGridViewCellStyle9;
            dgcPeriodsLidz.HeaderText = "periods līdz";
            dgcPeriodsLidz.Name = "dgcPeriodsLidz";
            dgcPeriodsLidz.ReadOnly = true;
            dgcPeriodsLidz.Width = 85;
            // 
            // FormRep_EdsTp2
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(768, 291);
            Controls.Add(dgvRows);
            Name = "FormRep_EdsTp2";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = "EDS transakciju saraksts";
            Load += FormRep_EdsTp2_Load;
            Shown += FormRep_EdsTp2_Shown;
            ((System.ComponentModel.ISupportInitialize)dgvRows).EndInit();
            ResumeLayout(false);
        }

        #endregion

        private KlonsLIB.Components.MyDataGridView dgvRows;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcDatums;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcSaistibasDokumentaNr;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcAprekins;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcAprekinaPamatojums;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcSaistibasVeids;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcIenemumuVeids;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcBudzetaKlasifikacijasKods;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcSummasVeids;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcSumma;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcSaistitaDokumentaNr;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcMaksajumaUzdevumaNr;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcInfo;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcPeriodsNo;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcPeriodsLidz;
    }
}