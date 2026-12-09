using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace курсач
{
    public partial class ClientsForm : Form
    {
        private const string SearchHint = "Введите ФИО или телефон";
        private readonly DataManager _data;
        private Client _editingClient = null;

        public ClientsForm(DataManager data)
        {
            InitializeComponent();
            _data = data;
            dgvClients.ReadOnly = true;
            dgvClients.AllowUserToAddRows = false;
            dgvClients.MultiSelect = false;
            dgvClients.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            RefreshGrid();
        }

        private void ClientsForm_Load(object sender, EventArgs e)
        {
            ThemeManager.ApplyTheme(this);
            txtSearchClient.Text = SearchHint;
            txtSearchClient.ForeColor = System.Drawing.Color.Gray;
            txtSearchClient.Enter += (s, ev) => { if (txtSearchClient.Text == SearchHint) { txtSearchClient.Text = ""; txtSearchClient.ForeColor = System.Drawing.Color.Black; } };
            txtSearchClient.Leave += (s, ev) => { if (string.IsNullOrWhiteSpace(txtSearchClient.Text)) { txtSearchClient.Text = SearchHint; txtSearchClient.ForeColor = System.Drawing.Color.Gray; } };
        }

        private void RefreshGrid() { dgvClients.DataSource = null; dgvClients.DataSource = _data.Clients.ToList(); }

        // Единая проверка полей для добавления и редактирования
        private bool TryReadFields(out int age, out int exp)
        {
            age = 0; exp = 0;
            if (string.IsNullOrWhiteSpace(txtFullName.Text)) { MessageBox.Show("Введите ФИО!"); return false; }
            if (!int.TryParse(txtAge.Text, out age) || age < RentalService.MinClientAge) { MessageBox.Show("Возраст должен быть числом и ≥ 21!"); return false; }
            if (!int.TryParse(txtExp.Text, out exp) || exp < RentalService.MinClientExperience) { MessageBox.Show("Стаж должен быть числом и ≥ 2 лет!"); return false; }
            return true;
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            try
            {
                int age, exp;
                if (!TryReadFields(out age, out exp)) return;

                var client = new Client
                {
                    Id = _data.GetNextClientId(),
                    FullName = txtFullName.Text.Trim(),
                    Phone = txtPhone.Text.Trim(),
                    PassportData = txtPassport.Text.Trim(),
                    DriverLicense = txtLicense.Text.Trim(),
                    Age = age,
                    DrivingExperience = exp
                };

                _data.Clients.Add(client);
                _data.SaveClients(); RefreshGrid();
                Logger.Write($"Добавлен клиент: {client.FullName}", "admin");
                MessageBox.Show("Клиент добавлен!");
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        private void btnEditClient_Click(object sender, EventArgs e)
        {
            if (dgvClients.CurrentRow?.DataBoundItem is Client c)
            {
                txtFullName.Text = c.FullName; txtPhone.Text = c.Phone; txtPassport.Text = c.PassportData;
                txtLicense.Text = c.DriverLicense; txtExp.Text = c.DrivingExperience.ToString(); txtAge.Text = c.Age.ToString();
                _editingClient = c;
                btnSaveEditClient.Enabled = true;
                btnAdd.Enabled = false;
            }
        }

        private void btnSaveEditClient_Click(object sender, EventArgs e)
        {
            if (_editingClient == null) return;
            try
            {
                int age, exp;
                if (!TryReadFields(out age, out exp)) return;

                _editingClient.FullName = txtFullName.Text.Trim();
                _editingClient.Phone = txtPhone.Text.Trim();
                _editingClient.PassportData = txtPassport.Text.Trim();
                _editingClient.DriverLicense = txtLicense.Text.Trim();
                _editingClient.Age = age;
                _editingClient.DrivingExperience = exp;

                _data.SaveClients(); RefreshGrid();
                Logger.Write($"Изменен клиент: {_editingClient.FullName}", "admin");
                _editingClient = null; btnSaveEditClient.Enabled = false; btnAdd.Enabled = true;
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (dgvClients.CurrentRow?.DataBoundItem is Client c)
            {
                if (_data.Contracts.Any(x => x.ClientId == c.Id && x.Status == "Активен"))
                { MessageBox.Show("Нельзя удалить клиента с активным договором!"); return; }
                if (MessageBox.Show($"Удалить {c.FullName}?", "Подтверждение", MessageBoxButtons.YesNo) == DialogResult.Yes)
                { _data.Clients.Remove(c); _data.SaveClients(); RefreshGrid(); Logger.Write($"Удален клиент: {c.FullName}", "admin"); }
            }
        }

        // Поиск клиентов по ФИО и телефону
        private void btnSearchClient_Click(object sender, EventArgs e)
        {
            string q = txtSearchClient.Text.Trim().ToLower();
            if (string.IsNullOrEmpty(q) || q == SearchHint.ToLower()) { RefreshGrid(); return; }
            var result = _data.Clients.Where(c => c.FullName.ToLower().Contains(q) || c.Phone.Contains(q)).ToList();
            dgvClients.DataSource = result;
            if (result.Count == 0) MessageBox.Show("Ничего не найдено.");
        }

        private void btnClearClient_Click(object sender, EventArgs e) { txtSearchClient.Text = ""; RefreshGrid(); }

        private void btnSortByName_Click(object sender, EventArgs e) => dgvClients.DataSource = _data.Clients.OrderBy(c => c.FullName).ToList();
        private void btnSortByExp_Click(object sender, EventArgs e) => dgvClients.DataSource = _data.Clients.OrderByDescending(c => c.DrivingExperience).ToList();
        private void btnSortByAge_Click(object sender, EventArgs e) => dgvClients.DataSource = _data.Clients.OrderBy(c => c.Age).ToList();

        private void btnExportClients_Click(object sender, EventArgs e)
        {
            SaveFileDialog sfd = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = $"Клиенты_{DateTime.Now:yyyy-MM-dd}.csv" };
            if (sfd.ShowDialog() == DialogResult.OK)
            {
                var lines = new List<string> { "ID;ФИО;Телефон;Паспорт;Права;Стаж;Возраст" };
                foreach (var c in _data.Clients) lines.Add($"{c.Id};{c.FullName};{c.Phone};{c.PassportData};{c.DriverLicense};{c.DrivingExperience};{c.Age}");
                File.WriteAllLines(sfd.FileName, lines, System.Text.Encoding.UTF8);
            }
        }
        private void button1_Click(object sender, EventArgs e)
        {
            dgvClients.DataSource = _data.Clients.OrderBy(c => c.FullName).ToList();
        }

        private void btnSearchClient_Click_1(object sender, EventArgs e)
        {

            string q = txtSearchClient.Text.Trim().ToLower();

            // Если поле пустое или там подсказка - показываем всех
            if (string.IsNullOrEmpty(q) || q == SearchHint.ToLower())
            {
                RefreshGrid();
                return;
            }

            // Фильтруем по ФИО или телефону
            var result = _data.Clients
                .Where(c => c.FullName.ToLower().Contains(q) || c.Phone.Contains(q))
                .ToList();

            dgvClients.DataSource = result;

            if (result.Count == 0)
                MessageBox.Show("Ничего не найдено.");
        }

        private void btnClearClient_Click_1(object sender, EventArgs e)
        {

            txtSearchClient.Text = "";
            RefreshGrid();
        }
    }
}
