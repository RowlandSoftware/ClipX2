namespace ClipX2.UI.Panels
{
    partial class ThesaurusPanel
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
            tableWord = new System.Windows.Forms.TableLayoutPanel();
            textBoxWord = new System.Windows.Forms.TextBox();
            buttonLookUp = new System.Windows.Forms.Button();
            labelInfo = new System.Windows.Forms.Label();
            listViewSynonyms = new System.Windows.Forms.ListView();
            columnWord = new System.Windows.Forms.ColumnHeader();
            columnRelation = new System.Windows.Forms.ColumnHeader();
            checkBoxBroader = new System.Windows.Forms.CheckBox();
            flowButtons = new System.Windows.Forms.FlowLayoutPanel();
            buttonReplace = new System.Windows.Forms.Button();
            buttonLookUpSelected = new System.Windows.Forms.Button();
            buttonBack = new System.Windows.Forms.Button();
            labelSource = new System.Windows.Forms.Label();
            toolTip = new System.Windows.Forms.ToolTip(components);
            tableLayout.SuspendLayout();
            tableWord.SuspendLayout();
            flowButtons.SuspendLayout();
            SuspendLayout();
            // 
            // tableLayout
            // 
            tableLayout.ColumnCount = 1;
            tableLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            tableLayout.Controls.Add(labelTitle, 0, 0);
            tableLayout.Controls.Add(tableWord, 0, 1);
            tableLayout.Controls.Add(labelInfo, 0, 2);
            tableLayout.Controls.Add(listViewSynonyms, 0, 3);
            tableLayout.Controls.Add(checkBoxBroader, 0, 4);
            tableLayout.Controls.Add(flowButtons, 0, 5);
            tableLayout.Controls.Add(labelSource, 0, 6);
            tableLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            tableLayout.Location = new System.Drawing.Point(0, 0);
            tableLayout.Name = "tableLayout";
            tableLayout.Padding = new System.Windows.Forms.Padding(2);
            tableLayout.RowCount = 7;
            tableLayout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            tableLayout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            tableLayout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            tableLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            tableLayout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            tableLayout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            tableLayout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            tableLayout.Size = new System.Drawing.Size(243, 640);
            tableLayout.TabIndex = 0;
            // 
            // labelTitle
            // 
            labelTitle.AutoSize = true;
            labelTitle.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            labelTitle.Location = new System.Drawing.Point(5, 2);
            labelTitle.Margin = new System.Windows.Forms.Padding(3, 0, 3, 6);
            labelTitle.Name = "labelTitle";
            labelTitle.Size = new System.Drawing.Size(75, 19);
            labelTitle.TabIndex = 0;
            labelTitle.Text = "Thesaurus";
            // 
            // tableWord
            // 
            tableWord.AutoSize = true;
            tableWord.ColumnCount = 2;
            tableWord.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            tableWord.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            tableWord.Controls.Add(textBoxWord, 0, 0);
            tableWord.Controls.Add(buttonLookUp, 1, 0);
            tableWord.Dock = System.Windows.Forms.DockStyle.Fill;
            tableWord.Location = new System.Drawing.Point(2, 27);
            tableWord.Margin = new System.Windows.Forms.Padding(0);
            tableWord.Name = "tableWord";
            tableWord.RowCount = 1;
            tableWord.RowStyles.Add(new System.Windows.Forms.RowStyle());
            tableWord.Size = new System.Drawing.Size(239, 35);
            tableWord.TabIndex = 1;
            // 
            // textBoxWord
            // 
            textBoxWord.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            textBoxWord.Location = new System.Drawing.Point(3, 5);
            textBoxWord.Name = "textBoxWord";
            textBoxWord.Size = new System.Drawing.Size(152, 25);
            textBoxWord.TabIndex = 0;
            toolTip.SetToolTip(textBoxWord, "The word to look up: the one at the cursor, or type another and press Enter");
            // 
            // buttonLookUp
            // 
            buttonLookUp.AutoSize = true;
            buttonLookUp.Location = new System.Drawing.Point(161, 3);
            buttonLookUp.Name = "buttonLookUp";
            buttonLookUp.Size = new System.Drawing.Size(75, 29);
            buttonLookUp.TabIndex = 1;
            buttonLookUp.Text = "&Look up";
            buttonLookUp.UseVisualStyleBackColor = true;
            // 
            // labelInfo
            // 
            labelInfo.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            labelInfo.AutoSize = true;
            labelInfo.Location = new System.Drawing.Point(5, 66);
            labelInfo.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            labelInfo.MaximumSize = new System.Drawing.Size(235, 0);
            labelInfo.Name = "labelInfo";
            labelInfo.Size = new System.Drawing.Size(233, 19);
            labelInfo.TabIndex = 2;
            // 
            // listViewSynonyms
            // 
            listViewSynonyms.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] { columnWord, columnRelation });
            listViewSynonyms.Dock = System.Windows.Forms.DockStyle.Fill;
            listViewSynonyms.FullRowSelect = true;
            listViewSynonyms.HeaderStyle = System.Windows.Forms.ColumnHeaderStyle.None;
            listViewSynonyms.Location = new System.Drawing.Point(5, 92);
            listViewSynonyms.MultiSelect = false;
            listViewSynonyms.Name = "listViewSynonyms";
            listViewSynonyms.ShowItemToolTips = true;
            listViewSynonyms.Size = new System.Drawing.Size(233, 400);
            listViewSynonyms.TabIndex = 3;
            listViewSynonyms.UseCompatibleStateImageBehavior = false;
            listViewSynonyms.View = System.Windows.Forms.View.Details;
            // 
            // columnWord
            // 
            columnWord.Text = "";
            columnWord.Width = 160;
            // 
            // columnRelation
            // 
            columnRelation.Text = "";
            // 
            // checkBoxBroader
            // 
            checkBoxBroader.AutoSize = true;
            checkBoxBroader.Location = new System.Drawing.Point(5, 499);
            checkBoxBroader.Margin = new System.Windows.Forms.Padding(3, 4, 3, 2);
            checkBoxBroader.Name = "checkBoxBroader";
            checkBoxBroader.Size = new System.Drawing.Size(197, 23);
            checkBoxBroader.TabIndex = 4;
            checkBoxBroader.Text = "Show &broader and opposite";
            toolTip.SetToolTip(checkBoxBroader, "Also list broader words (fasten for tie) and opposites (untie), which aren't synonyms");
            checkBoxBroader.UseVisualStyleBackColor = true;
            // 
            // flowButtons
            // 
            flowButtons.AutoSize = true;
            flowButtons.Controls.Add(buttonReplace);
            flowButtons.Controls.Add(buttonLookUpSelected);
            flowButtons.Controls.Add(buttonBack);
            flowButtons.Dock = System.Windows.Forms.DockStyle.Fill;
            flowButtons.Location = new System.Drawing.Point(2, 526);
            flowButtons.Margin = new System.Windows.Forms.Padding(0, 2, 0, 0);
            flowButtons.Name = "flowButtons";
            flowButtons.Size = new System.Drawing.Size(239, 70);
            flowButtons.TabIndex = 5;
            // 
            // buttonReplace
            // 
            buttonReplace.AutoSize = true;
            buttonReplace.Location = new System.Drawing.Point(3, 3);
            buttonReplace.Name = "buttonReplace";
            buttonReplace.Size = new System.Drawing.Size(75, 29);
            buttonReplace.TabIndex = 0;
            buttonReplace.Text = "&Replace";
            toolTip.SetToolTip(buttonReplace, "Put the word chosen in place of the word in the text (double-click a word does the same)");
            buttonReplace.UseVisualStyleBackColor = true;
            // 
            // buttonLookUpSelected
            // 
            buttonLookUpSelected.AutoSize = true;
            buttonLookUpSelected.Location = new System.Drawing.Point(84, 3);
            buttonLookUpSelected.Name = "buttonLookUpSelected";
            buttonLookUpSelected.Size = new System.Drawing.Size(98, 29);
            buttonLookUpSelected.TabIndex = 1;
            buttonLookUpSelected.Text = "Look up &that";
            toolTip.SetToolTip(buttonLookUpSelected, "Look up the word chosen in the list");
            buttonLookUpSelected.UseVisualStyleBackColor = true;
            // 
            // buttonBack
            // 
            buttonBack.AutoSize = true;
            buttonBack.Location = new System.Drawing.Point(3, 38);
            buttonBack.Name = "buttonBack";
            buttonBack.Size = new System.Drawing.Size(75, 29);
            buttonBack.TabIndex = 2;
            buttonBack.Text = "< B&ack";
            toolTip.SetToolTip(buttonBack, "The word looked up before");
            buttonBack.UseVisualStyleBackColor = true;
            // 
            // labelSource
            // 
            labelSource.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            labelSource.AutoSize = true;
            labelSource.ForeColor = System.Drawing.SystemColors.GrayText;
            labelSource.Location = new System.Drawing.Point(5, 600);
            labelSource.Margin = new System.Windows.Forms.Padding(3, 4, 3, 0);
            labelSource.Name = "labelSource";
            labelSource.Size = new System.Drawing.Size(233, 38);
            labelSource.TabIndex = 6;
            labelSource.Text = "WordNet 2.1 © 2005 by Princeton University.  All rights reserved.  ";
            labelSource.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // ThesaurusPanel
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            Controls.Add(tableLayout);
            Name = "ThesaurusPanel";
            Size = new System.Drawing.Size(243, 640);
            Controls.SetChildIndex(tableLayout, 0);
            tableLayout.ResumeLayout(false);
            tableLayout.PerformLayout();
            tableWord.ResumeLayout(false);
            tableWord.PerformLayout();
            flowButtons.ResumeLayout(false);
            flowButtons.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tableLayout;
        private System.Windows.Forms.Label labelTitle;
        private System.Windows.Forms.TableLayoutPanel tableWord;
        private System.Windows.Forms.TextBox textBoxWord;
        private System.Windows.Forms.Button buttonLookUp;
        private System.Windows.Forms.Label labelInfo;
        private System.Windows.Forms.ListView listViewSynonyms;
        private System.Windows.Forms.ColumnHeader columnWord;
        private System.Windows.Forms.ColumnHeader columnRelation;
        private System.Windows.Forms.CheckBox checkBoxBroader;
        private System.Windows.Forms.FlowLayoutPanel flowButtons;
        private System.Windows.Forms.Button buttonReplace;
        private System.Windows.Forms.Button buttonLookUpSelected;
        private System.Windows.Forms.Button buttonBack;
        private System.Windows.Forms.Label labelSource;
        private System.Windows.Forms.ToolTip toolTip;
    }
}
