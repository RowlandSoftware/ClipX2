namespace ClipX2.UI
{
    partial class SetNameDialog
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
            textBoxName = new System.Windows.Forms.TextBox();
            labelMessage = new System.Windows.Forms.Label();
            buttonOK = new System.Windows.Forms.Button();
            buttonCancel = new System.Windows.Forms.Button();
            SuspendLayout();
            //
            // labelPrompt
            //
            labelPrompt.AutoSize = true;
            labelPrompt.Location = new System.Drawing.Point(12, 14);
            labelPrompt.Name = "labelPrompt";
            labelPrompt.Size = new System.Drawing.Size(115, 17);
            labelPrompt.TabIndex = 0;
            labelPrompt.Text = "&Name of the set:";
            //
            // textBoxName
            //
            textBoxName.Location = new System.Drawing.Point(15, 38);
            textBoxName.MaxLength = 60;
            textBoxName.Name = "textBoxName";
            textBoxName.Size = new System.Drawing.Size(340, 25);
            textBoxName.TabIndex = 1;
            //
            // labelMessage
            //
            labelMessage.ForeColor = System.Drawing.Color.Firebrick;
            labelMessage.Location = new System.Drawing.Point(12, 68);
            labelMessage.Name = "labelMessage";
            labelMessage.Size = new System.Drawing.Size(343, 20);
            labelMessage.TabIndex = 2;
            //
            // buttonOK
            //
            buttonOK.Location = new System.Drawing.Point(169, 94);
            buttonOK.Name = "buttonOK";
            buttonOK.Size = new System.Drawing.Size(90, 30);
            buttonOK.TabIndex = 3;
            buttonOK.Text = "OK";
            buttonOK.UseVisualStyleBackColor = true;
            //
            // buttonCancel
            //
            buttonCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            buttonCancel.Location = new System.Drawing.Point(265, 94);
            buttonCancel.Name = "buttonCancel";
            buttonCancel.Size = new System.Drawing.Size(90, 30);
            buttonCancel.TabIndex = 4;
            buttonCancel.Text = "Cancel";
            buttonCancel.UseVisualStyleBackColor = true;
            //
            // SetNameDialog
            //
            AcceptButton = buttonOK;
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            CancelButton = buttonCancel;
            ClientSize = new System.Drawing.Size(370, 136);
            Controls.Add(labelPrompt);
            Controls.Add(textBoxName);
            Controls.Add(labelMessage);
            Controls.Add(buttonOK);
            Controls.Add(buttonCancel);
            Font = new System.Drawing.Font("Segoe UI", 9.75F);
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "SetNameDialog";
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = "New set";
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label labelPrompt;
        private System.Windows.Forms.TextBox textBoxName;
        private System.Windows.Forms.Label labelMessage;
        private System.Windows.Forms.Button buttonOK;
        private System.Windows.Forms.Button buttonCancel;
    }
}
