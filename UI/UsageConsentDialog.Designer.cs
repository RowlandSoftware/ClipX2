namespace ClipX2.UI
{
    partial class UsageConsentDialog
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(UsageConsentDialog));
            labelQuestion = new System.Windows.Forms.Label();
            labelDetail = new System.Windows.Forms.Label();
            linkPrivacy = new System.Windows.Forms.LinkLabel();
            labelSettings = new System.Windows.Forms.Label();
            buttonYes = new System.Windows.Forms.Button();
            buttonNo = new System.Windows.Forms.Button();
            SuspendLayout();
            // 
            // labelQuestion
            // 
            labelQuestion.Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Bold);
            labelQuestion.Location = new System.Drawing.Point(16, 16);
            labelQuestion.Name = "labelQuestion";
            labelQuestion.Size = new System.Drawing.Size(448, 24);
            labelQuestion.TabIndex = 0;
            labelQuestion.Text = "Help improve ClipX?";
            // 
            // labelDetail
            // 
            labelDetail.Font = new System.Drawing.Font("Segoe UI", 10.875F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
            labelDetail.Location = new System.Drawing.Point(16, 52);
            labelDetail.Name = "labelDetail";
            labelDetail.Size = new System.Drawing.Size(448, 88);
            labelDetail.TabIndex = 1;
            labelDetail.Text = resources.GetString("labelDetail.Text");
            // 
            // linkPrivacy
            // 
            linkPrivacy.AutoSize = true;
            linkPrivacy.Location = new System.Drawing.Point(16, 144);
            linkPrivacy.Name = "linkPrivacy";
            linkPrivacy.Size = new System.Drawing.Size(153, 17);
            linkPrivacy.TabIndex = 2;
            linkPrivacy.TabStop = true;
            linkPrivacy.Text = "What is sent, and privacy";
            // 
            // labelSettings
            // 
            labelSettings.ForeColor = System.Drawing.SystemColors.GrayText;
            labelSettings.Location = new System.Drawing.Point(16, 172);
            labelSettings.Name = "labelSettings";
            labelSettings.Size = new System.Drawing.Size(448, 22);
            labelSettings.TabIndex = 3;
            labelSettings.Text = "You can change this at any time: Settings, General.";
            // 
            // buttonYes
            // 
            buttonYes.DialogResult = System.Windows.Forms.DialogResult.Yes;
            buttonYes.Location = new System.Drawing.Point(220, 206);
            buttonYes.Name = "buttonYes";
            buttonYes.Size = new System.Drawing.Size(120, 30);
            buttonYes.TabIndex = 4;
            buttonYes.Text = "&Yes, share";
            buttonYes.UseVisualStyleBackColor = true;
            // 
            // buttonNo
            // 
            buttonNo.DialogResult = System.Windows.Forms.DialogResult.No;
            buttonNo.Location = new System.Drawing.Point(346, 206);
            buttonNo.Name = "buttonNo";
            buttonNo.Size = new System.Drawing.Size(118, 30);
            buttonNo.TabIndex = 5;
            buttonNo.Text = "&No, thanks";
            buttonNo.UseVisualStyleBackColor = true;
            // 
            // UsageConsentDialog
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            CancelButton = buttonNo;
            ClientSize = new System.Drawing.Size(480, 250);
            Controls.Add(labelQuestion);
            Controls.Add(labelDetail);
            Controls.Add(linkPrivacy);
            Controls.Add(labelSettings);
            Controls.Add(buttonYes);
            Controls.Add(buttonNo);
            Font = new System.Drawing.Font("Segoe UI", 9.75F);
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "UsageConsentDialog";
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = "ClipX";
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label labelQuestion;
        private System.Windows.Forms.Label labelDetail;
        private System.Windows.Forms.LinkLabel linkPrivacy;
        private System.Windows.Forms.Label labelSettings;
        private System.Windows.Forms.Button buttonYes;
        private System.Windows.Forms.Button buttonNo;
    }
}
