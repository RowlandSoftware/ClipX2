namespace ClipX2.UI
{
    partial class PasteOptionsChip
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
            labelPasted = new System.Windows.Forms.Label();
            buttonKeep = new System.Windows.Forms.Button();
            buttonTextOnly = new System.Windows.Forms.Button();
            SuspendLayout();
            //
            // labelPasted
            //
            labelPasted.AutoSize = true;
            labelPasted.ForeColor = System.Drawing.SystemColors.GrayText;
            labelPasted.Location = new System.Drawing.Point(6, 14);
            labelPasted.Name = "labelPasted";
            labelPasted.Size = new System.Drawing.Size(42, 15);
            labelPasted.TabIndex = 0;
            labelPasted.Text = "Pasted:";
            //
            // buttonKeep
            //
            buttonKeep.FlatAppearance.BorderColor = System.Drawing.SystemColors.Highlight;
            buttonKeep.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            buttonKeep.Font = new System.Drawing.Font("Segoe UI", 8.25F, System.Drawing.FontStyle.Bold);
            buttonKeep.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
            buttonKeep.Location = new System.Drawing.Point(54, 5);
            buttonKeep.Name = "buttonKeep";
            buttonKeep.Padding = new System.Windows.Forms.Padding(3, 0, 3, 0);
            buttonKeep.Size = new System.Drawing.Size(134, 34);
            buttonKeep.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageBeforeText;
            buttonKeep.TabIndex = 1;
            buttonKeep.TabStop = false;
            buttonKeep.Text = "Keep formatting";
            buttonKeep.UseVisualStyleBackColor = false;
            //
            // buttonTextOnly
            //
            buttonTextOnly.FlatAppearance.BorderColor = System.Drawing.SystemColors.ControlDark;
            buttonTextOnly.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            buttonTextOnly.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            buttonTextOnly.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
            buttonTextOnly.Location = new System.Drawing.Point(192, 5);
            buttonTextOnly.Name = "buttonTextOnly";
            buttonTextOnly.Padding = new System.Windows.Forms.Padding(3, 0, 3, 0);
            buttonTextOnly.Size = new System.Drawing.Size(98, 34);
            buttonTextOnly.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageBeforeText;
            buttonTextOnly.TabIndex = 2;
            buttonTextOnly.TabStop = false;
            buttonTextOnly.Text = "Text only";
            buttonTextOnly.UseVisualStyleBackColor = false;
            //
            // PasteOptionsChip
            //
            AutoScaleDimensions = new System.Drawing.SizeF(6F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            BackColor = System.Drawing.SystemColors.Window;
            ClientSize = new System.Drawing.Size(294, 44);
            Controls.Add(labelPasted);
            Controls.Add(buttonKeep);
            Controls.Add(buttonTextOnly);
            Font = new System.Drawing.Font("Segoe UI", 8.25F);
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "PasteOptionsChip";
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = System.Windows.Forms.FormStartPosition.Manual;
            Text = "Paste options";
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label labelPasted;
        private System.Windows.Forms.Button buttonKeep;
        private System.Windows.Forms.Button buttonTextOnly;
    }
}
