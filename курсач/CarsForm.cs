using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace курсач
{
    public partial class CarsForm : Form
    {
        private const string SearchHint = "Введите модель, номер или VIN";
        private readonly DataManager _data;
        private Car _editingCar = null;

        public CarsForm(DataManager data)
        {
            InitializeComponent();
            _data = data;
            dgvCars.ReadOnly = true;
            dgvCars.AllowUserToAddRows = false;
            dgvCars.MultiSelect = false;
            dgvCars.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            RefreshGrid();
        }

        private void CarsForm_Load(object sender, EventArgs e)
        {
            ThemeManager.ApplyTheme(this);
            txtSearch.Text = SearchHint;
            txtSearch.ForeColor = System.Drawing.Color.Gray;
            txtSearch.Enter += (s, ev) => { if (txtSearch.Text == SearchHint) { txtSearch.Text = ""; txtSearch.ForeColor = System.Drawing.Color.Black; } };
            txtSearch.Leave += (s, ev) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = SearchHint; txtSearch.ForeColor = System.Drawing.Color.Gray; } };
        }

        private void RefreshGrid()
        {
            dgvCars.DataSource = null;
            dgvCars.DataSource = _data.Cars.ToList();
        }

        // Единая проверка полей для добавления и редактирования
        private bool TryReadFields(out int year, out int mileage)
        {
            year = 0; mileage = 0;
            if (string.IsNullOrWhiteSpace(txtModel.Text) || string.IsNullOrWhiteSpace(txtPlate.Text)) { MessageBox.Show("Заполните модель и госномер!"); return false; }
            int maxYear = DateTime.Now.Year + 1;
            if (!int.TryParse(txtYear.Text, out year) || year < 1990 || year > maxYear) { MessageBox.Show("Год должен быть числом от 1990 до " + maxYear + "!"); return false; }
            if (!int.TryParse(txtMileage.Text, out mileage) || mileage < 0) { MessageBox.Show("Пробег должен быть неотрицательным числом!"); return false; }
            return true;
        }

        // Для новой модели создаётся базовый тариф
        private void EnsureTariff(string model)
        {
            if (_data.GetTariffByModel(model) != null) return;
            _data.Tariffs.Add(new Tariff(_data.Tariffs.Count > 0 ? _data.Tariffs.Max(t => t.Id) + 1 : 1, model, 150m, 130m, 300, 0.20m));
            _data.SaveTariffs();
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            try
            {
                int year, mileage;
                if (!TryReadFields(out year, out mileage)) return;

                var car = new Car
                {
                    Id = _data.GetNextCarId(),
                    Model = txtModel.Text.Trim(),
                    Year = year,
                    PlateNumber = txtPlate.Text.Trim(),
                    VIN = txtVIN.Text.Trim(),
                    Mileage = mileage,
                    Status = "Свободен"
                };
                EnsureTariff(car.Model);
                _data.Cars.Add(car);
                _data.SaveCars();
                RefreshGrid();
                Logger.Write($"Добавлен автомобиль: {car.Model} ({car.PlateNumber})", "admin");
                MessageBox.Show("Автомобиль добавлен!");
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (dgvCars.CurrentRow?.DataBoundItem is Car c)
            {
                txtModel.Text = c.Model; txtYear.Text = c.Year.ToString(); txtPlate.Text = c.PlateNumber;
                txtVIN.Text = c.VIN; txtMileage.Text = c.Mileage.ToString();
                _editingCar = c;
                btnSaveEdit.Enabled = true;
                btnAdd.Enabled = false;
            }
        }

        private void btnSaveEdit_Click(object sender, EventArgs e)
        {
            if (_editingCar == null) return;
            try
            {
                int year, mileage;
                if (!TryReadFields(out year, out mileage)) return;

                _editingCar.Model = txtModel.Text.Trim();
                _editingCar.Year = year;
                _editingCar.PlateNumber = txtPlate.Text.Trim();
                _editingCar.VIN = txtVIN.Text.Trim();
                _editingCar.Mileage = mileage;
                EnsureTariff(_editingCar.Model);

                _data.SaveCars(); RefreshGrid();
                Logger.Write($"Изменен автомобиль: {_editingCar.Model}", "admin");
                MessageBox.Show("Данные обновлены!");
                _editingCar = null;
                btnSaveEdit.Enabled = false;
                btnAdd.Enabled = true;
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (dgvCars.CurrentRow?.DataBoundItem is Car c)
            {
                if (_data.Contracts.Any(x => x.CarId == c.Id && x.Status == "Активен"))
                { MessageBox.Show("Нельзя удалить авто в аренде!"); return; }

                if (MessageBox.Show($"Удалить {c.Model}?", "Подтверждение", MessageBoxButtons.YesNo) == DialogResult.Yes)
                {
                    _data.Cars.Remove(c); _data.SaveCars(); RefreshGrid();
                    Logger.Write($"Удален автомобиль: {c.Model}", "admin");
                }
            }
        }

        // Поиск по трём критериям: модель, государственный номер, VIN
        private void btnSearch_Click(object sender, EventArgs e)
        {
            string q = txtSearch.Text.Trim().ToLower();
            if (string.IsNullOrEmpty(q) || q == SearchHint.ToLower()) { RefreshGrid(); return; }
            var result = _data.Cars
                .Where(c => c.Model.ToLower().Contains(q) || c.PlateNumber.ToLower().Contains(q) || c.VIN.ToLower().Contains(q))
                .ToList();
            dgvCars.DataSource = result;
            if (result.Count == 0) MessageBox.Show("Ничего не найдено.");
        }

        private void btnClear_Click(object sender, EventArgs e) { txtSearch.Text = ""; RefreshGrid(); }

        private void btnSortByModel_Click(object sender, EventArgs e) => dgvCars.DataSource = _data.Cars.OrderBy(c => c.Model).ToList();
        private void btnSortByYear_Click(object sender, EventArgs e) => dgvCars.DataSource = _data.Cars.OrderByDescending(c => c.Year).ToList();
        private void btnSortByMileage_Click(object sender, EventArgs e) => dgvCars.DataSource = _data.Cars.OrderBy(c => c.Mileage).ToList();

        private void btnMaintenance_Click(object sender, EventArgs e)
        {
            if (dgvCars.CurrentRow?.DataBoundItem is Car c)
            {
                if (c.Status == "В аренде") { MessageBox.Show("Авто в аренде!"); return; }
                c.Status = c.Status == "Свободен" ? "На обслуживании" : "Свободен";
                _data.SaveCars(); RefreshGrid();
            }
        }

        private void btnExportCars_Click(object sender, EventArgs e)
        {
            SaveFileDialog sfd = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = $"Автопарк_{DateTime.Now:yyyy-MM-dd}.csv" };
            if (sfd.ShowDialog() == DialogResult.OK)
            {
                var lines = new List<string> { "ID;Модель;Год;Госномер;VIN;Пробег;Статус" };
                foreach (var c in _data.Cars) lines.Add($"{c.Id};{c.Model};{c.Year};{c.PlateNumber};{c.VIN};{c.Mileage};{c.Status}");
                File.WriteAllLines(sfd.FileName, lines, System.Text.Encoding.UTF8);
            }
        }
    }
}
