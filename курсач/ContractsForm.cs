using System;
using System.Linq;
using System.IO;
using System.Windows.Forms;

namespace курсач
{
    public partial class ContractsForm : Form
    {
        private readonly DataManager _data;
        private readonly RentalService _service;
        private Contract _editingContract = null;

        public ContractsForm(DataManager data)
        {
            InitializeComponent();
            _data = data;
            _service = new RentalService(data);

            dgvContracts.ReadOnly = true;
            dgvContracts.AllowUserToAddRows = false;
            dgvContracts.MultiSelect = false;
            dgvContracts.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            txtStartMileage.ReadOnly = true;   // начальный пробег берётся из справочника автомобилей

            LoadComboBoxes();
            RefreshGrid();

            cmbCar.SelectedIndexChanged += (s, ev) => { FillStartMileage(); UpdateCost(); };
            cmbClient.SelectedIndexChanged += (s, ev) => UpdateCost();
            dtpStart.ValueChanged += (s, ev) => UpdateCost();
            dtpEnd.ValueChanged += (s, ev) => UpdateCost();
            FillStartMileage();
            UpdateCost();
        }

        private void LoadComboBoxes()
        {
            cmbClient.DataSource = _data.Clients.ToList();
            cmbClient.DisplayMember = "FullName";
            cmbCar.DataSource = _data.Cars.Where(c => c.Status == "Свободен").ToList();
            cmbCar.DisplayMember = "Model";
        }

        private void RefreshGrid() { dgvContracts.DataSource = null; dgvContracts.DataSource = _data.Contracts.ToList(); }

        // Начальный пробег = пробег выбранного автомобиля
        private void FillStartMileage()
        {
            if (_editingContract != null) return;
            var car = cmbCar.SelectedItem as Car;
            txtStartMileage.Text = car == null ? "" : car.Mileage.ToString();
        }

        private void btnCreate_Click(object sender, EventArgs e)
        {
            var client = cmbClient.SelectedItem as Client;
            var car = cmbCar.SelectedItem as Car;
            if (client == null || car == null) { MessageBox.Show("Выберите клиента и авто!"); return; }

            int startMileage;
            if (!int.TryParse(txtStartMileage.Text, out startMileage)) { MessageBox.Show("Пробег должен быть числом!"); return; }

            try
            {
                string error;
                var contract = _service.CreateContract(car, client, dtpStart.Value, dtpEnd.Value, startMileage, out error);
                if (contract == null) { MessageBox.Show(error); return; }

                if (contract.Discount > 0) MessageBox.Show($"Постоянный клиент! Скидка {contract.Discount:P0}.");
                LoadComboBoxes(); RefreshGrid(); UpdateCost();
                Logger.Write($"Оформлен договор №{contract.Id} на {contract.TotalCost:F2} руб.", "admin");
                MessageBox.Show($"Договор создан! Стоимость: {contract.TotalCost:F2} руб.");
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        private void btnComplete_Click(object sender, EventArgs e)
        {
            var contract = dgvContracts.CurrentRow?.DataBoundItem as Contract;
            if (contract == null) { MessageBox.Show("Выберите договор."); return; }
            if (contract.Status == "Завершен") { MessageBox.Show("Уже завершен."); return; }

            Form prompt = new Form { Width = 300, Height = 150, Text = "Возврат", StartPosition = FormStartPosition.CenterScreen };
            Label lbl = new Label { Left = 20, Top = 20, Text = "Конечный пробег (км):", AutoSize = true };
            TextBox tb = new TextBox { Left = 20, Top = 50, Width = 240 };
            Button ok = new Button { Text = "OK", Left = 100, Width = 100, Top = 80, DialogResult = DialogResult.OK };
            prompt.Controls.Add(lbl); prompt.Controls.Add(tb); prompt.Controls.Add(ok);
            prompt.AcceptButton = ok;
            if (prompt.ShowDialog() != DialogResult.OK) return;

            int endMileage;
            if (!int.TryParse(tb.Text, out endMileage)) { MessageBox.Show("Введите конечный пробег числом!"); return; }

            try
            {
                string error;
                if (!_service.CompleteContract(contract, endMileage, out error)) { MessageBox.Show(error); return; }
                LoadComboBoxes(); RefreshGrid();
                Logger.Write($"Завершен договор №{contract.Id}. Итог: {contract.TotalCost:F2} руб.", "admin");
                MessageBox.Show($"Авто возвращено. Итог: {contract.TotalCost:F2} руб.");
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        private void btnPrint_Click(object sender, EventArgs e)
        {
            if (dgvContracts.CurrentRow?.DataBoundItem is Contract contract)
            {
                var client = _data.GetClientById(contract.ClientId);
                var car = _data.GetCarById(contract.CarId);
                if (client == null || car == null) { MessageBox.Show("Ошибка данных!"); return; }

                string text = $"=== ДОГОВОР №{contract.Id} ===\n" +
                              $"Дата: {contract.StartDate:dd.MM.yyyy}\n\n" +
                              $"Арендатор: {client.FullName}\nТелефон: {client.Phone}\n" +
                              $"Авто: {car.Model} ({car.PlateNumber})\n" +
                              $"Период: {contract.StartDate:dd.MM.yyyy} - {contract.EndDate:dd.MM.yyyy}\n" +
                              $"Пробег: {contract.StartMileage} км\n" +
                              $"Скидка: {contract.Discount:P0}\n" +
                              $"Стоимость: {contract.TotalCost:F2} руб.\n" +
                              "Подписи: ___________________";

                File.WriteAllText($"Договор_{contract.Id}.txt", text, System.Text.Encoding.UTF8);
                MessageBox.Show($"Сохранено в Договор_{contract.Id}.txt");
            }
            else MessageBox.Show("Выберите договор.");
        }

        // Предварительная стоимость считается теми же правилами, что и оформление, изменение и возврат
        private void UpdateCost()
        {
            int startMileage;
            int.TryParse(txtStartMileage.Text, out startMileage);
            RentalQuote quote;

            if (_editingContract != null)
            {
                var editCar = _data.GetCarById(_editingContract.CarId);
                quote = _service.GetQuote(editCar, null, dtpStart.Value, dtpEnd.Value, startMileage, startMileage,
                                          _editingContract.Id, _editingContract.Discount, _service.TariffOf(_editingContract, editCar));
            }
            else
            {
                var car = cmbCar.SelectedItem as Car;
                var client = cmbClient.SelectedItem as Client;
                if (car == null) { lblCost.Text = "Итого: 0 руб."; return; }
                quote = _service.GetQuote(car, client, dtpStart.Value, dtpEnd.Value, startMileage, startMileage);
            }

            lblCost.Text = quote.IsValid
                ? $"Итого: {quote.Cost:F2} руб. ({quote.Days} сут., скидка {quote.Discount:P0})"
                : "Итого: " + quote.Error;
        }

        private void dgvContracts_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            if (dgvContracts.CurrentRow?.DataBoundItem is Contract c)
            {
                var client = _data.GetClientById(c.ClientId);
                var car = _data.GetCarById(c.CarId);
                if (client == null || car == null) return;

                MessageBox.Show(
                    $"Клиент: {client.FullName}\nАвто: {car.Model} ({car.PlateNumber})\n" +
                    $"Период: {c.StartDate:dd.MM.yyyy} - {c.EndDate:dd.MM.yyyy}\n" +
                    $"Пробег: {c.StartMileage} / {(c.EndMileage == 0 ? "—" : c.EndMileage.ToString())}\n" +
                    $"Скидка: {c.Discount:P0}\nСтоимость: {c.TotalCost:F2} руб.\nСтатус: {c.Status}", "Детали");
            }
        }

        private void btnEditContract_Click(object sender, EventArgs e)
        {
            if (dgvContracts.CurrentRow?.DataBoundItem is Contract c)
            {
                if (c.Status == "Завершен") { MessageBox.Show("Завершенный нельзя."); return; }
                var car = _data.GetCarById(c.CarId);
                _editingContract = c;
                dtpStart.Value = c.StartDate;
                dtpEnd.Value = c.EndDate;
                txtStartMileage.Text = car == null ? c.StartMileage.ToString() : car.Mileage.ToString();
                btnCreate.Enabled = false;
                btnSaveContract.Enabled = true;
                UpdateCost();
            }
        }

        private void btnSaveContract_Click(object sender, EventArgs e)
        {
            if (_editingContract == null) return;
            int startMileage;
            if (!int.TryParse(txtStartMileage.Text, out startMileage)) { MessageBox.Show("Пробег — число!"); return; }

            try
            {
                string error;
                if (!_service.UpdateContract(_editingContract, dtpStart.Value, dtpEnd.Value, startMileage, out error)) { MessageBox.Show(error); return; }
                RefreshGrid();
                MessageBox.Show($"Договор №{_editingContract.Id} обновлен! Стоимость: {_editingContract.TotalCost:F2} руб.");
                _editingContract = null;
                btnCreate.Enabled = true;
                btnSaveContract.Enabled = false;
                FillStartMileage();
                UpdateCost();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }
        private void ContractsForm_Load(object sender, EventArgs e)
        {
            // Пустой метод для Дизайнера
        }

        private void label3_Click(object sender, EventArgs e)
        {
            // Пустой метод (в Дизайнере случайно кликнули на метку)
        }
    }
}
