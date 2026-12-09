using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace курсач
{
    public partial class MainForm : Form
    {
        private readonly DataManager _data;
        private readonly User _currentUser;

        public MainForm(DataManager data, User user)
        {
            InitializeComponent();
            _data = data;
            _currentUser = user;
            lblUserInfo.Text = $"Пользователь: {user.FullName} ({user.Role})";

            if (_currentUser.Role == "Механик")
            {
                btnClients.Enabled = false;
                btnContracts.Enabled = false;
                btnReports.Enabled = false;
            }
            else if (_currentUser.Role == "Менеджер")
            {
                btnReports.Enabled = false;
            }

            // Сброс данных и работа с наборами данных доступны только администратору
            bool isAdmin = _currentUser.Role == "Администратор";
            btnResetData.Enabled = isAdmin;
            AddDataSetButtons(isAdmin);

            this.FormClosed += (s, e) => Application.Exit();
        }

        // Кнопки работы с наборами данных создаются программно под кнопкой сброса данных
        private void AddDataSetButtons(bool enabled)
        {
            string[] titles = { "Создать набор данных", "Открыть набор данных", "Удалить набор данных" };
            EventHandler[] handlers = { btnNewDataSet_Click, btnOpenDataSet_Click, btnDeleteDataSet_Click };
            int top = btnResetData.Bottom + 8;
            for (int i = 0; i < titles.Length; i++)
            {
                var button = new Button
                {
                    Text = titles[i],
                    Left = btnResetData.Left,
                    Top = top + i * (btnResetData.Height + 4),
                    Width = Math.Max(btnResetData.Width, 150),
                    Height = btnResetData.Height,
                    Enabled = enabled
                };
                button.Click += handlers[i];
                Controls.Add(button);
            }
        }

        private void btnCars_Click(object sender, EventArgs e) => new CarsForm(_data).ShowDialog();
        private void btnClients_Click(object sender, EventArgs e) => new ClientsForm(_data).ShowDialog();
        private void btnContracts_Click(object sender, EventArgs e) => new ContractsForm(_data).ShowDialog();
        private void btnReports_Click(object sender, EventArgs e) => new ReportsForm(_data).ShowDialog();
        private void btnExit_Click(object sender, EventArgs e) => Application.Exit();

        private bool isBelarusian = false;
        private void btnLang_Click(object sender, EventArgs e)
        {
            isBelarusian = !isBelarusian;
            if (isBelarusian)
            {
                this.Text = "Галоўнае меню - Аўтапракат";
                btnCars.Text = "Аўтапарк";
                btnClients.Text = "Кліенты";
                btnContracts.Text = "Дамовы арэнды";
                btnReports.Text = "Справаздачы";
                btnTheme.Text = "Цёмная тэма";
                btnLang.Text = "На рускую";
                string roleBel = _currentUser.Role == "Администратор" ? "Адміністратар" :
                                 _currentUser.Role == "Менеджер" ? "Мэнэджар" :
                                 _currentUser.Role == "Механик" ? "Мэханік" : _currentUser.Role;
                lblUserInfo.Text = $"Карыстальнік: {_currentUser.FullName} ({roleBel})";
            }
            else
            {
                this.Text = "Главное меню - Автопрокат";
                btnCars.Text = "Автопарк";
                btnClients.Text = "Клиенты";
                btnContracts.Text = "Договоры аренды";
                btnReports.Text = "Отчеты";
                btnTheme.Text = "Тёмная тема";
                btnLang.Text = "На беларускую";
                lblUserInfo.Text = $"Пользователь: {_currentUser.FullName} ({_currentUser.Role})";
            }
        }

        private void btnTheme_Click(object sender, EventArgs e)
        {
            ThemeManager.IsDarkMode = !ThemeManager.IsDarkMode;
            btnTheme.Text = ThemeManager.IsDarkMode ? "Светлая тема" : "Тёмная тема";
            foreach (Form form in Application.OpenForms) ThemeManager.ApplyTheme(form);
        }

        // Выбор папки набора данных
        private string SelectFolder(string description)
        {
            using (var dialog = new FolderBrowserDialog { Description = description })
            {
                return dialog.ShowDialog() == DialogResult.OK ? dialog.SelectedPath : null;
            }
        }

        private void btnNewDataSet_Click(object sender, EventArgs e)
        {
            string folder = SelectFolder("Выберите папку для нового набора данных");
            if (folder == null) return;
            if (_data.DataSetExists(folder)) { MessageBox.Show("В выбранной папке уже есть набор данных!"); return; }
            if (MessageBox.Show("Создать новый набор данных и перейти к нему?", "Подтверждение", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            try
            {
                _data.CreateDataSet(folder);
                Logger.Write("Создан набор данных: " + folder, _currentUser.FullName);
                MessageBox.Show("Набор данных создан.");
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        private void btnOpenDataSet_Click(object sender, EventArgs e)
        {
            string folder = SelectFolder("Выберите папку с набором данных");
            if (folder == null) return;
            if (!_data.DataSetExists(folder)) { MessageBox.Show("В выбранной папке нет набора данных!"); return; }
            try
            {
                _data.OpenDataSet(folder);
                Logger.Write("Открыт набор данных: " + folder, _currentUser.FullName);
                MessageBox.Show("Набор данных открыт.");
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        private void btnDeleteDataSet_Click(object sender, EventArgs e)
        {
            string folder = SelectFolder("Выберите папку набора данных, который нужно удалить");
            if (folder == null) return;
            if (!_data.DataSetExists(folder)) { MessageBox.Show("В выбранной папке нет набора данных!"); return; }
            if (MessageBox.Show("Удалить файлы набора данных из выбранной папки?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            try
            {
                _data.DeleteDataSet(folder);
                Logger.Write("Удалён набор данных: " + folder, _currentUser.FullName);
                MessageBox.Show("Набор данных удалён.");
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        private void btnResetData_Click(object sender, EventArgs e)
        {
            if (_currentUser.Role != "Администратор") { MessageBox.Show("Сброс данных доступен только администратору!"); return; }
            if (MessageBox.Show("Удалить все данные?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                try
                {
                    if (Directory.Exists(DataManager.DataFolder)) Directory.Delete(DataManager.DataFolder, true);
                    Application.Restart();
                }
                catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
            }
        }
        private void MainForm_Load(object sender, EventArgs e)
        {
            // Пустой метод, чтобы Дизайнер не ругался
        }

        private void MainForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            Application.Exit();
        }

        // Обработчик кнопки смены языка (в Дизайнере она называется button1_Click_1)
        private void button1_Click_1(object sender, EventArgs e)
        {
            btnLang_Click(sender, e); // Вызываем логику смены языка
        }
    }
}
