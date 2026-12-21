namespace ClipX2.UI
{
    partial class CharacterInfoDialog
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
            labelGlyph = new System.Windows.Forms.Label();
            labelPosition = new System.Windows.Forms.Label();
            textPosition = new System.Windows.Forms.TextBox();
            labelUnicode = new System.Windows.Forms.Label();
            textUnicode = new System.Windows.Forms.TextBox();
            labelName = new System.Windows.Forms.Label();
            textName = new System.Windows.Forms.TextBox();
            labelCategory = new System.Windows.Forms.Label();
            textCategory = new System.Windows.Forms.TextBox();
            labelAnsi = new System.Windows.Forms.Label();
            textAnsi = new System.Windows.Forms.TextBox();
            labelUtf8 = new System.Windows.Forms.Label();
            textUtf8 = new System.Windows.Forms.TextBox();
            buttonOK = new System.Windows.Forms.Button();
            SuspendLayout();
            //
            // labelGlyph
            //
            labelGlyph.BackColor = System.Drawing.SystemColors.Window;
            labelGlyph.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            labelGlyph.Font = new System.Drawing.Font("Segoe UI", 36F);
            labelGlyph.Location = new System.Drawing.Point(14, 14);
            labelGlyph.Name = "labelGlyph";
            labelGlyph.Size = new System.Drawing.Size(96, 96);
            labelGlyph.TabIndex = 0;
            labelGlyph.Text = "é";
            labelGlyph.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            labelGlyph.UseMnemonic = false;
            //
            // labelPosition
            //
            labelPosition.AutoSize = true;
            labelPosition.Location = new System.Drawing.Point(124, 16);
            labelPosition.Name = "labelPosition";
            labelPosition.Size = new System.Drawing.Size(57, 17);
            labelPosition.TabIndex = 1;
            labelPosition.Text = "Position:";
            //
            // textPosition
            //
            textPosition.BackColor = System.Drawing.SystemColors.Control;
            textPosition.BorderStyle = System.Windows.Forms.BorderStyle.None;
            textPosition.Location = new System.Drawing.Point(240, 16);
            textPosition.Name = "textPosition";
            textPosition.ReadOnly = true;
            textPosition.Size = new System.Drawing.Size(240, 18);
            textPosition.TabIndex = 2;
            //
            // labelUnicode
            //
            labelUnicode.AutoSize = true;
            labelUnicode.Location = new System.Drawing.Point(124, 42);
            labelUnicode.Name = "labelUnicode";
            labelUnicode.Size = new System.Drawing.Size(57, 17);
            labelUnicode.TabIndex = 3;
            labelUnicode.Text = "Unicode:";
            //
            // textUnicode
            //
            textUnicode.BackColor = System.Drawing.SystemColors.Control;
            textUnicode.BorderStyle = System.Windows.Forms.BorderStyle.None;
            textUnicode.Location = new System.Drawing.Point(240, 42);
            textUnicode.Name = "textUnicode";
            textUnicode.ReadOnly = true;
            textUnicode.Size = new System.Drawing.Size(240, 18);
            textUnicode.TabIndex = 4;
            //
            // labelName
            //
            labelName.AutoSize = true;
            labelName.Location = new System.Drawing.Point(124, 68);
            labelName.Name = "labelName";
            labelName.Size = new System.Drawing.Size(46, 17);
            labelName.TabIndex = 5;
            labelName.Text = "Name:";
            //
            // textName
            //
            textName.BackColor = System.Drawing.SystemColors.Control;
            textName.BorderStyle = System.Windows.Forms.BorderStyle.None;
            textName.Location = new System.Drawing.Point(240, 68);
            textName.Name = "textName";
            textName.ReadOnly = true;
            textName.Size = new System.Drawing.Size(240, 18);
            textName.TabIndex = 6;
            //
            // labelCategory
            //
            labelCategory.AutoSize = true;
            labelCategory.Location = new System.Drawing.Point(124, 94);
            labelCategory.Name = "labelCategory";
            labelCategory.Size = new System.Drawing.Size(65, 17);
            labelCategory.TabIndex = 7;
            labelCategory.Text = "Category:";
            //
            // textCategory
            //
            textCategory.BackColor = System.Drawing.SystemColors.Control;
            textCategory.BorderStyle = System.Windows.Forms.BorderStyle.None;
            textCategory.Location = new System.Drawing.Point(240, 94);
            textCategory.Name = "textCategory";
            textCategory.ReadOnly = true;
            textCategory.Size = new System.Drawing.Size(240, 18);
            textCategory.TabIndex = 8;
            //
            // labelAnsi
            //
            labelAnsi.AutoSize = true;
            labelAnsi.Location = new System.Drawing.Point(124, 120);
            labelAnsi.Name = "labelAnsi";
            labelAnsi.Size = new System.Drawing.Size(40, 17);
            labelAnsi.TabIndex = 9;
            labelAnsi.Text = "ANSI:";
            //
            // textAnsi
            //
            textAnsi.BackColor = System.Drawing.SystemColors.Control;
            textAnsi.BorderStyle = System.Windows.Forms.BorderStyle.None;
            textAnsi.Location = new System.Drawing.Point(240, 120);
            textAnsi.Name = "textAnsi";
            textAnsi.ReadOnly = true;
            textAnsi.Size = new System.Drawing.Size(240, 18);
            textAnsi.TabIndex = 10;
            //
            // labelUtf8
            //
            labelUtf8.AutoSize = true;
            labelUtf8.Location = new System.Drawing.Point(124, 146);
            labelUtf8.Name = "labelUtf8";
            labelUtf8.Size = new System.Drawing.Size(48, 17);
            labelUtf8.TabIndex = 11;
            labelUtf8.Text = "UTF-8:";
            //
            // textUtf8
            //
            textUtf8.BackColor = System.Drawing.SystemColors.Control;
            textUtf8.BorderStyle = System.Windows.Forms.BorderStyle.None;
            textUtf8.Location = new System.Drawing.Point(240, 146);
            textUtf8.Name = "textUtf8";
            textUtf8.ReadOnly = true;
            textUtf8.Size = new System.Drawing.Size(240, 18);
            textUtf8.TabIndex = 12;
            //
            // buttonOK
            //
            buttonOK.DialogResult = System.Windows.Forms.DialogResult.OK;
            buttonOK.Location = new System.Drawing.Point(390, 180);
            buttonOK.Name = "buttonOK";
            buttonOK.Size = new System.Drawing.Size(90, 30);
            buttonOK.TabIndex = 13;
            buttonOK.Text = "OK";
            buttonOK.UseVisualStyleBackColor = true;
            //
            // CharacterInfoDialog
            //
            AcceptButton = buttonOK;
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            CancelButton = buttonOK;
            ClientSize = new System.Drawing.Size(494, 224);
            Controls.Add(labelGlyph);
            Controls.Add(labelPosition);
            Controls.Add(textPosition);
            Controls.Add(labelUnicode);
            Controls.Add(textUnicode);
            Controls.Add(labelName);
            Controls.Add(textName);
            Controls.Add(labelCategory);
            Controls.Add(textCategory);
            Controls.Add(labelAnsi);
            Controls.Add(textAnsi);
            Controls.Add(labelUtf8);
            Controls.Add(textUtf8);
            Controls.Add(buttonOK);
            Font = new System.Drawing.Font("Segoe UI", 9.75F);
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "CharacterInfoDialog";
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = "Character information";
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label labelGlyph;
        private System.Windows.Forms.Label labelPosition;
        private System.Windows.Forms.TextBox textPosition;
        private System.Windows.Forms.Label labelUnicode;
        private System.Windows.Forms.TextBox textUnicode;
        private System.Windows.Forms.Label labelName;
        private System.Windows.Forms.TextBox textName;
        private System.Windows.Forms.Label labelCategory;
        private System.Windows.Forms.TextBox textCategory;
        private System.Windows.Forms.Label labelAnsi;
        private System.Windows.Forms.TextBox textAnsi;
        private System.Windows.Forms.Label labelUtf8;
        private System.Windows.Forms.TextBox textUtf8;
        private System.Windows.Forms.Button buttonOK;
    }
}
