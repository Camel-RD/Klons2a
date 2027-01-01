namespace KlonsM.FormsEI
{
    partial class Form_EInvoiceImport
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form_EInvoiceImport));
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle1 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle2 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle3 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle4 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle5 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle6 = new System.Windows.Forms.DataGridViewCellStyle();
            toolStrip1 = new System.Windows.Forms.ToolStrip();
            tsbMapBy = new System.Windows.Forms.ToolStripDropDownButton();
            tsbMapByName = new System.Windows.Forms.ToolStripMenuItem();
            tsbMapByBarCode = new System.Windows.Forms.ToolStripMenuItem();
            tsbMapByCode = new System.Windows.Forms.ToolStripMenuItem();
            tsbHandleDocAllowancesCharges = new System.Windows.Forms.ToolStripDropDownButton();
            tsbAddLine = new System.Windows.Forms.ToolStripMenuItem();
            tsbSplitBetweenRows = new System.Windows.Forms.ToolStripMenuItem();
            tsbImportDrop = new System.Windows.Forms.ToolStripDropDownButton();
            tsbImportAndMove = new System.Windows.Forms.ToolStripMenuItem();
            tsbImport = new System.Windows.Forms.ToolStripMenuItem();
            mySplitContainer1 = new KlonsLIB.Components.MySplitContainer();
            tbDocData = new System.Windows.Forms.RichTextBox();
            dgvStores = new KlonsLIB.Components.MyDataGridView();
            dgcStoresIdStoewOur = new KlonsLIB.Components.MyDgvTextboxColumn2();
            bsStores = new KlonsLIB.Data.MyBindingSource(components);
            dgcStoresNameOur = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcStoresCode = new KlonsLIB.Components.MyDgvTextboxColumn2();
            dgcStoresName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcStoresRegNr = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcStoresVatRegNr = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcStoresAddress = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcStoresBankAccount = new System.Windows.Forms.DataGridViewTextBoxColumn();
            bsImportStores = new System.Windows.Forms.BindingSource(components);
            dgvLines = new KlonsLIB.Components.MyDataGridView();
            dgcLineLineId = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcLineIdItem = new KlonsLIB.Components.MyDgvTextboxColumn2();
            bsItems = new KlonsLIB.Data.MyBindingSource(components);
            dgcLineItemBarCode = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcLineItemName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcLineQuantity = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcLineUnitCode = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcLineCoef = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcLineUnitPrice = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcLineAllowanceCharge = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcLineLineAmount = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcLineVatRate = new System.Windows.Forms.DataGridViewTextBoxColumn();
            dgcLineSkip = new KlonsLIB.Components.MyDgvCheckBoxColumn();
            dgcLineMatchText = new System.Windows.Forms.DataGridViewTextBoxColumn();
            bsLines = new System.Windows.Forms.BindingSource(components);
            bsUnits = new KlonsLIB.Data.MyBindingSource(components);
            myAdapterManager1 = new KlonsLIB.Data.MyAdapterManager();
            toolStrip1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)mySplitContainer1).BeginInit();
            mySplitContainer1.Panel1.SuspendLayout();
            mySplitContainer1.Panel2.SuspendLayout();
            mySplitContainer1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dgvStores).BeginInit();
            ((System.ComponentModel.ISupportInitialize)bsStores).BeginInit();
            ((System.ComponentModel.ISupportInitialize)bsImportStores).BeginInit();
            ((System.ComponentModel.ISupportInitialize)dgvLines).BeginInit();
            ((System.ComponentModel.ISupportInitialize)bsItems).BeginInit();
            ((System.ComponentModel.ISupportInitialize)bsLines).BeginInit();
            ((System.ComponentModel.ISupportInitialize)bsUnits).BeginInit();
            ((System.ComponentModel.ISupportInitialize)myAdapterManager1).BeginInit();
            SuspendLayout();
            // 
            // toolStrip1
            // 
            toolStrip1.Dock = System.Windows.Forms.DockStyle.Bottom;
            toolStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { tsbMapBy, tsbHandleDocAllowancesCharges, tsbImportDrop });
            toolStrip1.Location = new System.Drawing.Point(0, 349);
            toolStrip1.Name = "toolStrip1";
            toolStrip1.Size = new System.Drawing.Size(1001, 27);
            toolStrip1.TabIndex = 0;
            toolStrip1.Text = "toolStrip1";
            // 
            // tsbMapBy
            // 
            tsbMapBy.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            tsbMapBy.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { tsbMapByName, tsbMapByBarCode, tsbMapByCode });
            tsbMapBy.Image = (System.Drawing.Image)resources.GetObject("tsbMapBy.Image");
            tsbMapBy.ImageTransparentColor = System.Drawing.Color.Magenta;
            tsbMapBy.Name = "tsbMapBy";
            tsbMapBy.Size = new System.Drawing.Size(133, 24);
            tsbMapBy.Text = "Piesaistīt artikulu";
            // 
            // tsbMapByName
            // 
            tsbMapByName.Name = "tsbMapByName";
            tsbMapByName.Size = new System.Drawing.Size(181, 24);
            tsbMapByName.Text = "pēc nosaukuma";
            tsbMapByName.Click += tsbMapByName_Click;
            // 
            // tsbMapByBarCode
            // 
            tsbMapByBarCode.Name = "tsbMapByBarCode";
            tsbMapByBarCode.Size = new System.Drawing.Size(181, 24);
            tsbMapByBarCode.Text = "pēc svītrkoda";
            tsbMapByBarCode.Click += tsbMapByBarCode_Click;
            // 
            // tsbMapByCode
            // 
            tsbMapByCode.Name = "tsbMapByCode";
            tsbMapByCode.Size = new System.Drawing.Size(181, 24);
            tsbMapByCode.Text = "pēc koda";
            tsbMapByCode.Click += tsbMapByCode_Click;
            // 
            // tsbHandleDocAllowancesCharges
            // 
            tsbHandleDocAllowancesCharges.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            tsbHandleDocAllowancesCharges.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { tsbAddLine, tsbSplitBetweenRows });
            tsbHandleDocAllowancesCharges.Image = (System.Drawing.Image)resources.GetObject("tsbHandleDocAllowancesCharges.Image");
            tsbHandleDocAllowancesCharges.ImageTransparentColor = System.Drawing.Color.Magenta;
            tsbHandleDocAllowancesCharges.Name = "tsbHandleDocAllowancesCharges";
            tsbHandleDocAllowancesCharges.Size = new System.Drawing.Size(228, 24);
            tsbHandleDocAllowancesCharges.Text = "Dokumenta atlaides / izmaksas";
            // 
            // tsbAddLine
            // 
            tsbAddLine.Name = "tsbAddLine";
            tsbAddLine.Size = new System.Drawing.Size(239, 24);
            tsbAddLine.Text = "pievienot papildus rindā";
            tsbAddLine.Click += tsbAddLine_Click;
            // 
            // tsbSplitBetweenRows
            // 
            tsbSplitBetweenRows.Name = "tsbSplitBetweenRows";
            tsbSplitBetweenRows.Size = new System.Drawing.Size(239, 24);
            tsbSplitBetweenRows.Text = "sadalīt pa rindām";
            tsbSplitBetweenRows.Click += tsbSplitBetweenRows_Click;
            // 
            // tsbImportDrop
            // 
            tsbImportDrop.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            tsbImportDrop.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { tsbImportAndMove, tsbImport });
            tsbImportDrop.Image = (System.Drawing.Image)resources.GetObject("tsbImportDrop.Image");
            tsbImportDrop.ImageTransparentColor = System.Drawing.Color.Magenta;
            tsbImportDrop.Name = "tsbImportDrop";
            tsbImportDrop.Size = new System.Drawing.Size(80, 24);
            tsbImportDrop.Text = "Importēt";
            // 
            // tsbImportAndMove
            // 
            tsbImportAndMove.Name = "tsbImportAndMove";
            tsbImportAndMove.Size = new System.Drawing.Size(349, 24);
            tsbImportAndMove.Text = "Importēt rēķinu un pārvietot uz citu mapi";
            tsbImportAndMove.Click += tsbImportAndMove_Click;
            // 
            // tsbImport
            // 
            tsbImport.Name = "tsbImport";
            tsbImport.Size = new System.Drawing.Size(349, 24);
            tsbImport.Text = "Importēt rēķinu";
            tsbImport.Click += tsbImport_Click;
            // 
            // mySplitContainer1
            // 
            mySplitContainer1.Dock = System.Windows.Forms.DockStyle.Fill;
            mySplitContainer1.FixedPanel = System.Windows.Forms.FixedPanel.Panel1;
            mySplitContainer1.Location = new System.Drawing.Point(0, 0);
            mySplitContainer1.Name = "mySplitContainer1";
            mySplitContainer1.Orientation = System.Windows.Forms.Orientation.Horizontal;
            // 
            // mySplitContainer1.Panel1
            // 
            mySplitContainer1.Panel1.Controls.Add(tbDocData);
            mySplitContainer1.Panel1.Controls.Add(dgvStores);
            mySplitContainer1.Panel1MinSize = 200;
            // 
            // mySplitContainer1.Panel2
            // 
            mySplitContainer1.Panel2.Controls.Add(dgvLines);
            mySplitContainer1.Size = new System.Drawing.Size(1001, 349);
            mySplitContainer1.SplitterDistance = 200;
            mySplitContainer1.SplitterWidth = 6;
            mySplitContainer1.TabIndex = 1;
            // 
            // tbDocData
            // 
            tbDocData.BackColor = System.Drawing.SystemColors.Window;
            tbDocData.Dock = System.Windows.Forms.DockStyle.Fill;
            tbDocData.Location = new System.Drawing.Point(0, 0);
            tbDocData.Name = "tbDocData";
            tbDocData.ReadOnly = true;
            tbDocData.Size = new System.Drawing.Size(1001, 132);
            tbDocData.TabIndex = 1;
            tbDocData.Text = "";
            // 
            // dgvStores
            // 
            dgvStores.AllowUserToAddRows = false;
            dgvStores.AllowUserToDeleteRows = false;
            dgvStores.AutoGenerateColumns = false;
            dgvStores.BackgroundColor = System.Drawing.SystemColors.Control;
            dgvStores.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvStores.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] { dgcStoresIdStoewOur, dgcStoresNameOur, dgcStoresCode, dgcStoresName, dgcStoresRegNr, dgcStoresVatRegNr, dgcStoresAddress, dgcStoresBankAccount });
            dgvStores.DataSource = bsImportStores;
            dgvStores.Dock = System.Windows.Forms.DockStyle.Bottom;
            dgvStores.Location = new System.Drawing.Point(0, 132);
            dgvStores.Name = "dgvStores";
            dgvStores.Size = new System.Drawing.Size(1001, 68);
            dgvStores.TabIndex = 0;
            dgvStores.CellFormatting += dgvStores_CellFormatting;
            // 
            // dgcStoresIdStoewOur
            // 
            dgcStoresIdStoewOur.DataPropertyName = "IdStoreOur";
            dgcStoresIdStoewOur.DataSource = bsStores;
            dgcStoresIdStoewOur.DisplayMember = "CODE";
            dgcStoresIdStoewOur.HeaderText = "mūsu: noliktava";
            dgcStoresIdStoewOur.Name = "dgcStoresIdStoewOur";
            dgcStoresIdStoewOur.Resizable = System.Windows.Forms.DataGridViewTriState.True;
            dgcStoresIdStoewOur.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.Automatic;
            dgcStoresIdStoewOur.ValueMember = "ID";
            dgcStoresIdStoewOur.Width = 140;
            // 
            // bsStores
            // 
            bsStores.DataMember = "M_STORES";
            bsStores.MyDataSource = "KlonsMData";
            bsStores.Sort = "CODE";
            // 
            // dgcStoresNameOur
            // 
            dgcStoresNameOur.DataPropertyName = "IdStoreOur";
            dgcStoresNameOur.HeaderText = "mūsu: nosaukums";
            dgcStoresNameOur.Name = "dgcStoresNameOur";
            dgcStoresNameOur.ReadOnly = true;
            dgcStoresNameOur.Width = 250;
            // 
            // dgcStoresCode
            // 
            dgcStoresCode.DataPropertyName = "IdStore";
            dgcStoresCode.DataSource = bsStores;
            dgcStoresCode.DisplayMember = "CODE";
            dgcStoresCode.HeaderText = "kods";
            dgcStoresCode.Name = "dgcStoresCode";
            dgcStoresCode.Resizable = System.Windows.Forms.DataGridViewTriState.True;
            dgcStoresCode.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.Automatic;
            dgcStoresCode.ValueMember = "ID";
            dgcStoresCode.Width = 160;
            // 
            // dgcStoresName
            // 
            dgcStoresName.DataPropertyName = "IdStore";
            dgcStoresName.HeaderText = "nosaukums";
            dgcStoresName.Name = "dgcStoresName";
            dgcStoresName.ReadOnly = true;
            dgcStoresName.Width = 250;
            // 
            // dgcStoresRegNr
            // 
            dgcStoresRegNr.DataPropertyName = "IdStore";
            dgcStoresRegNr.HeaderText = "reģ.nr.";
            dgcStoresRegNr.Name = "dgcStoresRegNr";
            dgcStoresRegNr.ReadOnly = true;
            dgcStoresRegNr.Width = 120;
            // 
            // dgcStoresVatRegNr
            // 
            dgcStoresVatRegNr.DataPropertyName = "IdStore";
            dgcStoresVatRegNr.HeaderText = "PVN reģ.nr.";
            dgcStoresVatRegNr.Name = "dgcStoresVatRegNr";
            dgcStoresVatRegNr.ReadOnly = true;
            dgcStoresVatRegNr.Width = 120;
            // 
            // dgcStoresAddress
            // 
            dgcStoresAddress.DataPropertyName = "IdStore";
            dgcStoresAddress.HeaderText = "adrese";
            dgcStoresAddress.Name = "dgcStoresAddress";
            dgcStoresAddress.ReadOnly = true;
            dgcStoresAddress.Width = 180;
            // 
            // dgcStoresBankAccount
            // 
            dgcStoresBankAccount.DataPropertyName = "IdStore";
            dgcStoresBankAccount.HeaderText = "bankas konts";
            dgcStoresBankAccount.Name = "dgcStoresBankAccount";
            dgcStoresBankAccount.ReadOnly = true;
            dgcStoresBankAccount.Width = 160;
            // 
            // dgvLines
            // 
            dgvLines.AllowUserToAddRows = false;
            dgvLines.AllowUserToDeleteRows = false;
            dgvLines.AutoGenerateColumns = false;
            dgvLines.BackgroundColor = System.Drawing.SystemColors.Control;
            dgvLines.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvLines.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] { dgcLineLineId, dgcLineIdItem, dgcLineItemBarCode, dgcLineItemName, dgcLineQuantity, dgcLineUnitCode, dgcLineCoef, dgcLineUnitPrice, dgcLineAllowanceCharge, dgcLineLineAmount, dgcLineVatRate, dgcLineSkip, dgcLineMatchText });
            dgvLines.DataSource = bsLines;
            dgvLines.Dock = System.Windows.Forms.DockStyle.Fill;
            dgvLines.Location = new System.Drawing.Point(0, 0);
            dgvLines.Name = "dgvLines";
            dgvLines.Size = new System.Drawing.Size(1001, 143);
            dgvLines.TabIndex = 0;
            dgvLines.CellFormatting += dgvLines_CellFormatting;
            // 
            // dgcLineLineId
            // 
            dgcLineLineId.DataPropertyName = "LineId";
            dgcLineLineId.HeaderText = "npk.";
            dgcLineLineId.Name = "dgcLineLineId";
            dgcLineLineId.ReadOnly = true;
            dgcLineLineId.Width = 40;
            // 
            // dgcLineIdItem
            // 
            dgcLineIdItem.DataPropertyName = "IdItem";
            dgcLineIdItem.DataSource = bsItems;
            dgcLineIdItem.DisplayMember = "BARCODE";
            dgcLineIdItem.HeaderText = "kods";
            dgcLineIdItem.Name = "dgcLineIdItem";
            dgcLineIdItem.Resizable = System.Windows.Forms.DataGridViewTriState.True;
            dgcLineIdItem.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.Automatic;
            dgcLineIdItem.ToolTipText = "rēķina rindā: partnera preces kods; importa rindā: mūsu artikuls";
            dgcLineIdItem.ValueMember = "ID";
            dgcLineIdItem.Width = 150;
            // 
            // bsItems
            // 
            bsItems.DataMember = "M_ITEMS";
            bsItems.MyDataSource = "KlonsMData";
            bsItems.Sort = "BARCODE";
            // 
            // dgcLineItemBarCode
            // 
            dgcLineItemBarCode.DataPropertyName = "BarCode";
            dgcLineItemBarCode.HeaderText = "svītrkods";
            dgcLineItemBarCode.Name = "dgcLineItemBarCode";
            dgcLineItemBarCode.ReadOnly = true;
            dgcLineItemBarCode.Width = 150;
            // 
            // dgcLineItemName
            // 
            dgcLineItemName.DataPropertyName = "Name";
            dgcLineItemName.HeaderText = "nosaukums";
            dgcLineItemName.Name = "dgcLineItemName";
            dgcLineItemName.ReadOnly = true;
            dgcLineItemName.ToolTipText = "rēķina rindā: nosaukums rēķinā; importa rindā: mūsu artikula nosaukums";
            dgcLineItemName.Width = 280;
            // 
            // dgcLineQuantity
            // 
            dgcLineQuantity.DataPropertyName = "Quantity";
            dataGridViewCellStyle1.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle1.Format = "0.####";
            dgcLineQuantity.DefaultCellStyle = dataGridViewCellStyle1;
            dgcLineQuantity.HeaderText = "daudz.";
            dgcLineQuantity.Name = "dgcLineQuantity";
            dgcLineQuantity.ReadOnly = true;
            dgcLineQuantity.Width = 80;
            // 
            // dgcLineUnitCode
            // 
            dgcLineUnitCode.DataPropertyName = "Unit";
            dgcLineUnitCode.HeaderText = "mērv.";
            dgcLineUnitCode.Name = "dgcLineUnitCode";
            dgcLineUnitCode.ReadOnly = true;
            dgcLineUnitCode.Width = 60;
            // 
            // dgcLineCoef
            // 
            dgcLineCoef.DataPropertyName = "Coef";
            dataGridViewCellStyle2.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle2.Format = "0.######";
            dgcLineCoef.DefaultCellStyle = dataGridViewCellStyle2;
            dgcLineCoef.HeaderText = "koef.";
            dgcLineCoef.Name = "dgcLineCoef";
            dgcLineCoef.ToolTipText = "importa rindas daudzums = rēķina daudzums x koeficients";
            dgcLineCoef.Width = 60;
            // 
            // dgcLineUnitPrice
            // 
            dgcLineUnitPrice.DataPropertyName = "Price";
            dataGridViewCellStyle3.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle3.Format = "0.00####";
            dgcLineUnitPrice.DefaultCellStyle = dataGridViewCellStyle3;
            dgcLineUnitPrice.HeaderText = "cena";
            dgcLineUnitPrice.Name = "dgcLineUnitPrice";
            dgcLineUnitPrice.ReadOnly = true;
            dgcLineUnitPrice.ToolTipText = "rēķina rindā: vienības cena bez PVN un atlaidēm; importa rindā: dokumenta rindas cena";
            dgcLineUnitPrice.Width = 80;
            // 
            // dgcLineAllowanceCharge
            // 
            dgcLineAllowanceCharge.DataPropertyName = "Allowance";
            dataGridViewCellStyle4.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle4.Format = "N2";
            dgcLineAllowanceCharge.DefaultCellStyle = dataGridViewCellStyle4;
            dgcLineAllowanceCharge.HeaderText = "atlaide";
            dgcLineAllowanceCharge.Name = "dgcLineAllowanceCharge";
            dgcLineAllowanceCharge.ReadOnly = true;
            dgcLineAllowanceCharge.ToolTipText = "rēķina rindā: rindas atlaides (-) un uzcenojumi (+); importa rindā: dokumenta atlaižu / izmaksu daļa";
            dgcLineAllowanceCharge.Width = 70;
            // 
            // dgcLineLineAmount
            // 
            dgcLineLineAmount.DataPropertyName = "Amount";
            dataGridViewCellStyle5.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle5.Format = "N2";
            dgcLineLineAmount.DefaultCellStyle = dataGridViewCellStyle5;
            dgcLineLineAmount.HeaderText = "summa";
            dgcLineLineAmount.Name = "dgcLineLineAmount";
            dgcLineLineAmount.ReadOnly = true;
            dgcLineLineAmount.ToolTipText = "rindas summa bez PVN";
            dgcLineLineAmount.Width = 80;
            // 
            // dgcLineVatRate
            // 
            dgcLineVatRate.DataPropertyName = "Vat";
            dataGridViewCellStyle6.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleCenter;
            dgcLineVatRate.DefaultCellStyle = dataGridViewCellStyle6;
            dgcLineVatRate.HeaderText = "PVN";
            dgcLineVatRate.Name = "dgcLineVatRate";
            dgcLineVatRate.ReadOnly = true;
            dgcLineVatRate.ToolTipText = "rēķina rindā: PVN kategorija un likme rēķinā; importa rindā: dokumenta rindas PVN likme";
            dgcLineVatRate.Width = 70;
            // 
            // dgcLineSkip
            // 
            dgcLineSkip.DataPropertyName = "Skip";
            dgcLineSkip.FalseValue = "false";
            dgcLineSkip.HeaderText = "izlaist";
            dgcLineSkip.Name = "dgcLineSkip";
            dgcLineSkip.Resizable = System.Windows.Forms.DataGridViewTriState.True;
            dgcLineSkip.ToolTipText = "rindu neiekļaut dokumentā";
            dgcLineSkip.TrueValue = "true";
            dgcLineSkip.Width = 50;
            // 
            // dgcLineMatchText
            // 
            dgcLineMatchText.DataPropertyName = "MatchText";
            dgcLineMatchText.HeaderText = "atbilstība";
            dgcLineMatchText.Name = "dgcLineMatchText";
            dgcLineMatchText.ReadOnly = true;
            dgcLineMatchText.ToolTipText = "kā atrasts mūsu artikuls";
            dgcLineMatchText.Width = 110;
            // 
            // bsUnits
            // 
            bsUnits.DataMember = "M_UNITS";
            bsUnits.MyDataSource = "KlonsMData";
            bsUnits.Sort = "CODE";
            // 
            // myAdapterManager1
            // 
            myAdapterManager1.MyDataSource = "KlonsMData";
            myAdapterManager1.TableNames = new string[]
    {
    "M_ITEMS",
    "M_DOCS",
    "M_ROWS",
    "M_STORES",
    "M_UNITS",
    "M_ITEMS_MAP",
    null
    };
            // 
            // Form_EInvoiceImport
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(1001, 376);
            Controls.Add(mySplitContainer1);
            Controls.Add(toolStrip1);
            Name = "Form_EInvoiceImport";
            Text = "e-rēķina imports";
            Load += Form_EInvoiceImport_Load;
            toolStrip1.ResumeLayout(false);
            toolStrip1.PerformLayout();
            mySplitContainer1.Panel1.ResumeLayout(false);
            mySplitContainer1.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)mySplitContainer1).EndInit();
            mySplitContainer1.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)dgvStores).EndInit();
            ((System.ComponentModel.ISupportInitialize)bsStores).EndInit();
            ((System.ComponentModel.ISupportInitialize)bsImportStores).EndInit();
            ((System.ComponentModel.ISupportInitialize)dgvLines).EndInit();
            ((System.ComponentModel.ISupportInitialize)bsItems).EndInit();
            ((System.ComponentModel.ISupportInitialize)bsLines).EndInit();
            ((System.ComponentModel.ISupportInitialize)bsUnits).EndInit();
            ((System.ComponentModel.ISupportInitialize)myAdapterManager1).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.ToolStrip toolStrip1;
        private KlonsLIB.Components.MySplitContainer mySplitContainer1;
        private System.Windows.Forms.RichTextBox tbDocData;
        private KlonsLIB.Components.MyDataGridView dgvStores;
        private KlonsLIB.Components.MyDataGridView dgvLines;
        private KlonsLIB.Data.MyBindingSource bsStores;
        private KlonsLIB.Data.MyBindingSource bsItems;
        private KlonsLIB.Data.MyBindingSource bsUnits;
        private KlonsLIB.Data.MyAdapterManager myAdapterManager1;
        private System.Windows.Forms.BindingSource bsImportStores;
        private System.Windows.Forms.BindingSource bsLines;
        private System.Windows.Forms.ToolStripDropDownButton tsbMapBy;
        private System.Windows.Forms.ToolStripMenuItem tsbMapByName;
        private System.Windows.Forms.ToolStripMenuItem tsbMapByBarCode;
        private System.Windows.Forms.ToolStripMenuItem tsbMapByCode;
        private System.Windows.Forms.ToolStripDropDownButton tsbHandleDocAllowancesCharges;
        private System.Windows.Forms.ToolStripMenuItem tsbAddLine;
        private System.Windows.Forms.ToolStripMenuItem tsbSplitBetweenRows;
        private System.Windows.Forms.ToolStripDropDownButton tsbImportDrop;
        private System.Windows.Forms.ToolStripMenuItem tsbImportAndMove;
        private System.Windows.Forms.ToolStripMenuItem tsbImport;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcLineLineId;
        private KlonsLIB.Components.MyDgvTextboxColumn2 dgcLineIdItem;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcLineItemBarCode;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcLineItemName;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcLineQuantity;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcLineUnitCode;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcLineCoef;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcLineUnitPrice;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcLineAllowanceCharge;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcLineLineAmount;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcLineVatRate;
        private KlonsLIB.Components.MyDgvCheckBoxColumn dgcLineSkip;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcLineMatchText;
        private KlonsLIB.Components.MyDgvTextboxColumn2 dgcStoresIdStoewOur;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcStoresNameOur;
        private KlonsLIB.Components.MyDgvTextboxColumn2 dgcStoresCode;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcStoresName;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcStoresRegNr;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcStoresVatRegNr;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcStoresAddress;
        private System.Windows.Forms.DataGridViewTextBoxColumn dgcStoresBankAccount;
    }
}