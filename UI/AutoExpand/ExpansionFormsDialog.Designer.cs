namespace ClipX2.UI
{
    partial class ExpansionFormsDialog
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
            components = new System.ComponentModel.Container();
            labelEntry = new System.Windows.Forms.Label();
            labelIntro = new System.Windows.Forms.Label();
            labelHeadEnding = new System.Windows.Forms.Label();
            labelHeadSuffix = new System.Windows.Forms.Label();
            labelHeadResult = new System.Windows.Forms.Label();
            panelRows = new System.Windows.Forms.Panel();
            buttonAddCustom = new System.Windows.Forms.Button();
            labelMessage = new System.Windows.Forms.Label();
            buttonHelp = new System.Windows.Forms.Button();
            buttonOK = new System.Windows.Forms.Button();
            buttonCancel = new System.Windows.Forms.Button();
            toolTip = new System.Windows.Forms.ToolTip(components);
            SuspendLayout();
            // 
            // labelEntry
            // 
            labelEntry.AutoEllipsis = true;
            labelEntry.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold);
            labelEntry.Location = new System.Drawing.Point(12, 12);
            labelEntry.Name = "labelEntry";
            labelEntry.Size = new System.Drawing.Size(596, 20);
            labelEntry.TabIndex = 0;
            labelEntry.Text = "/syn → synergy";
            // 
            // labelIntro
            // 
            labelIntro.ForeColor = System.Drawing.SystemColors.GrayText;
            labelIntro.Location = new System.Drawing.Point(12, 34);
            labelIntro.Name = "labelIntro";
            labelIntro.Size = new System.Drawing.Size(596, 38);
            labelIntro.TabIndex = 1;
            labelIntro.Text = "Tick the forms you want: the abbreviation and suffix (/syn + s = /syns) give the word on the right. Real words come first in each list (✓: in the spelling dictionary); or type your own.";
            // 
            // labelHeadEnding
            // 
            labelHeadEnding.AutoSize = true;
            labelHeadEnding.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold);
            labelHeadEnding.Location = new System.Drawing.Point(14, 78);
            labelHeadEnding.Name = "labelHeadEnding";
            labelHeadEnding.Size = new System.Drawing.Size(51, 17);
            labelHeadEnding.TabIndex = 2;
            labelHeadEnding.Text = "Ending";
            // 
            // labelHeadSuffix
            // 
            labelHeadSuffix.AutoSize = true;
            labelHeadSuffix.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold);
            labelHeadSuffix.Location = new System.Drawing.Point(180, 78);
            labelHeadSuffix.Name = "labelHeadSuffix";
            labelHeadSuffix.Size = new System.Drawing.Size(44, 17);
            labelHeadSuffix.TabIndex = 3;
            labelHeadSuffix.Text = "Suffix";
            // 
            // labelHeadResult
            // 
            labelHeadResult.AutoSize = true;
            labelHeadResult.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold);
            labelHeadResult.Location = new System.Drawing.Point(244, 78);
            labelHeadResult.Name = "labelHeadResult";
            labelHeadResult.Size = new System.Drawing.Size(76, 17);
            labelHeadResult.TabIndex = 4;
            labelHeadResult.Text = "Expands to";
            // 
            // panelRows
            // 
            panelRows.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            panelRows.AutoScroll = true;
            panelRows.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            panelRows.Location = new System.Drawing.Point(12, 100);
            panelRows.Name = "panelRows";
            panelRows.Size = new System.Drawing.Size(596, 380);
            panelRows.TabIndex = 5;
            // 
            // buttonAddCustom
            // 
            buttonAddCustom.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
            buttonAddCustom.Location = new System.Drawing.Point(12, 486);
            buttonAddCustom.Name = "buttonAddCustom";
            buttonAddCustom.Size = new System.Drawing.Size(175, 30);
            buttonAddCustom.TabIndex = 6;
            buttonAddCustom.Text = "+ &Custom word form";
            toolTip.SetToolTip(buttonAddCustom, "A form of your own: any suffix, any text");
            buttonAddCustom.UseVisualStyleBackColor = true;
            // 
            // labelMessage
            // 
            labelMessage.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            labelMessage.ForeColor = System.Drawing.Color.Firebrick;
            labelMessage.Location = new System.Drawing.Point(150, 492);
            labelMessage.Name = "labelMessage";
            labelMessage.Size = new System.Drawing.Size(458, 20);
            labelMessage.TabIndex = 7;
            // 
            // buttonHelp
            // 
            buttonHelp.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
            buttonHelp.Location = new System.Drawing.Point(12, 526);
            buttonHelp.Name = "buttonHelp";
            buttonHelp.Size = new System.Drawing.Size(90, 30);
            buttonHelp.TabIndex = 8;
            buttonHelp.Text = "&Help";
            buttonHelp.UseVisualStyleBackColor = true;
            // 
            // buttonOK
            // 
            buttonOK.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
            buttonOK.Location = new System.Drawing.Point(422, 526);
            buttonOK.Name = "buttonOK";
            buttonOK.Size = new System.Drawing.Size(90, 30);
            buttonOK.TabIndex = 9;
            buttonOK.Text = "OK";
            buttonOK.UseVisualStyleBackColor = true;
            // 
            // buttonCancel
            // 
            buttonCancel.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
            buttonCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            buttonCancel.Location = new System.Drawing.Point(518, 526);
            buttonCancel.Name = "buttonCancel";
            buttonCancel.Size = new System.Drawing.Size(90, 30);
            buttonCancel.TabIndex = 10;
            buttonCancel.Text = "Cancel";
            buttonCancel.UseVisualStyleBackColor = true;
            // 
            // ExpansionFormsDialog
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            CancelButton = buttonCancel;
            ClientSize = new System.Drawing.Size(620, 568);
            Controls.Add(labelEntry);
            Controls.Add(labelIntro);
            Controls.Add(labelHeadEnding);
            Controls.Add(labelHeadSuffix);
            Controls.Add(labelHeadResult);
            Controls.Add(panelRows);
            Controls.Add(buttonAddCustom);
            Controls.Add(labelMessage);
            Controls.Add(buttonHelp);
            Controls.Add(buttonOK);
            Controls.Add(buttonCancel);
            Font = new System.Drawing.Font("Segoe UI", 9.75F);
            MaximizeBox = false;
            MinimizeBox = false;
            MinimumSize = new System.Drawing.Size(560, 400);
            Name = "ExpansionFormsDialog";
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = "Other word forms";
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label labelEntry;
        private System.Windows.Forms.Label labelIntro;
        private System.Windows.Forms.Label labelHeadEnding;
        private System.Windows.Forms.Label labelHeadSuffix;
        private System.Windows.Forms.Label labelHeadResult;
        private System.Windows.Forms.Panel panelRows;
        private System.Windows.Forms.Button buttonAddCustom;
        private System.Windows.Forms.Label labelMessage;
        private System.Windows.Forms.Button buttonHelp;
        private System.Windows.Forms.Button buttonOK;
        private System.Windows.Forms.Button buttonCancel;
        private System.Windows.Forms.ToolTip toolTip;
    }
}
