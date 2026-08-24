namespace PS2RDCHTManager;

public partial class EsrToolsForm : Form
{
    private string _isoPath = string.Empty;
    private bool _busy;

    public EsrToolsForm()
    {
        InitializeComponent();
        UpdateUi();
    }

    private void btnBrowseIso_Click(object sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Select PlayStation 2 ISO for ESR",
            Filter = "PlayStation 2 ISO (*.iso)|*.iso|All files (*.*)|*.*",
            CheckFileExists = true
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        _isoPath = dialog.FileName;
        txtIsoPath.Text = _isoPath;
        RefreshStatus();
    }

    private async void btnPatch_Click(object sender, EventArgs e)
    {
        if (_busy || string.IsNullOrWhiteSpace(_isoPath))
            return;

        if (EsrPatcher.CheckStatus(_isoPath) != EsrIsoStatus.NotPatched)
        {
            RefreshStatus();
            return;
        }

        DialogResult answer = MessageBox.Show(
            this,
            "ESR patching modifies the selected ISO in place.\r\n\r\n" +
            "Keep a clean original rip for archival use.\r\n\r\n" +
            "Patch this ISO now?",
            "ESR Patch",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (answer != DialogResult.Yes)
            return;

        await ModifyIsoAsync(patch: true);
    }

    private async void btnUnpatch_Click(object sender, EventArgs e)
    {
        if (_busy || string.IsNullOrWhiteSpace(_isoPath))
            return;

        if (EsrPatcher.CheckStatus(_isoPath) != EsrIsoStatus.Patched)
        {
            RefreshStatus();
            return;
        }

        DialogResult answer = MessageBox.Show(
            this,
            "ESR unpatching is not a byte-for-byte restoration of the original ISO.\r\n\r\n" +
            "Keep a clean original rip for archival use.\r\n\r\n" +
            "Unpatch this ISO now?",
            "ESR Unpatch",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (answer != DialogResult.Yes)
            return;

        await ModifyIsoAsync(patch: false);
    }

    private async Task ModifyIsoAsync(bool patch)
    {
        SetBusy(true);

        try
        {
            string? backup = null;

            if (chkCreateBackup.Checked)
            {
                lblOperation.Text = "Creating backup...";
                lblOperation.Update();
                backup = EsrPatcher.CreateBackup(_isoPath);
            }

            lblOperation.Text = patch ? "Applying ESR patch..." : "Removing ESR patch...";
            lblOperation.Update();

            if (patch)
                await Task.Run(() => EsrPatcher.Patch(_isoPath));
            else
                await Task.Run(() => EsrPatcher.Unpatch(_isoPath));

            RefreshStatus();

            EsrIsoStatus expected = patch ? EsrIsoStatus.Patched : EsrIsoStatus.NotPatched;
            EsrIsoStatus actual = EsrPatcher.CheckStatus(_isoPath);

            if (actual != expected)
            {
                throw new InvalidOperationException(
                    "esrtool finished, but the ISO status did not change as expected.");
            }

            string message = patch
                ? "The ISO was ESR patched successfully."
                : "The ESR patch was removed successfully.";

            if (!string.IsNullOrWhiteSpace(backup))
                message += $"\r\n\r\nBackup:\r\n{backup}";


            MessageBox.Show(
                this,
                message,
                patch ? "ESR Patch Complete" : "ESR Unpatch Complete",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                ex.Message,
                patch ? "ESR Patch" : "ESR Unpatch",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            SetBusy(false);
            RefreshStatus();
        }
    }

    private void RefreshStatus()
    {
        if (string.IsNullOrWhiteSpace(_isoPath) || !File.Exists(_isoPath))
        {
            lblStatusValue.Text = "No ISO selected";
            lblStatusValue.ForeColor = SystemColors.ControlText;
            UpdateUi();
            return;
        }

        EsrIsoStatus status;

        try
        {
            status = EsrPatcher.CheckStatus(_isoPath);
        }
        catch (Exception ex)
        {
            lblStatusValue.Text = $"Error: {ex.Message}";
            lblStatusValue.ForeColor = SystemColors.ControlText;
            UpdateUi();
            return;
        }

        switch (status)
        {
            case EsrIsoStatus.Patched:
                lblStatusValue.Text = "ESR patched";
                lblStatusValue.ForeColor = Color.DarkGreen;
                break;

            case EsrIsoStatus.NotPatched:
                lblStatusValue.Text = "Not ESR patched";
                lblStatusValue.ForeColor = SystemColors.ControlText;
                break;

            default:
                lblStatusValue.Text = "No valid UDF descriptor / unsupported ISO";
                lblStatusValue.ForeColor = Color.DarkRed;
                break;
        }

        lblToolValue.Text = "Built-in C# ESR patcher";
        UpdateUi();
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        UseWaitCursor = busy;
        btnBrowseIso.Enabled = !busy;
        chkCreateBackup.Enabled = !busy;
        UpdateUi();
    }

    private void UpdateUi()
    {
        EsrIsoStatus? status = null;

        if (!_busy && !string.IsNullOrWhiteSpace(_isoPath) && File.Exists(_isoPath))
        {
            try
            {
                status = EsrPatcher.CheckStatus(_isoPath);
            }
            catch
            {
                status = null;
            }
        }

        btnPatch.Enabled =
            !_busy &&
            status == EsrIsoStatus.NotPatched;

        btnUnpatch.Enabled =
            !_busy &&
            status == EsrIsoStatus.Patched;

        if (!_busy)
            lblOperation.Text = string.Empty;
    }
}
