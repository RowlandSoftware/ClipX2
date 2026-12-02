namespace ClipX2.UI
{
    partial class DateFormatDialog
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
            labelFormat = new System.Windows.Forms.Label();
            textBoxFormat = new System.Windows.Forms.TextBox();
            labelPreviewCaption = new System.Windows.Forms.Label();
            labelPreview = new System.Windows.Forms.Label();
            labelCodes = new System.Windows.Forms.Label();
            buttonOK = new System.Windows.Forms.Button();
            buttonCancel = new System.Windows.Forms.Button();
            SuspendLayout();
            //
            // labelFormat
            //
            labelFormat.AutoSize = true;
            labelFormat.Location = new System.Drawing.Point(12, 16);
            labelFormat.Name = "labelFormat";
            labelFormat.Size = new System.Drawing.Size(52, 17);
            labelFormat.TabIndex = 0;
            labelFormat.Text = "&Format:";
            //
            // textBoxFormat
            //
            textBoxFormat.Location = new System.Drawing.Point(80, 12);
            textBoxFormat.MaxLength = 64;
            textBoxFormat.Name = "textBoxFormat";
            textBoxFormat.Size = new System.Drawing.Size(300, 25);
            textBoxFormat.TabIndex = 1;
            textBoxFormat.Text = "d MMMM yyyy";
            //
            // labelPreviewCaption
            //
            labelPreviewCaption.AutoSize = true;
            labelPreviewCaption.Location = new System.Drawing.Point(12, 48);
            labelPreviewCaption.Name = "labelPreviewCaption";
            labelPreviewCaption.Size = new System.Drawing.Size(39, 17);
            labelPreviewCaption.TabIndex = 2;
            labelPreviewCaption.Text = "Now:";
            //
            // labelPreview
            //
            labelPreview.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold);
            labelPreview.Location = new System.Drawing.Point(80, 48);
            labelPreview.Name = "labelPreview";
            labelPreview.Size = new System.Drawing.Size(300, 20);
            labelPreview.TabIndex = 3;
            //
            // labelCodes
            //
            labelCodes.ForeColor = System.Drawing.SystemColors.GrayText;
            labelCodes.Location = new System.Drawing.Point(12, 78);
            labelCodes.Name = "labelCodes";
            labelCodes.Size = new System.Drawing.Size(368, 150);
            labelCodes.TabIndex = 4;
            labelCodes.Text = "Day: d 2,  dd 02,  ddd Wed,  dddd Wednesday\r\nMonth: M 12,  MM 12,  MMM Dec,  MMMM December\r\nYear: yy 26,  yyyy 2026\r\nHour: H 14,  HH 14,  h 2,  hh 02;  tt AM or PM\r\nMinutes mm,  seconds ss\r\nOther characters stay as they are: / - . , : and spaces.\r\nWords in 'single quotes' too: dddd 'the' d.";
            //
            // buttonOK
            //
            buttonOK.DialogResult = System.Windows.Forms.DialogResult.OK;
            buttonOK.Location = new System.Drawing.Point(194, 236);
            buttonOK.Name = "buttonOK";
            buttonOK.Size = new System.Drawing.Size(90, 30);
            buttonOK.TabIndex = 5;
            buttonOK.Text = "OK";
            buttonOK.UseVisualStyleBackColor = true;
            //
            // buttonCancel
            //
            buttonCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            buttonCancel.Location = new System.Drawing.Point(290, 236);
            buttonCancel.Name = "buttonCancel";
            buttonCancel.Size = new System.Drawing.Size(90, 30);
            buttonCancel.TabIndex = 6;
            buttonCancel.Text = "Cancel";
            buttonCancel.UseVisualStyleBackColor = true;
            //
            // DateFormatDialog
            //
            AcceptButton = buttonOK;
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            CancelButton = buttonCancel;
            ClientSize = new System.Drawing.Size(394, 278);
            Controls.Add(labelFormat);
            Controls.Add(textBoxFormat);
            Controls.Add(labelPreviewCaption);
            Controls.Add(labelPreview);
            Controls.Add(labelCodes);
            Controls.Add(buttonOK);
            Controls.Add(buttonCancel);
            Font = new System.Drawing.Font("Segoe UI", 9.75F);
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "DateFormatDialog";
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = "Date and time format";
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label labelFormat;
        private System.Windows.Forms.TextBox textBoxFormat;
        private System.Windows.Forms.Label labelPreviewCaption;
        private System.Windows.Forms.Label labelPreview;
        private System.Windows.Forms.Label labelCodes;
        private System.Windows.Forms.Button buttonOK;
        private System.Windows.Forms.Button buttonCancel;
    }
}
