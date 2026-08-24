#nullable disable

namespace PS2RDCHTManager;

partial class EsrToolsForm
{
    private System.ComponentModel.IContainer components = null;
    private Label lblIso;
    private TextBox txtIsoPath;
    private Button btnBrowseIso;
    private Label lblStatus;
    private Label lblStatusValue;
    private Label lblTool;
    private Label lblToolValue;
    private CheckBox chkCreateBackup;
    private Button btnPatch;
    private Button btnUnpatch;
    private Label lblWarning;
    private Label lblOperation;
    private Button btnClose;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null)
            components.Dispose();

        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        lblIso = new Label();
        txtIsoPath = new TextBox();
        btnBrowseIso = new Button();
        lblStatus = new Label();
        lblStatusValue = new Label();
        lblTool = new Label();
        lblToolValue = new Label();
        chkCreateBackup = new CheckBox();
        btnPatch = new Button();
        btnUnpatch = new Button();
        lblWarning = new Label();
        lblOperation = new Label();
        btnClose = new Button();
        SuspendLayout();
        // 
        // lblIso
        // 
        lblIso.AutoSize = true;
        lblIso.Location = new Point(12, 18);
        lblIso.Name = "lblIso";
        lblIso.Size = new Size(27, 15);
        lblIso.TabIndex = 0;
        lblIso.Text = "ISO:";
        // 
        // txtIsoPath
        // 
        txtIsoPath.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        txtIsoPath.Location = new Point(72, 14);
        txtIsoPath.Name = "txtIsoPath";
        txtIsoPath.ReadOnly = true;
        txtIsoPath.Size = new Size(572, 23);
        txtIsoPath.TabIndex = 1;
        // 
        // btnBrowseIso
        // 
        btnBrowseIso.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnBrowseIso.Location = new Point(650, 12);
        btnBrowseIso.Name = "btnBrowseIso";
        btnBrowseIso.Size = new Size(122, 27);
        btnBrowseIso.TabIndex = 2;
        btnBrowseIso.Text = "Select ISO...";
        btnBrowseIso.Click += btnBrowseIso_Click;
        // 
        // lblStatus
        // 
        lblStatus.AutoSize = true;
        lblStatus.Location = new Point(12, 58);
        lblStatus.Name = "lblStatus";
        lblStatus.Size = new Size(42, 15);
        lblStatus.TabIndex = 3;
        lblStatus.Text = "Status:";
        // 
        // lblStatusValue
        // 
        lblStatusValue.AutoSize = true;
        lblStatusValue.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblStatusValue.Location = new Point(72, 58);
        lblStatusValue.Name = "lblStatusValue";
        lblStatusValue.Size = new Size(92, 15);
        lblStatusValue.TabIndex = 4;
        lblStatusValue.Text = "No ISO selected";
        // 
        // lblTool
        // 
        lblTool.AutoSize = true;
        lblTool.Location = new Point(12, 85);
        lblTool.Name = "lblTool";
        lblTool.Size = new Size(32, 15);
        lblTool.TabIndex = 5;
        lblTool.Text = "Engine:";
        // 
        // lblToolValue
        // 
        lblToolValue.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblToolValue.AutoEllipsis = true;
        lblToolValue.Location = new Point(72, 85);
        lblToolValue.Name = "lblToolValue";
        lblToolValue.Size = new Size(700, 20);
        lblToolValue.TabIndex = 6;
        lblToolValue.Text = "Built-in C# ESR patcher";
        // 
        // chkCreateBackup
        // 
        chkCreateBackup.AutoSize = true;
        chkCreateBackup.Checked = true;
        chkCreateBackup.CheckState = CheckState.Checked;
        chkCreateBackup.Location = new Point(72, 116);
        chkCreateBackup.Name = "chkCreateBackup";
        chkCreateBackup.Size = new Size(205, 19);
        chkCreateBackup.TabIndex = 7;
        chkCreateBackup.Text = "Create backup before modifying ISO";
        chkCreateBackup.UseVisualStyleBackColor = true;
        // 
        // btnPatch
        // 
        btnPatch.Enabled = false;
        btnPatch.Location = new Point(72, 151);
        btnPatch.Name = "btnPatch";
        btnPatch.Size = new Size(150, 31);
        btnPatch.TabIndex = 8;
        btnPatch.Text = "ESR Patch";
        btnPatch.Click += btnPatch_Click;
        // 
        // btnUnpatch
        // 
        btnUnpatch.Enabled = false;
        btnUnpatch.Location = new Point(228, 151);
        btnUnpatch.Name = "btnUnpatch";
        btnUnpatch.Size = new Size(150, 31);
        btnUnpatch.TabIndex = 9;
        btnUnpatch.Text = "ESR Unpatch";
        btnUnpatch.Click += btnUnpatch_Click;
        // 
        // lblWarning
        // 
        lblWarning.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblWarning.Location = new Point(72, 195);
        lblWarning.Name = "lblWarning";
        lblWarning.Size = new Size(700, 40);
        lblWarning.TabIndex = 10;
        lblWarning.Text = "ESR patching modifies the ISO in place. Unpatching is not a byte-for-byte restoration. Keep a clean original rip.";
        // 
        // lblOperation
        // 
        lblOperation.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        lblOperation.Location = new Point(12, 253);
        lblOperation.Name = "lblOperation";
        lblOperation.Size = new Size(610, 23);
        lblOperation.TabIndex = 11;
        lblOperation.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // btnClose
        // 
        btnClose.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnClose.DialogResult = DialogResult.Cancel;
        btnClose.Location = new Point(650, 250);
        btnClose.Name = "btnClose";
        btnClose.Size = new Size(122, 27);
        btnClose.TabIndex = 12;
        btnClose.Text = "Close";
        // 
        // EsrToolsForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        CancelButton = btnClose;
        ClientSize = new Size(784, 289);
        Controls.Add(lblIso);
        Controls.Add(txtIsoPath);
        Controls.Add(btnBrowseIso);
        Controls.Add(lblStatus);
        Controls.Add(lblStatusValue);
        Controls.Add(lblTool);
        Controls.Add(lblToolValue);
        Controls.Add(chkCreateBackup);
        Controls.Add(btnPatch);
        Controls.Add(btnUnpatch);
        Controls.Add(lblWarning);
        Controls.Add(lblOperation);
        Controls.Add(btnClose);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "EsrToolsForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "ESR Tools";
        ResumeLayout(false);
        PerformLayout();
    }
}
