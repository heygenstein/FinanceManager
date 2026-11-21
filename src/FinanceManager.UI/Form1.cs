using FinanceManager.Business;
using FinanceManager.Entities;

namespace FinanceManager.UI;

public partial class Form1 : Form
{
    // UI, Business katmanındaki servisi kullanır; DAL'ı hiç tanımaz.
    // Şimdilik nesneyi kendimiz "new" ile oluşturuyoruz.
    // Faz 4'te bunun yerini Dependency Injection alacak.
    private readonly TransactionService _transactionService = new();

    public Form1()
    {
        InitializeComponent();
    }

    private void Form1_Load(object sender, EventArgs e)
    {
        cmbType.DataSource = Enum.GetValues<TransactionType>();
        RefreshGrid();
    }

    private void btnSave_Click(object sender, EventArgs e)
    {
        // 1) Ekrandaki değerlerden bir Entity nesnesi oluştur.
        var transaction = new Transaction
        {
            Amount = numAmount.Value,
            Type = (TransactionType)cmbType.SelectedItem!,
            Date = dtpDate.Value,
            Description = txtDescription.Text
        };

        // 2) Kaydetme işini ve kuralları Business katmanına bırak.
        try
        {
            _transactionService.Add(transaction);
        }
        catch (ArgumentException ex)
        {
            // İş kuralı ihlali: kullanıcıya göster, kaydetme.
            MessageBox.Show(ex.Message, "Geçersiz giriş", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        // 3) Başarılıysa ekranı güncelle.
        RefreshGrid();
        numAmount.Value = 0;
        txtDescription.Clear();
        txtDescription.Focus();
    }

    private void RefreshGrid()
    {
        dgvTransactions.DataSource = null;
        dgvTransactions.DataSource = _transactionService.GetAll();
    }
}
