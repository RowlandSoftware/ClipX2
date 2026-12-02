namespace ClipX2.UI
{
    partial class ChooseSetDialog
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            labelPrompt = new System.Windows.Forms.Label();
            comboSet = new System.Windows.Forms.ComboBox();
            buttonOK = new System.Windows.Forms.Button();
            buttonCancel = new System.Windows.Forms.Button();
            SuspendLayout();
            //
            // labelPrompt
            //
            labelPrompt.Location = new System.Drawing.Point(12, 12);
            labelPrompt.Name = "labelPrompt";
            labelPrompt.Size = new System.Drawing.Size(346, 40);
            labelPrompt.TabIndex = 0;
            labelPrompt.Text = "Expand abbreviations with which &set? (The always-on set runs as well.)";
            //
            // comboSet
            //
            comboSet.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            comboSet.Location = new System.Drawing.Point(15, 56);
            comboSet.Name = "comboSet";
            comboSet.Size = new System.Drawing.Size(340, 25);
            comboSet.TabIndex = 1;
            //
            // buttonOK
            //
            buttonOK.DialogResult = System.Windows.Forms.DialogResult.OK;
            buttonOK.Location = new System.Drawing.Point(169, 96);
            buttonOK.Name = "buttonOK";
            buttonOK.Size = new System.Drawing.Size(90, 30);
            buttonOK.TabIndex = 2;
            buttonOK.Text = "OK";
            buttonOK.UseVisualStyleBackColor = true;
            //
            // buttonCancel
            //
            buttonCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            buttonCancel.Location = new System.Drawing.Point(265, 96);
            buttonCancel.Name = "buttonCancel";
            buttonCancel.Size = new System.Drawing.Size(90, 30);
            buttonCancel.TabIndex = 3;
            buttonCancel.Text = "Cancel";
            buttonCancel.UseVisualStyleBackColor = true;
            //
            // ChooseSetDialog
            //
            AcceptButton = buttonOK;
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            CancelButton = buttonCancel;
            ClientSize = new System.Drawing.Size(370, 138);
            Controls.Add(labelPrompt);
            Controls.Add(comboSet);
            Controls.Add(buttonOK);
            Controls.Add(buttonCancel);
            Font = new System.Drawing.Font("Segoe UI", 9.75F);
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "ChooseSetDialog";
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = "Auto-Expand";
            ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.Label labelPrompt;
        private System.Windows.Forms.ComboBox comboSet;
        private System.Windows.Forms.Button buttonOK;
        private System.Windows.Forms.Button buttonCancel;
    }
}
