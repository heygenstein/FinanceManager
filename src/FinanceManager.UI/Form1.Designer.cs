namespace FinanceManager.UI;

partial class Form1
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
        lblAmount = new Label();
        numAmount = new NumericUpDown();
        lblType = new Label();
        cmbType = new ComboBox();
        lblCategory = new Label();
        cmbCategory = new ComboBox();
        lblDate = new Label();
        dtpDate = new DateTimePicker();
        lblDescription = new Label();
        txtDescription = new TextBox();
        btnSave = new Button();
        dgvTransactions = new DataGridView();
        ((System.ComponentModel.ISupportInitialize)numAmount).BeginInit();
        ((System.ComponentModel.ISupportInitialize)dgvTransactions).BeginInit();
        SuspendLayout();
        //
        // lblAmount
        //
        lblAmount.AutoSize = true;
        lblAmount.Location = new Point(20, 23);
        lblAmount.Name = "lblAmount";
        lblAmount.Text = "Tutar:";
        //
        // numAmount
        //
        numAmount.DecimalPlaces = 2;
        numAmount.Location = new Point(110, 20);
        numAmount.Maximum = new decimal(new int[] { 10000000, 0, 0, 0 });
        numAmount.Name = "numAmount";
        numAmount.Size = new Size(200, 27);
        numAmount.TabIndex = 0;
        numAmount.ThousandsSeparator = true;
        //
        // lblType
        //
        lblType.AutoSize = true;
        lblType.Location = new Point(20, 58);
        lblType.Name = "lblType";
        lblType.Text = "Tür:";
        //
        // cmbType
        //
        cmbType.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbType.Location = new Point(110, 55);
        cmbType.Name = "cmbType";
        cmbType.Size = new Size(200, 28);
        cmbType.TabIndex = 1;
        cmbType.SelectedIndexChanged += cmbType_SelectedIndexChanged;
        //
        // lblCategory
        //
        lblCategory.AutoSize = true;
        lblCategory.Location = new Point(20, 93);
        lblCategory.Name = "lblCategory";
        lblCategory.Text = "Kategori:";
        //
        // cmbCategory
        //
        cmbCategory.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbCategory.Location = new Point(110, 90);
        cmbCategory.Name = "cmbCategory";
        cmbCategory.Size = new Size(200, 28);
        cmbCategory.TabIndex = 2;
        //
        // lblDate
        //
        lblDate.AutoSize = true;
        lblDate.Location = new Point(20, 128);
        lblDate.Name = "lblDate";
        lblDate.Text = "Tarih:";
        //
        // dtpDate
        //
        dtpDate.Format = DateTimePickerFormat.Short;
        dtpDate.Location = new Point(110, 125);
        dtpDate.Name = "dtpDate";
        dtpDate.Size = new Size(200, 27);
        dtpDate.TabIndex = 3;
        //
        // lblDescription
        //
        lblDescription.AutoSize = true;
        lblDescription.Location = new Point(20, 163);
        lblDescription.Name = "lblDescription";
        lblDescription.Text = "Açıklama:";
        //
        // txtDescription
        //
        txtDescription.Location = new Point(110, 160);
        txtDescription.Name = "txtDescription";
        txtDescription.Size = new Size(400, 27);
        txtDescription.TabIndex = 4;
        //
        // btnSave
        //
        btnSave.Location = new Point(110, 200);
        btnSave.Name = "btnSave";
        btnSave.Size = new Size(120, 35);
        btnSave.TabIndex = 5;
        btnSave.Text = "Kaydet";
        btnSave.UseVisualStyleBackColor = true;
        btnSave.Click += btnSave_Click;
        //
        // dgvTransactions
        //
        dgvTransactions.AllowUserToAddRows = false;
        dgvTransactions.AllowUserToDeleteRows = false;
        dgvTransactions.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        dgvTransactions.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvTransactions.Location = new Point(20, 255);
        dgvTransactions.Name = "dgvTransactions";
        dgvTransactions.ReadOnly = true;
        dgvTransactions.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvTransactions.Size = new Size(760, 260);
        dgvTransactions.TabIndex = 6;
        //
        // Form1
        //
        AutoScaleDimensions = new SizeF(8F, 20F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(800, 535);
        Controls.Add(lblAmount);
        Controls.Add(numAmount);
        Controls.Add(lblType);
        Controls.Add(cmbType);
        Controls.Add(lblCategory);
        Controls.Add(cmbCategory);
        Controls.Add(lblDate);
        Controls.Add(dtpDate);
        Controls.Add(lblDescription);
        Controls.Add(txtDescription);
        Controls.Add(btnSave);
        Controls.Add(dgvTransactions);
        Name = "Form1";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "FinanceManager - Gelir / Gider";
        Load += Form1_Load;
        ((System.ComponentModel.ISupportInitialize)numAmount).EndInit();
        ((System.ComponentModel.ISupportInitialize)dgvTransactions).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblAmount;
    private NumericUpDown numAmount;
    private Label lblType;
    private ComboBox cmbType;
    private Label lblCategory;
    private ComboBox cmbCategory;
    private Label lblDate;
    private DateTimePicker dtpDate;
    private Label lblDescription;
    private TextBox txtDescription;
    private Button btnSave;
    private DataGridView dgvTransactions;
}
