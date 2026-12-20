namespace KlonsM.FormsEI
{
    partial class Form_SendingToEds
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
            menuStrip1 = new System.Windows.Forms.MenuStrip();
            tsbSendingCancel = new System.Windows.Forms.ToolStripMenuItem();
            tsbSendingClose = new System.Windows.Forms.ToolStripMenuItem();
            tcSending = new KlonsLIB.Components.ExTabControl();
            tpSendingList = new System.Windows.Forms.TabPage();
            dgvSendingList = new KlonsLIB.Components.MyDataGridView();
            dgcCustomerName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcInvoiceID = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcEdsId = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcStatus = new KlonsLIB.Components.DataGridViewColorMarkColumn();
            bsSendingList = new System.Windows.Forms.BindingSource(components);
            tpSendingErrors = new System.Windows.Forms.TabPage();
            tbSendingErrors = new KlonsLIB.Components.FlatRichTextBox();
            menuStrip1.SuspendLayout();
            tcSending.SuspendLayout();
            tpSendingList.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dgvSendingList).BeginInit();
            ((System.ComponentModel.ISupportInitialize)bsSendingList).BeginInit();
            tpSendingErrors.SuspendLayout();
            SuspendLayout();
            // 
            // menuStrip1
            // 
            menuStrip1.Dock = System.Windows.Forms.DockStyle.Bottom;
            menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { tsbSendingCancel, tsbSendingClose });
            menuStrip1.Location = new System.Drawing.Point(0, 249);
            menuStrip1.Name = "menuStrip1";
            menuStrip1.Padding = new System.Windows.Forms.Padding(6, 0, 6, 0);
            menuStrip1.Size = new System.Drawing.Size(679, 31);
            menuStrip1.TabIndex = 0;
            menuStrip1.Text = "menuStrip1";
            // 
            // tsbSendingCancel
            // 
            tsbSendingCancel.Name = "tsbSendingCancel";
            tsbSendingCancel.Padding = new System.Windows.Forms.Padding(4);
            tsbSendingCancel.Size = new System.Drawing.Size(56, 31);
            tsbSendingCancel.Text = "Atcelt";
            tsbSendingCancel.Click += tsbSendingCancel_Click;
            // 
            // tsbSendingClose
            // 
            tsbSendingClose.Alignment = System.Windows.Forms.ToolStripItemAlignment.Right;
            tsbSendingClose.Name = "tsbSendingClose";
            tsbSendingClose.Padding = new System.Windows.Forms.Padding(4);
            tsbSendingClose.Size = new System.Drawing.Size(57, 31);
            tsbSendingClose.Text = "Aizvērt";
            tsbSendingClose.Click += tsbSendingClose_Click;
            // 
            // tcSending
            // 
            tcSending.Controls.Add(tpSendingList);
            tcSending.Controls.Add(tpSendingErrors);
            tcSending.DefaultStyle = false;
            tcSending.Dock = System.Windows.Forms.DockStyle.Fill;
            tcSending.DrawMode = System.Windows.Forms.TabDrawMode.OwnerDrawFixed;
            tcSending.HeaderBackColor = System.Drawing.SystemColors.Control;
            tcSending.HighlightBackColor = System.Drawing.SystemColors.GradientInactiveCaption;
            tcSending.Location = new System.Drawing.Point(0, 0);
            tcSending.Name = "tcSending";
            tcSending.SelectedIndex = 0;
            tcSending.Size = new System.Drawing.Size(679, 249);
            tcSending.TabIndex = 1;
            // 
            // tpSendingList
            // 
            tpSendingList.Controls.Add(dgvSendingList);
            tpSendingList.Location = new System.Drawing.Point(4, 25);
            tpSendingList.Name = "tpSendingList";
            tpSendingList.Padding = new System.Windows.Forms.Padding(3);
            tpSendingList.Size = new System.Drawing.Size(671, 220);
            tpSendingList.TabIndex = 0;
            tpSendingList.Text = "Rēķini";
            tpSendingList.UseVisualStyleBackColor = true;
            // 
            // dgvSendingList
            // 
            dgvSendingList.AllowUserToAddRows = false;
            dgvSendingList.AllowUserToDeleteRows = false;
            dgvSendingList.AllowUserToResizeRows = false;
            dgvSendingList.AutoGenerateColumns = false;
            dgvSendingList.BackgroundColor = System.Drawing.SystemColors.Control;
            dgvSendingList.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvSendingList.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] { dgcCustomerName, dgcInvoiceID, dgcEdsId, dgcStatus });
            dgvSendingList.DataSource = bsSendingList;
            dgvSendingList.Dock = System.Windows.Forms.DockStyle.Fill;
            dgvSendingList.Location = new System.Drawing.Point(3, 3);
            dgvSendingList.Name = "dgvSendingList";
            dgvSendingList.ReadOnly = true;
            dgvSendingList.RowHeadersVisible = false;
            dgvSendingList.RowTemplate.Height = 25;
            dgvSendingList.Size = new System.Drawing.Size(665, 214);
            dgvSendingList.TabIndex = 0;
            // 
            // dgcCustomerName
            // 
            dgcCustomerName.DataPropertyName = "CustomerName";
            dgcCustomerName.HeaderText = "saņēmējs";
            dgcCustomerName.Name = "dgcCustomerName";
            dgcCustomerName.ReadOnly = true;
            dgcCustomerName.Width = 200;
            // 
            // dgcInvoiceID
            // 
            dgcInvoiceID.DataPropertyName = "InvoiceID";
            dgcInvoiceID.HeaderText = "rēķina nr.";
            dgcInvoiceID.Name = "dgcInvoiceID";
            dgcInvoiceID.ReadOnly = true;
            dgcInvoiceID.Width = 105;
            // 
            // dgcEdsId
            // 
            dgcEdsId.DataPropertyName = "EdsId";
            dgcEdsId.HeaderText = "EDS id";
            dgcEdsId.Name = "dgcEdsId";
            dgcEdsId.ReadOnly = true;
            dgcEdsId.Width = 100;
            // 
            // dgcStatus
            // 
            dgcStatus.DataPropertyName = "Status";
            dgcStatus.HeaderText = "status";
            dgcStatus.Name = "dgcStatus";
            dgcStatus.ReadOnly = true;
            dgcStatus.Resizable = System.Windows.Forms.DataGridViewTriState.True;
            dgcStatus.Width = 140;
            // 
            // bsSendingList
            // 
            bsSendingList.DataSource = typeof(DataObjectsEI.EdsSenderItem);
            // 
            // tpSendingErrors
            // 
            tpSendingErrors.Controls.Add(tbSendingErrors);
            tpSendingErrors.Location = new System.Drawing.Point(4, 25);
            tpSendingErrors.Name = "tpSendingErrors";
            tpSendingErrors.Padding = new System.Windows.Forms.Padding(3);
            tpSendingErrors.Size = new System.Drawing.Size(671, 229);
            tpSendingErrors.TabIndex = 1;
            tpSendingErrors.Text = "Kļūdas";
            tpSendingErrors.UseVisualStyleBackColor = true;
            // 
            // tbSendingErrors
            // 
            tbSendingErrors.BorderColor = System.Drawing.SystemColors.ControlDarkDark;
            tbSendingErrors.BorderStyle = System.Windows.Forms.BorderStyle.None;
            tbSendingErrors.Dock = System.Windows.Forms.DockStyle.Fill;
            tbSendingErrors.Location = new System.Drawing.Point(3, 3);
            tbSendingErrors.Name = "tbSendingErrors";
            tbSendingErrors.Size = new System.Drawing.Size(665, 223);
            tbSendingErrors.TabIndex = 0;
            tbSendingErrors.Text = "";
            // 
            // Form_SendingToEds
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(679, 280);
            Controls.Add(tcSending);
            Controls.Add(menuStrip1);
            MainMenuStrip = menuStrip1;
            Name = "Form_SendingToEds";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            Text = "Notiek e-rēķinu sūtīšana uz EDS";
            Load += Form_SendingToEds_Load;
            Shown += Form_SendingToEds_Shown;
            menuStrip1.ResumeLayout(false);
            menuStrip1.PerformLayout();
            tcSending.ResumeLayout(false);
            tpSendingList.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)dgvSendingList).EndInit();
            ((System.ComponentModel.ISupportInitialize)bsSendingList).EndInit();
            tpSendingErrors.ResumeLayout(false);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.ToolStripMenuItem tsbSendingCancel;
        private System.Windows.Forms.ToolStripMenuItem tsbSendingClose;
        private KlonsLIB.Components.ExTabControl tcSending;
        private System.Windows.Forms.TabPage tpSendingList;
        private System.Windows.Forms.TabPage tpSendingErrors;
        private System.Windows.Forms.BindingSource bsSendingList;
        private KlonsLIB.Components.MyDataGridView dgvSendingList;
        private KlonsLIB.Components.FlatRichTextBox tbSendingErrors;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcCustomerName;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcInvoiceID;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcEdsId;
        private KlonsLIB.Components.DataGridViewColorMarkColumn dgcStatus;
    }
}