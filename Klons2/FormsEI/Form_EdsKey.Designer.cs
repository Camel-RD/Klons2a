namespace KlonsM.FormsEI
{
    partial class Form_EdsKey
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
            tbKeyId = new System.Windows.Forms.TextBox();
            label13 = new System.Windows.Forms.Label();
            label1 = new System.Windows.Forms.Label();
            tbKeyFile = new KlonsLIB.Components.TextBoxWithButton();
            cmSave = new System.Windows.Forms.Button();
            cmCancel = new System.Windows.Forms.Button();
            label2 = new System.Windows.Forms.Label();
            tbPassword = new System.Windows.Forms.TextBox();
            SuspendLayout();
            // 
            // tbKeyId
            // 
            tbKeyId.Location = new System.Drawing.Point(12, 29);
            tbKeyId.Name = "tbKeyId";
            tbKeyId.Size = new System.Drawing.Size(164, 23);
            tbKeyId.TabIndex = 10;
            // 
            // label13
            // 
            label13.AutoSize = true;
            label13.Location = new System.Drawing.Point(12, 9);
            label13.Name = "label13";
            label13.Size = new System.Drawing.Size(81, 17);
            label13.TabIndex = 12;
            label13.Text = "Atslēgas id:";
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new System.Drawing.Point(12, 66);
            label1.Name = "label1";
            label1.Size = new System.Drawing.Size(95, 17);
            label1.TabIndex = 11;
            label1.Text = "Atslēgas fails:";
            // 
            // tbKeyFile
            // 
            tbKeyFile.BorderColor = System.Drawing.SystemColors.ControlDarkDark;
            tbKeyFile.Location = new System.Drawing.Point(12, 86);
            tbKeyFile.Name = "tbKeyFile";
            tbKeyFile.ShowButton = true;
            tbKeyFile.Size = new System.Drawing.Size(357, 23);
            tbKeyFile.TabIndex = 9;
            tbKeyFile.ButtonClicked += tbKeyFile_ButtonClicked;
            // 
            // cmSave
            // 
            cmSave.Location = new System.Drawing.Point(155, 185);
            cmSave.Name = "cmSave";
            cmSave.Size = new System.Drawing.Size(104, 39);
            cmSave.TabIndex = 13;
            cmSave.Text = "Saglabāt";
            cmSave.UseVisualStyleBackColor = true;
            cmSave.Click += cmSave_Click;
            // 
            // cmCancel
            // 
            cmCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            cmCancel.Location = new System.Drawing.Point(265, 185);
            cmCancel.Name = "cmCancel";
            cmCancel.Size = new System.Drawing.Size(104, 39);
            cmCancel.TabIndex = 13;
            cmCancel.Text = "Atcelt";
            cmCancel.UseVisualStyleBackColor = true;
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Location = new System.Drawing.Point(12, 123);
            label2.Name = "label2";
            label2.Size = new System.Drawing.Size(53, 17);
            label2.TabIndex = 12;
            label2.Text = "Parole:";
            // 
            // tbPassword
            // 
            tbPassword.Location = new System.Drawing.Point(12, 143);
            tbPassword.Name = "tbPassword";
            tbPassword.Size = new System.Drawing.Size(164, 23);
            tbPassword.TabIndex = 10;
            // 
            // Form_EdsKey
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(382, 232);
            Controls.Add(cmCancel);
            Controls.Add(cmSave);
            Controls.Add(tbPassword);
            Controls.Add(label2);
            Controls.Add(tbKeyId);
            Controls.Add(label13);
            Controls.Add(label1);
            Controls.Add(tbKeyFile);
            Name = "Form_EdsKey";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = "Saglabāt EDS API sertifikātu";
            Load += Form_EdsKey_Load;
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.TextBox tbSettingsEmailServer;
        private System.Windows.Forms.Label label13;
        private System.Windows.Forms.Label label1;
        private KlonsLIB.Components.TextBoxWithButton tbKeyFile;
        private System.Windows.Forms.TextBox tbKeyId;
        private System.Windows.Forms.Button cmSave;
        private System.Windows.Forms.Button cmCancel;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.TextBox tbPassword;
    }
}