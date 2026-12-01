namespace ClipX2.UI.Panels
{
    partial class StylePanel
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        #region Component Designer generated code

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            tableLayout = new System.Windows.Forms.TableLayoutPanel();
            labelTitle = new System.Windows.Forms.Label();
            labelScope = new System.Windows.Forms.Label();
            checkBoxFiction = new System.Windows.Forms.CheckBox();
            panelPages = new System.Windows.Forms.Panel();
            tableOverview = new System.Windows.Forms.TableLayoutPanel();
            listViewFigures = new System.Windows.Forms.ListView();
            columnName = new System.Windows.Forms.ColumnHeader();
            columnValue = new System.Windows.Forms.ColumnHeader();
            labelAdvice = new System.Windows.Forms.Label();
            buttonContinue = new System.Windows.Forms.Button();
            tableChecks = new System.Windows.Forms.TableLayoutPanel();
            buttonOverview = new System.Windows.Forms.Button();
            labelChecks = new System.Windows.Forms.Label();
            checkedListChecks = new System.Windows.Forms.CheckedListBox();
            flowStep = new System.Windows.Forms.FlowLayoutPanel();
            buttonPrevious = new System.Windows.Forms.Button();
            buttonNext = new System.Windows.Forms.Button();
            buttonRecheck = new System.Windows.Forms.Button();
            labelKind = new System.Windows.Forms.Label();
            labelMessage = new System.Windows.Forms.Label();
            flowFix = new System.Windows.Forms.FlowLayoutPanel();
            buttonReplace = new System.Windows.Forms.Button();
            buttonIgnore = new System.Windows.Forms.Button();
            toolTip = new System.Windows.Forms.ToolTip(components);
            tableLayout.SuspendLayout();
            panelPages.SuspendLayout();
            tableOverview.SuspendLayout();
            tableChecks.SuspendLayout();
            flowStep.SuspendLayout();
            flowFix.SuspendLayout();
            SuspendLayout();
            //
            // tableLayout
            //
            tableLayout.ColumnCount = 1;
            tableLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            tableLayout.Controls.Add(labelTitle, 0, 0);
            tableLayout.Controls.Add(labelScope, 0, 1);
            tableLayout.Controls.Add(checkBoxFiction, 0, 2);
            tableLayout.Controls.Add(panelPages, 0, 3);
            tableLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            tableLayout.Location = new System.Drawing.Point(0, 0);
            tableLayout.Name = "tableLayout";
            tableLayout.Padding = new System.Windows.Forms.Padding(2);
            tableLayout.RowCount = 4;
            tableLayout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            tableLayout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            tableLayout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            tableLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            tableLayout.Size = new System.Drawing.Size(243, 640);
            tableLayout.TabIndex = 0;
            //
            // labelTitle
            //
            labelTitle.AutoSize = true;
            labelTitle.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            labelTitle.Margin = new System.Windows.Forms.Padding(3, 0, 3, 6);
            labelTitle.Name = "labelTitle";
            labelTitle.TabIndex = 0;
            labelTitle.Text = "Style Advice";
            //
            // labelScope
            //
            labelScope.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            labelScope.AutoSize = true;
            labelScope.Name = "labelScope";
            labelScope.TabIndex = 1;
            labelScope.Text = "Whole text";
            //
            // checkBoxFiction
            //
            checkBoxFiction.AutoSize = true;
            checkBoxFiction.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            checkBoxFiction.Name = "checkBoxFiction";
            checkBoxFiction.TabIndex = 2;
            checkBoxFiction.Text = "&Fiction";
            toolTip.SetToolTip(checkBoxFiction, "Fiction: speech in quotes is the characters' own voice and isn't checked as prose; dialogue tags and telling words are checked");
            checkBoxFiction.UseVisualStyleBackColor = true;
            //
            // panelPages: the overview, then the checks (one shown at a time)
            //
            panelPages.Controls.Add(tableChecks);
            panelPages.Controls.Add(tableOverview);
            panelPages.Dock = System.Windows.Forms.DockStyle.Fill;
            panelPages.Margin = new System.Windows.Forms.Padding(0);
            panelPages.Name = "panelPages";
            panelPages.TabIndex = 3;
            //
            // tableOverview
            //
            tableOverview.ColumnCount = 1;
            tableOverview.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            tableOverview.Controls.Add(listViewFigures, 0, 0);
            tableOverview.Controls.Add(labelAdvice, 0, 1);
            tableOverview.Controls.Add(buttonContinue, 0, 2);
            tableOverview.Dock = System.Windows.Forms.DockStyle.Fill;
            tableOverview.Margin = new System.Windows.Forms.Padding(0);
            tableOverview.Name = "tableOverview";
            tableOverview.RowCount = 3;
            tableOverview.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 40F));
            tableOverview.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 60F));
            tableOverview.RowStyles.Add(new System.Windows.Forms.RowStyle());
            tableOverview.TabIndex = 0;
            //
            // listViewFigures
            //
            listViewFigures.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] { columnName, columnValue });
            listViewFigures.Dock = System.Windows.Forms.DockStyle.Fill;
            listViewFigures.FullRowSelect = true;
            listViewFigures.HeaderStyle = System.Windows.Forms.ColumnHeaderStyle.None;
            listViewFigures.MultiSelect = false;
            listViewFigures.Name = "listViewFigures";
            listViewFigures.ShowItemToolTips = true;
            listViewFigures.TabIndex = 0;
            listViewFigures.UseCompatibleStateImageBehavior = false;
            listViewFigures.View = System.Windows.Forms.View.Details;
            //
            // columnName
            //
            columnName.Text = "";
            columnName.Width = 150;
            //
            // columnValue
            //
            columnValue.Text = "";
            columnValue.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            columnValue.Width = 70;
            //
            // labelAdvice: what the figures and counts say, in words
            //
            labelAdvice.Dock = System.Windows.Forms.DockStyle.Fill;
            labelAdvice.Margin = new System.Windows.Forms.Padding(3, 8, 3, 4);
            labelAdvice.Name = "labelAdvice";
            labelAdvice.TabIndex = 1;
            //
            // buttonContinue
            //
            buttonContinue.AutoSize = true;
            buttonContinue.Name = "buttonContinue";
            buttonContinue.TabIndex = 2;
            buttonContinue.Text = "&Continue >";
            toolTip.SetToolTip(buttonContinue, "Choose the checks, and go through the findings one by one");
            buttonContinue.UseVisualStyleBackColor = true;
            //
            // tableChecks
            //
            tableChecks.ColumnCount = 1;
            tableChecks.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            tableChecks.Controls.Add(buttonOverview, 0, 0);
            tableChecks.Controls.Add(labelChecks, 0, 1);
            tableChecks.Controls.Add(checkedListChecks, 0, 2);
            tableChecks.Controls.Add(flowStep, 0, 3);
            tableChecks.Controls.Add(labelKind, 0, 4);
            tableChecks.Controls.Add(labelMessage, 0, 5);
            tableChecks.Controls.Add(flowFix, 0, 6);
            tableChecks.Dock = System.Windows.Forms.DockStyle.Fill;
            tableChecks.Margin = new System.Windows.Forms.Padding(0);
            tableChecks.Name = "tableChecks";
            tableChecks.RowCount = 7;
            tableChecks.RowStyles.Add(new System.Windows.Forms.RowStyle());
            tableChecks.RowStyles.Add(new System.Windows.Forms.RowStyle());
            tableChecks.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            tableChecks.RowStyles.Add(new System.Windows.Forms.RowStyle());
            tableChecks.RowStyles.Add(new System.Windows.Forms.RowStyle());
            tableChecks.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 96F));
            tableChecks.RowStyles.Add(new System.Windows.Forms.RowStyle());
            tableChecks.TabIndex = 1;
            tableChecks.Visible = false;
            //
            // buttonOverview
            //
            buttonOverview.AutoSize = true;
            buttonOverview.Name = "buttonOverview";
            buttonOverview.TabIndex = 0;
            buttonOverview.Text = "< &Overview";
            toolTip.SetToolTip(buttonOverview, "Back to the overall figures");
            buttonOverview.UseVisualStyleBackColor = true;
            //
            // labelChecks
            //
            labelChecks.AutoSize = true;
            labelChecks.Margin = new System.Windows.Forms.Padding(3, 6, 3, 2);
            labelChecks.Name = "labelChecks";
            labelChecks.TabIndex = 1;
            labelChecks.Text = "Chec&k for (click one to highlight it):";
            //
            // checkedListChecks
            //
            checkedListChecks.CheckOnClick = true;
            checkedListChecks.Dock = System.Windows.Forms.DockStyle.Fill;
            checkedListChecks.IntegralHeight = false;
            checkedListChecks.Name = "checkedListChecks";
            checkedListChecks.TabIndex = 2;
            //
            // flowStep
            //
            flowStep.AutoSize = true;
            flowStep.Controls.Add(buttonPrevious);
            flowStep.Controls.Add(buttonNext);
            flowStep.Controls.Add(buttonRecheck);
            flowStep.Dock = System.Windows.Forms.DockStyle.Fill;
            flowStep.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
            flowStep.Name = "flowStep";
            flowStep.TabIndex = 3;
            //
            // buttonPrevious
            //
            buttonPrevious.AutoSize = true;
            buttonPrevious.Name = "buttonPrevious";
            buttonPrevious.TabIndex = 0;
            buttonPrevious.Text = "< &Previous";
            toolTip.SetToolTip(buttonPrevious, "The finding before");
            buttonPrevious.UseVisualStyleBackColor = true;
            //
            // buttonNext
            //
            buttonNext.AutoSize = true;
            buttonNext.Name = "buttonNext";
            buttonNext.TabIndex = 1;
            buttonNext.Text = "&Next >";
            toolTip.SetToolTip(buttonNext, "The next finding of the checks ticked");
            buttonNext.UseVisualStyleBackColor = true;
            //
            // buttonRecheck
            //
            buttonRecheck.AutoSize = true;
            buttonRecheck.Name = "buttonRecheck";
            buttonRecheck.TabIndex = 2;
            buttonRecheck.Text = "Check &again";
            toolTip.SetToolTip(buttonRecheck, "Check again: the selection if there is one, else the whole text");
            buttonRecheck.UseVisualStyleBackColor = true;
            //
            // labelKind
            //
            labelKind.AutoSize = true;
            labelKind.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            labelKind.Margin = new System.Windows.Forms.Padding(3, 8, 3, 2);
            labelKind.Name = "labelKind";
            labelKind.TabIndex = 4;
            //
            // labelMessage
            //
            labelMessage.Dock = System.Windows.Forms.DockStyle.Fill;
            labelMessage.Name = "labelMessage";
            labelMessage.TabIndex = 5;
            //
            // flowFix
            //
            flowFix.AutoSize = true;
            flowFix.Controls.Add(buttonReplace);
            flowFix.Controls.Add(buttonIgnore);
            flowFix.Dock = System.Windows.Forms.DockStyle.Fill;
            flowFix.Margin = new System.Windows.Forms.Padding(0);
            flowFix.Name = "flowFix";
            flowFix.TabIndex = 6;
            //
            // buttonReplace
            //
            buttonReplace.AutoSize = true;
            buttonReplace.Name = "buttonReplace";
            buttonReplace.TabIndex = 0;
            buttonReplace.Text = "C&hange";
            buttonReplace.UseVisualStyleBackColor = true;
            buttonReplace.Visible = false;
            //
            // buttonIgnore
            //
            buttonIgnore.AutoSize = true;
            buttonIgnore.Name = "buttonIgnore";
            buttonIgnore.TabIndex = 1;
            buttonIgnore.Text = "&Ignore";
            toolTip.SetToolTip(buttonIgnore, "Don't point this out again (the same words, for this check) while ClipX is open");
            buttonIgnore.UseVisualStyleBackColor = true;
            //
            // StylePanel
            //
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            Controls.Add(tableLayout);
            Name = "StylePanel";
            Size = new System.Drawing.Size(243, 640);
            tableLayout.ResumeLayout(false);
            tableLayout.PerformLayout();
            panelPages.ResumeLayout(false);
            tableOverview.ResumeLayout(false);
            tableOverview.PerformLayout();
            tableChecks.ResumeLayout(false);
            tableChecks.PerformLayout();
            flowStep.ResumeLayout(false);
            flowStep.PerformLayout();
            flowFix.ResumeLayout(false);
            flowFix.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tableLayout;
        private System.Windows.Forms.Label labelTitle;
        private System.Windows.Forms.Label labelScope;
        private System.Windows.Forms.CheckBox checkBoxFiction;
        private System.Windows.Forms.Panel panelPages;
        private System.Windows.Forms.TableLayoutPanel tableOverview;
        private System.Windows.Forms.ListView listViewFigures;
        private System.Windows.Forms.ColumnHeader columnName;
        private System.Windows.Forms.ColumnHeader columnValue;
        private System.Windows.Forms.Label labelAdvice;
        private System.Windows.Forms.Button buttonContinue;
        private System.Windows.Forms.TableLayoutPanel tableChecks;
        private System.Windows.Forms.Button buttonOverview;
        private System.Windows.Forms.Label labelChecks;
        private System.Windows.Forms.CheckedListBox checkedListChecks;
        private System.Windows.Forms.FlowLayoutPanel flowStep;
        private System.Windows.Forms.Button buttonPrevious;
        private System.Windows.Forms.Button buttonNext;
        private System.Windows.Forms.Button buttonRecheck;
        private System.Windows.Forms.Label labelKind;
        private System.Windows.Forms.Label labelMessage;
        private System.Windows.Forms.FlowLayoutPanel flowFix;
        private System.Windows.Forms.Button buttonReplace;
        private System.Windows.Forms.Button buttonIgnore;
        private System.Windows.Forms.ToolTip toolTip;
    }
}
