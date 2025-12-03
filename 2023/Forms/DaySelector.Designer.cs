namespace AOC2023.Forms
{
    partial class DaySelector
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            DayListBox = new ListBox();
            RunButton = new Button();
            OutputTextBox = new RichTextBox();
            StopButton = new Button();
            ToolTip = new ToolTip(components);
            ShowVersionsCheck = new CheckBox();
            SuspendLayout();
            // 
            // DayListBox
            // 
            DayListBox.FormattingEnabled = true;
            DayListBox.Location = new Point(8, 8);
            DayListBox.Name = "DayListBox";
            DayListBox.Size = new Size(185, 364);
            DayListBox.TabIndex = 0;
            DayListBox.DoubleClick += DayListBox_DoubleClick;
            DayListBox.KeyDown += DayListBox_KeyDown;
            // 
            // RunButton
            // 
            RunButton.Font = new Font("Segoe UI", 9F);
            RunButton.Location = new Point(8, 400);
            RunButton.Name = "RunButton";
            RunButton.Size = new Size(149, 29);
            RunButton.TabIndex = 1;
            RunButton.Text = "Run";
            RunButton.UseVisualStyleBackColor = true;
            RunButton.Click += RunButton_Click;
            // 
            // OutputTextBox
            // 
            OutputTextBox.BackColor = Color.Black;
            OutputTextBox.Font = new Font("Lucida Console", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            OutputTextBox.ForeColor = Color.White;
            OutputTextBox.Location = new Point(199, 8);
            OutputTextBox.Name = "OutputTextBox";
            OutputTextBox.ReadOnly = true;
            OutputTextBox.Size = new Size(593, 424);
            OutputTextBox.TabIndex = 2;
            OutputTextBox.Text = "";
            // 
            // StopButton
            // 
            StopButton.Enabled = false;
            StopButton.ForeColor = Color.Red;
            StopButton.Location = new Point(163, 400);
            StopButton.Name = "StopButton";
            StopButton.Size = new Size(28, 29);
            StopButton.TabIndex = 3;
            StopButton.Text = "■";
            StopButton.UseVisualStyleBackColor = true;
            StopButton.Click += StopButton_Click;
            // 
            // ShowVersionsCheck
            // 
            ShowVersionsCheck.AutoSize = true;
            ShowVersionsCheck.Location = new Point(152, 376);
            ShowVersionsCheck.Name = "ShowVersionsCheck";
            ShowVersionsCheck.Size = new Size(40, 24);
            ShowVersionsCheck.TabIndex = 4;
            ShowVersionsCheck.Text = "V";
            ToolTip.SetToolTip(ShowVersionsCheck, "Show old versions");
            ShowVersionsCheck.UseVisualStyleBackColor = true;
            ShowVersionsCheck.CheckedChanged += ShowVersionsCheck_CheckedChanged;
            // 
            // DaySelector
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(801, 439);
            Controls.Add(ShowVersionsCheck);
            Controls.Add(StopButton);
            Controls.Add(OutputTextBox);
            Controls.Add(RunButton);
            Controls.Add(DayListBox);
            Name = "DaySelector";
            Text = "Advent of Code 2023";
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private ListBox DayListBox;
        private Button RunButton;
        private RichTextBox OutputTextBox;
        private Button StopButton;
        private ToolTip ToolTip;
        private CheckBox ShowVersionsCheck;
    }
}
