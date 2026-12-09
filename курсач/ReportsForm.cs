using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace курсач
{
    public partial class ReportsForm : Form
    {
        private readonly DataManager _data;
        public ReportsForm(DataManager data) { InitializeComponent(); _data = data; }

        // Выручка: завершённые договоры, у которых дата окончания аренды попадает в период
        // (конечный день периода учитывается целиком)
        private void btnRevenue_Click(object sender, EventArgs e)
        {
            DateTime from = dtpFrom.Value.Date;
            DateTime to = dtpTo.Value.Date.AddDays(1);
            if (to <= from) { MessageBox.Show("Конец периода не может быть раньше начала!"); return; }

            var list = _data.Contracts
                .Where(c => c.Status == "Завершен" && c.EndDate >= from && c.EndDate < to)
                .OrderBy(c => c.EndDate)
                .ToList();
            decimal total = list.Sum(c => c.TotalCost);
            txtReport.Text = $"ОТЧЕТ ПО ВЫРУЧКЕ\r\nПериод (по дате окончания аренды): {dtpFrom.Value:dd.MM.yyyy} - {dtpTo.Value:dd.MM.yyyy}\r\n" +
                             $"Договоров: {list.Count}\r\nИтого: {total:F2} руб.\r\n\r\n";
            foreach (var c in list)
            {
                var cl = _data.GetClientById(c.ClientId);
                var car = _data.GetCarById(c.CarId);
                txtReport.Text += $"№{c.Id} | {c.EndDate:dd.MM.yyyy} | {cl?.FullName} | {car?.Model} | {c.TotalCost:F2} руб.\r\n";
            }
        }

        private void btnLoad_Click(object sender, EventArgs e)
        {
            int total = _data.Cars.Count;
            int rented = _data.Cars.Count(c => c.Status == "В аренде");
            double percent = total > 0 ? (double)rented / total * 100 : 0;
            txtReport.Text = $"ЗАГРУЗКА АВТОПАРКА\r\nВсего: {total}\r\nВ аренде: {rented}\r\n" +
                             $"Свободно: {total - rented}\r\nЗагрузка: {percent:F1}%\r\n\r\n";
            foreach (var c in _data.Cars) txtReport.Text += $"{c.Model} ({c.PlateNumber}) - {c.Status}\r\n";
        }

        private void btnSaveReport_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtReport.Text)) { MessageBox.Show("Сначала сформируйте отчет!"); return; }
            SaveFileDialog sfd = new SaveFileDialog { Filter = "TXT (*.txt)|*.txt|CSV (*.csv)|*.csv", FileName = $"Отчет_{DateTime.Now:yyyy-MM-dd}.txt" };
            if (sfd.ShowDialog() == DialogResult.OK)
            {
                File.WriteAllText(sfd.FileName, txtReport.Text, System.Text.Encoding.UTF8);
                MessageBox.Show("Сохранено!");
            }
        }
        private void ReportsForm_Load(object sender, EventArgs e)
        {
            ThemeManager.ApplyTheme(this);
        }

        // В Дизайнере метка (label) случайно привязана к этому обработчику
        private void label1_Click(object sender, EventArgs e)
        {
            // Ничего не делаем, просто чтобы не было ошибки
        }
    }
}
