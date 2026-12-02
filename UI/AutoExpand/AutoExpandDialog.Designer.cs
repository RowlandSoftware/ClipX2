namespace ClipX2.UI
{
    partial class AutoExpandDialog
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
            System.Windows.Forms.DataGridViewCellStyle headerStyle = new System.Windows.Forms.DataGridViewCellStyle();
            labelSet = new System.Windows.Forms.Label();
            comboSet = new System.Windows.Forms.ComboBox();
            buttonNewSet = new System.Windows.Forms.Button();
            buttonRename = new System.Windows.Forms.Button();
            buttonDelete = new System.Windows.Forms.Button();
            checkBoxSmart = new System.Windows.Forms.CheckBox();
            labelTip = new System.Windows.Forms.Label();
            buttonDateTime = new System.Windows.Forms.Button();
            grid = new System.Windows.Forms.DataGridView();
            colEnabled = new System.Windows.Forms.DataGridViewCheckBoxColumn();
            colAbbreviation = new System.Windows.Forms.DataGridViewTextBoxColumn();
            colReplacement = new System.Windows.Forms.DataGridViewTextBoxColumn();
            colEdit = new System.Windows.Forms.DataGridViewButtonColumn();
            colSmart = new System.Windows.Forms.DataGridViewCheckBoxColumn();
            colForms = new System.Windows.Forms.DataGridViewButtonColumn();
            colDelete = new System.Windows.Forms.DataGridViewImageColumn();
            labelMessage = new System.Windows.Forms.Label();
            buttonHelp = new System.Windows.Forms.Button();
            buttonRunNow = new System.Windows.Forms.Button();
            buttonOK = new System.Windows.Forms.Button();
            buttonCancel = new System.Windows.Forms.Button();
            toolTip = new System.Windows.Forms.ToolTip(components);
            ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
            SuspendLayout();
            //
            // labelSet
            //
            labelSet.AutoSize = true;
            labelSet.Location = new System.Drawing.Point(12, 16);
            labelSet.Name = "labelSet";
            labelSet.Size = new System.Drawing.Size(29, 17);
            labelSet.TabIndex = 0;
            labelSet.Text = "&Set:";
            //
            // comboSet
            //
            comboSet.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            comboSet.Location = new System.Drawing.Point(52, 12);
            comboSet.Name = "comboSet";
            comboSet.Size = new System.Drawing.Size(300, 25);
            comboSet.TabIndex = 1;
            toolTip.SetToolTip(comboSet, "The set to edit, and to run with Run now. The always-on set runs every time, with any other.");
            //
            // buttonNewSet
            //
            buttonNewSet.Location = new System.Drawing.Point(364, 10);
            buttonNewSet.Name = "buttonNewSet";
            buttonNewSet.Size = new System.Drawing.Size(100, 29);
            buttonNewSet.TabIndex = 2;
            buttonNewSet.Text = "+ &New set";
            toolTip.SetToolTip(buttonNewSet, "Start a new named set (for a meeting, a project…)");
            buttonNewSet.UseVisualStyleBackColor = true;
            //
            // buttonRename
            //
            buttonRename.Location = new System.Drawing.Point(470, 10);
            buttonRename.Name = "buttonRename";
            buttonRename.Size = new System.Drawing.Size(90, 29);
            buttonRename.TabIndex = 3;
            buttonRename.Text = "Ren&ame…";
            buttonRename.UseVisualStyleBackColor = true;
            //
            // buttonDelete
            //
            buttonDelete.Location = new System.Drawing.Point(566, 10);
            buttonDelete.Name = "buttonDelete";
            buttonDelete.Size = new System.Drawing.Size(90, 29);
            buttonDelete.TabIndex = 4;
            buttonDelete.Text = "&Delete set";
            buttonDelete.UseVisualStyleBackColor = true;
            //
            // checkBoxSmart
            //
            checkBoxSmart.AutoCheck = false;
            checkBoxSmart.AutoSize = true;
            checkBoxSmart.ThreeState = true;
            checkBoxSmart.Location = new System.Drawing.Point(15, 50);
            checkBoxSmart.Name = "checkBoxSmart";
            checkBoxSmart.Size = new System.Drawing.Size(134, 21);
            checkBoxSmart.TabIndex = 5;
            checkBoxSmart.Text = "S&mart replace (all)";
            toolTip.SetToolTip(checkBoxSmart, "Tick or untick Smart in every row of this set (shaded when some rows have it and some don't)");
            checkBoxSmart.UseVisualStyleBackColor = true;
            //
            // labelTip
            //
            labelTip.ForeColor = System.Drawing.SystemColors.GrayText;
            labelTip.Location = new System.Drawing.Point(170, 46);
            labelTip.Name = "labelTip";
            labelTip.Size = new System.Drawing.Size(578, 34);
            labelTip.TabIndex = 6;
            labelTip.Text = "Tip: start an abbreviation with / (/ab, /syn) so it never clashes with an ordinary word. Letters and digits only after it; anything else ends it, so /ab's gives Alice Brown's.";
            //
            // buttonDateTime
            //
            buttonDateTime.Location = new System.Drawing.Point(232, 84);
            buttonDateTime.Name = "buttonDateTime";
            buttonDateTime.Size = new System.Drawing.Size(110, 27);
            buttonDateTime.TabIndex = 7;
            buttonDateTime.Text = "Date/&Time ▾";
            toolTip.SetToolTip(buttonDateTime, "Put today's date or the time into the replacement (a placeholder such as {d MMM yyyy}, filled in when it expands)");
            buttonDateTime.UseVisualStyleBackColor = true;
            //
            // grid
            //
            grid.AllowUserToResizeRows = false;
            grid.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            grid.BackgroundColor = System.Drawing.SystemColors.Window;
            headerStyle.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
            headerStyle.BackColor = System.Drawing.SystemColors.Control;
            headerStyle.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold);
            headerStyle.ForeColor = System.Drawing.SystemColors.WindowText;
            headerStyle.WrapMode = System.Windows.Forms.DataGridViewTriState.False;
            grid.ColumnHeadersDefaultCellStyle = headerStyle;
            grid.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            grid.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] { colEnabled, colAbbreviation, colReplacement, colEdit, colSmart, colForms, colDelete });
            grid.EnableHeadersVisualStyles = false;
            grid.Location = new System.Drawing.Point(12, 116);
            grid.MultiSelect = false;
            grid.Name = "grid";
            grid.RowHeadersWidth = 28;
            grid.Size = new System.Drawing.Size(736, 336);
            grid.TabIndex = 8;
            //
            // colEnabled
            //
            colEnabled.HeaderText = "Use";
            colEnabled.Name = "colEnabled";
            colEnabled.ToolTipText = "Untick to keep an abbreviation without expanding it";
            colEnabled.Width = 44;
            //
            // colAbbreviation
            //
            colAbbreviation.HeaderText = "Abbreviation";
            colAbbreviation.MaxInputLength = 40;
            colAbbreviation.Name = "colAbbreviation";
            colAbbreviation.ToolTipText = "Letters and digits, perhaps after / \\ ; # = or ~";
            colAbbreviation.Width = 130;
            //
            // colReplacement
            //
            colReplacement.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            colReplacement.HeaderText = "Replacement";
            colReplacement.Name = "colReplacement";
            colReplacement.ToolTipText = "What it expands to. ⏎ marks a new line: click … to edit several lines.";
            //
            // colEdit
            //
            colEdit.HeaderText = "";
            colEdit.Name = "colEdit";
            colEdit.Text = "…";
            colEdit.ToolTipText = "Edit the replacement in a larger box (several lines)";
            colEdit.UseColumnTextForButtonValue = true;
            colEdit.Width = 34;
            // 
            // colSmart
            // 
            colSmart.HeaderText = "Smart";
            colSmart.Name = "colSmart";
            colSmart.ToolTipText = "Smart replace: follow the case typed (/syn → synergy, /Syn → Synergy, /SYN → SYNERGY) and capitalise at the start of a sentence.\r\nUnticked: expanded exactly as entered (/manu → Manchester United); one starting with / etc. is found in any case, others only as entered.";
            colSmart.Width = 54;
            // 
            // colForms
            //
            colForms.HeaderText = "Forms";
            colForms.Name = "colForms";
            colForms.ToolTipText = "Other forms: /syn + s → synergies, /syn + d → …";
            colForms.Width = 90;
            // 
            // colDelete
            // 
            colDelete.HeaderText = "";
            colDelete.ImageLayout = System.Windows.Forms.DataGridViewImageCellLayout.Normal;
            colDelete.Name = "colDelete";
            colDelete.ToolTipText = "Delete this row";
            colDelete.Width = 30;
            //
            // labelMessage
            //
            labelMessage.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            labelMessage.ForeColor = System.Drawing.Color.Firebrick;
            labelMessage.Location = new System.Drawing.Point(12, 456);
            labelMessage.Name = "labelMessage";
            labelMessage.Size = new System.Drawing.Size(736, 22);
            labelMessage.TabIndex = 9;
            //
            // buttonHelp
            //
            buttonHelp.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
            buttonHelp.Location = new System.Drawing.Point(12, 482);
            buttonHelp.Name = "buttonHelp";
            buttonHelp.Size = new System.Drawing.Size(90, 30);
            buttonHelp.TabIndex = 10;
            buttonHelp.Text = "&Help";
            buttonHelp.UseVisualStyleBackColor = true;
            //
            // buttonRunNow
            //
            buttonRunNow.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
            buttonRunNow.Location = new System.Drawing.Point(452, 482);
            buttonRunNow.Name = "buttonRunNow";
            buttonRunNow.Size = new System.Drawing.Size(100, 30);
            buttonRunNow.TabIndex = 11;
            buttonRunNow.Text = "&Run now";
            toolTip.SetToolTip(buttonRunNow, "Save, close and expand the text in ClipX (the selection, or all) with this set and the always-on set");
            buttonRunNow.UseVisualStyleBackColor = true;
            //
            // buttonOK
            //
            buttonOK.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
            buttonOK.Location = new System.Drawing.Point(562, 482);
            buttonOK.Name = "buttonOK";
            buttonOK.Size = new System.Drawing.Size(90, 30);
            buttonOK.TabIndex = 12;
            buttonOK.Text = "OK";
            buttonOK.UseVisualStyleBackColor = true;
            //
            // buttonCancel
            //
            buttonCancel.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
            buttonCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            buttonCancel.Location = new System.Drawing.Point(658, 482);
            buttonCancel.Name = "buttonCancel";
            buttonCancel.Size = new System.Drawing.Size(90, 30);
            buttonCancel.TabIndex = 13;
            buttonCancel.Text = "Cancel";
            buttonCancel.UseVisualStyleBackColor = true;
            //
            // AutoExpandDialog
            //
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            CancelButton = buttonCancel;
            ClientSize = new System.Drawing.Size(760, 524);
            Controls.Add(labelSet);
            Controls.Add(comboSet);
            Controls.Add(buttonNewSet);
            Controls.Add(buttonRename);
            Controls.Add(buttonDelete);
            Controls.Add(checkBoxSmart);
            Controls.Add(labelTip);
            Controls.Add(buttonDateTime);
            Controls.Add(grid);
            Controls.Add(labelMessage);
            Controls.Add(buttonHelp);
            Controls.Add(buttonRunNow);
            Controls.Add(buttonOK);
            Controls.Add(buttonCancel);
            Font = new System.Drawing.Font("Segoe UI", 9.75F);
            HelpButton = false;
            MinimizeBox = false;
            MinimumSize = new System.Drawing.Size(640, 400);
            Name = "AutoExpandDialog";
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = "Auto-Expand";
            ((System.ComponentModel.ISupportInitialize)grid).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label labelSet;
        private System.Windows.Forms.ComboBox comboSet;
        private System.Windows.Forms.Button buttonNewSet;
        private System.Windows.Forms.Button buttonRename;
        private System.Windows.Forms.Button buttonDelete;
        private System.Windows.Forms.CheckBox checkBoxSmart;
        private System.Windows.Forms.Label labelTip;
        private System.Windows.Forms.Button buttonDateTime;
        private System.Windows.Forms.DataGridView grid;
        private System.Windows.Forms.DataGridViewCheckBoxColumn colEnabled;
        private System.Windows.Forms.DataGridViewTextBoxColumn colAbbreviation;
        private System.Windows.Forms.DataGridViewTextBoxColumn colReplacement;
        private System.Windows.Forms.DataGridViewButtonColumn colEdit;
        private System.Windows.Forms.DataGridViewCheckBoxColumn colSmart;
        private System.Windows.Forms.DataGridViewButtonColumn colForms;
        private System.Windows.Forms.DataGridViewImageColumn colDelete;
        private System.Windows.Forms.Label labelMessage;
        private System.Windows.Forms.Button buttonHelp;
        private System.Windows.Forms.Button buttonRunNow;
        private System.Windows.Forms.Button buttonOK;
        private System.Windows.Forms.Button buttonCancel;
        private System.Windows.Forms.ToolTip toolTip;
    }
}
