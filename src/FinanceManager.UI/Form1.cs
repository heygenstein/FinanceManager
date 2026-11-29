using FinanceManager.Business;
using FinanceManager.Entities;

namespace FinanceManager.UI;

public partial class Form1 : Form
{
    // UI, Business katmanındaki servisleri kullanır; DAL'ı hiç tanımaz.
    // Şimdilik nesneleri kendimiz "new" ile oluşturuyoruz.
    // Faz 4'te bunun yerini Dependency Injection alacak.
    private readonly TransactionService _transactionService = new();
    private readonly CategoryService _categoryService = new();

    public Form1()
    {
        InitializeComponent();
    }

    private void Form1_Load(object sender, EventArgs e)
    {
        // Bu satır cmbType_SelectedIndexChanged'i tetikler -> kategoriler de yüklenir.
        cmbType.DataSource = Enum.GetValues<TransactionType>();
        RefreshGrid();
    }

    // Tür değişince (Gelir/Gider) kategori listesini o türe göre yeniden doldur.
    private void cmbType_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (cmbType.SelectedItem is not TransactionType type)
            return;

        cmbCategory.DisplayMember = nameof(Category.Name); // ekranda görünen
        cmbCategory.ValueMember = nameof(Category.Id);     // SelectedValue ile okunan
        cmbCategory.DataSource = _categoryService.GetByType(type);
    }

    private void btnSave_Click(object sender, EventArgs e)
    {
        // 1) Ekrandaki değerlerden bir Entity nesnesi oluştur.
        var transaction = new Transaction
        {
            Amount = numAmount.Value,
            Type = (TransactionType)cmbType.SelectedItem!,
            CategoryId = cmbCategory.SelectedValue is int id ? id : 0,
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
        // Grid'e Entity'yi doğrudan değil, ekranda görmek istediğimiz şekli veriyoruz.
        // (Category bir nesne olduğu için doğrudan bağlasaydık grid'de adı görünmezdi.)
        dgvTransactions.DataSource = _transactionService.GetAll()
            .Select(t => new
            {
                t.Id,
                t.Date,
                t.Type,
                Category = t.Category?.Name,
                t.Amount,
                t.Description
            })
            .ToList();
    }
}
