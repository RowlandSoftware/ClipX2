namespace ClipX2.UI
{
    partial class ReplacementEditorDialog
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
            labelTitle = new System.Windows.Forms.Label();
            buttonDateTime = new System.Windows.Forms.Button();
            textBoxReplacement = new System.Windows.Forms.TextBox();
            buttonOK = new System.Windows.Forms.Button();
            buttonCancel = new System.Windows.Forms.Button();
            SuspendLayout();
            //
            // labelTitle
            //
            labelTitle.AutoSize = true;
            labelTitle.Location = new System.Drawing.Point(12, 16);
            labelTitle.Name = "labelTitle";
            labelTitle.Size = new System.Drawing.Size(86, 17);
            labelTitle.TabIndex = 0;
            labelTitle.Text = "&Replacement:";
            //
            // buttonDateTime
            //
            buttonDateTime.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            buttonDateTime.Location = new System.Drawing.Point(358, 10);
            buttonDateTime.Name = "buttonDateTime";
            buttonDateTime.Size = new System.Drawing.Size(110, 27);
            buttonDateTime.TabIndex = 2;
            buttonDateTime.Text = "Date/&Time ▾";
            buttonDateTime.UseVisualStyleBackColor = true;
            //
            // textBoxReplacement
            //
            textBoxReplacement.AcceptsReturn = true;
            textBoxReplacement.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            textBoxReplacement.Location = new System.Drawing.Point(15, 44);
            textBoxReplacement.Multiline = true;
            textBoxReplacement.Name = "textBoxReplacement";
            textBoxReplacement.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            textBoxReplacement.Size = new System.Drawing.Size(453, 180);
            textBoxReplacement.TabIndex = 1;
            //
            // buttonOK
            //
            buttonOK.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
            buttonOK.DialogResult = System.Windows.Forms.DialogResult.OK;
            buttonOK.Location = new System.Drawing.Point(282, 236);
            buttonOK.Name = "buttonOK";
            buttonOK.Size = new System.Drawing.Size(90, 30);
            buttonOK.TabIndex = 3;
            buttonOK.Text = "OK";
            buttonOK.UseVisualStyleBackColor = true;
            //
            // buttonCancel
            //
            buttonCancel.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
            buttonCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            buttonCancel.Location = new System.Drawing.Point(378, 236);
            buttonCancel.Name = "buttonCancel";
            buttonCancel.Size = new System.Drawing.Size(90, 30);
            buttonCancel.TabIndex = 4;
            buttonCancel.Text = "Cancel";
            buttonCancel.UseVisualStyleBackColor = true;
            //
            // ReplacementEditorDialog
            //
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            CancelButton = buttonCancel;
            ClientSize = new System.Drawing.Size(480, 278);
            Controls.Add(labelTitle);
            Controls.Add(textBoxReplacement);
            Controls.Add(buttonDateTime);
            Controls.Add(buttonOK);
            Controls.Add(buttonCancel);
            Font = new System.Drawing.Font("Segoe UI", 9.75F);
            MaximizeBox = false;
            MinimizeBox = false;
            MinimumSize = new System.Drawing.Size(360, 220);
            Name = "ReplacementEditorDialog";
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = "Replacement";
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label labelTitle;
        private System.Windows.Forms.Button buttonDateTime;
        private System.Windows.Forms.TextBox textBoxReplacement;
        private System.Windows.Forms.Button buttonOK;
        private System.Windows.Forms.Button buttonCancel;
    }
}
