namespace NNNES.Emulator.Forms
{
    partial class MemoryReader
    {
        /// <summary> 
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary> 
        /// Clean up any resources being used.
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

        #region Component Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            tableLayoutPanel1 = new TableLayoutPanel();
            tbAddress = new TextBox();
            lblValue = new Label();
            tableLayoutPanel1.SuspendLayout();
            SuspendLayout();
            // 
            // tableLayoutPanel1
            // 
            tableLayoutPanel1.ColumnCount = 1;
            tableLayoutPanel1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tableLayoutPanel1.Controls.Add(tbAddress, 0, 0);
            tableLayoutPanel1.Controls.Add(lblValue, 0, 1);
            tableLayoutPanel1.Dock = DockStyle.Fill;
            tableLayoutPanel1.Location = new Point(0, 0);
            tableLayoutPanel1.Name = "tableLayoutPanel1";
            tableLayoutPanel1.RowCount = 2;
            tableLayoutPanel1.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            tableLayoutPanel1.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            tableLayoutPanel1.Size = new Size(232, 56);
            tableLayoutPanel1.TabIndex = 0;
            // 
            // tbAddress
            // 
            tbAddress.Dock = DockStyle.Fill;
            tbAddress.Location = new Point(3, 3);
            tbAddress.Name = "tbAddress";
            tbAddress.Size = new Size(226, 23);
            tbAddress.TabIndex = 0;
            tbAddress.TextChanged += tbAddress_TextChanged;
            // 
            // lblValue
            // 
            lblValue.AutoSize = true;
            lblValue.Dock = DockStyle.Fill;
            lblValue.Location = new Point(3, 28);
            lblValue.Name = "lblValue";
            lblValue.Size = new Size(226, 28);
            lblValue.TabIndex = 1;
            lblValue.Text = "-";
            // 
            // MemoryReader
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            Controls.Add(tableLayoutPanel1);
            Name = "MemoryReader";
            Size = new Size(232, 56);
            tableLayoutPanel1.ResumeLayout(false);
            tableLayoutPanel1.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private TableLayoutPanel tableLayoutPanel1;
        private TextBox tbAddress;
        private Label lblValue;
    }
}
