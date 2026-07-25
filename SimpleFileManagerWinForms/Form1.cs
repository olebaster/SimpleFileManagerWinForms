using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SimpleFileManagerWinForms
{
    public partial class MainForm : Form
    {
        // Путь к папке с нашими файлами
        private string workingFolder;

        public MainForm()
        {
            InitializeComponent();
            // Загружаем тему
            darkThemeToolStripMenuItem.Checked = Properties.Settings.Default.DarkTheme;
            if (darkThemeToolStripMenuItem.Checked)
                ApplyDarkTheme();
            else
                ApplyLightTheme();

            lstFiles.AllowDrop = true;

            // Создаём папку в Документах пользователя
            workingFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "SimpleFileManager");

            Directory.CreateDirectory(workingFolder);

            // Показываем путь в Label
            lblPath.Text = "Папка: " + workingFolder;

            // Загружаем список файлов
            RefreshFileList();

            // Блокируем кнопки, требующие выбора файла
            btnRename.Enabled = false;
            btnDelete.Enabled = false;

            // Подсказки для кнопок
            toolTip.SetToolTip(btnCreate, "Создать новый файл (Ctrl+N)");
            toolTip.SetToolTip(btnSave, "Сохранить изменения (Ctrl+S)");
            toolTip.SetToolTip(btnRename, "Переименовать выбранный файл");
            toolTip.SetToolTip(btnDelete, "Удалить выбранный файл (Delete)");
            toolTip.SetToolTip(btnRefresh, "Обновить список файлов (F5)");
            toolTip.SetToolTip(btnOpenFolder, "Открыть папку в проводнике (Ctrl+O)");
            toolTip.SetToolTip(btnChangeFolder, "Выбрать другую папку");
            toolTip.SetToolTip(btnSearch, "Поиск по имени файла (Enter)");
            toolTip.SetToolTip(btnClearSearch, "Сбросить поиск");
        }

        private void RefreshFileList(string searchText = "")
        {
            lstFiles.Items.Clear();
            string[] files = Directory.GetFiles(workingFolder);

            foreach (string file in files)
            {
                string fileName = Path.GetFileName(file);

                // Если есть текст поиска — фильтруем
                if (!string.IsNullOrEmpty(searchText))
                {
                    bool found = fileName.IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0;

                    // Ищем также в содержимом (только для txt файлов)
                    if (!found && fileName.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
                    {
                        try
                        {
                            string content = File.ReadAllText(file);
                            if (content.IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0)
                                found = true;
                        }
                        catch { }
                    }

                    if (!found)
                        continue;
                }

                lstFiles.Items.Add(fileName);
            }

            // Обновляем статусбар
            int fileCount = lstFiles.Items.Count;
            lblFileCount.Text = string.IsNullOrEmpty(searchText)
                ? $"Файлов: {fileCount}"
                : $"Найдено: {fileCount}";
        }

        private void btnRefresh_Click(object sender, EventArgs e)
        {
            RefreshFileList();
        }

        private void lstFiles_SelectedIndexChanged(object sender, EventArgs e)
        {
            bool fileSelected = lstFiles.SelectedItem != null;
            btnRename.Enabled = fileSelected;
            btnDelete.Enabled = fileSelected;
            btnSave.Enabled = fileSelected;

            if (fileSelected)
            {
                string fileName = lstFiles.SelectedItem.ToString();
                string fullPath = Path.Combine(workingFolder, fileName);

                try
                {
                    txtFileName.Text = fileName;
                    txtContent.Text = File.ReadAllText(fullPath);

                    // === ВОТ ЭТО ДОБАВЬ ===
                    FileInfo fi = new FileInfo(fullPath);
                    long size = fi.Length;
                    DateTime lastModified = fi.LastWriteTime;
                    lblFileInfo.Text = $"Размер: {FormatFileSize(size)} | Изменён: {lastModified:dd.MM.yyyy HH:mm}";
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Не удалось прочитать файл:\n{ex.Message}",
                        "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                txtFileName.Clear();
                txtContent.Clear();

                // === И ЭТО ===
                // Возвращаем общий размер, если ничего не выбрано
                RefreshFileList(); // или просто обнови статусбар руками
            }
        }


        private void btnCreate_Click(object sender, EventArgs e)
        {
            string fileName = txtFileName.Text.Trim();
            string content = txtContent.Text;

            // Проверяем, что имя не пустое
            if (string.IsNullOrEmpty(fileName))
            {
                MessageBox.Show("Введите имя файла!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Запрещённые символы в имени файла
            char[] invalidChars = Path.GetInvalidFileNameChars();
            if (fileName.IndexOfAny(invalidChars) >= 0)
            {
                MessageBox.Show("Имя файла содержит недопустимые символы!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Полный путь к файлу
            string fullPath = Path.Combine(workingFolder, fileName);

            // Проверяем, существует ли уже такой файл
            if (File.Exists(fullPath))
            {
                DialogResult result = MessageBox.Show(
                    "Файл уже существует. Перезаписать?",
                    "Подтверждение",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (result == DialogResult.No)
                    return;
            }

            try
            {
                File.WriteAllText(fullPath, content);
                RefreshFileList();

                // Очищаем поля
                txtFileName.Clear();
                txtContent.Clear();

                MessageBox.Show("Файл создан!", "Успех",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при создании файла:\n{ex.Message}",
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (lstFiles.SelectedItem == null)
                return;

            string fileName = lstFiles.SelectedItem.ToString();
            string fullPath = Path.Combine(workingFolder, fileName);

            DialogResult result = MessageBox.Show(
                $"Удалить файл \"{fileName}\"?",
                "Подтверждение удаления",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (result == DialogResult.No)
                return;

            try
            {
                File.Delete(fullPath);
                RefreshFileList();

                // Очищаем поля, если удалили выбранный файл
                txtFileName.Clear();
                txtContent.Clear();

                MessageBox.Show("Файл удалён!", "Успех",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении файла:\n{ex.Message}",
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

        }

        private void btnRename_Click(object sender, EventArgs e)
        {
            if (lstFiles.SelectedItem == null)
                return;

            string oldName = lstFiles.SelectedItem.ToString();
            string newName = txtFileName.Text.Trim();

            // Проверки
            if (string.IsNullOrEmpty(newName))
            {
                MessageBox.Show("Введите новое имя файла!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            char[] invalidChars = Path.GetInvalidFileNameChars();
            if (newName.IndexOfAny(invalidChars) >= 0)
            {
                MessageBox.Show("Новое имя содержит недопустимые символы!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Если имя не изменилось — ничего не делаем
            if (oldName.Equals(newName, StringComparison.OrdinalIgnoreCase))
                return;

            string oldPath = Path.Combine(workingFolder, oldName);
            string newPath = Path.Combine(workingFolder, newName);

            // Проверяем, не занято ли новое имя
            if (File.Exists(newPath))
            {
                MessageBox.Show("Файл с таким именем уже существует!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                File.Move(oldPath, newPath);
                RefreshFileList();
                MessageBox.Show("Файл переименован!", "Успех",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при переименовании:\n{ex.Message}",
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            string fileName = txtFileName.Text.Trim();

            if (string.IsNullOrEmpty(fileName))
            {
                MessageBox.Show("Введите имя файла для сохранения!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string fullPath = Path.Combine(workingFolder, fileName);

            try
            {
                File.WriteAllText(fullPath, txtContent.Text);
                RefreshFileList();
                MessageBox.Show("Файл сохранён!", "Успех",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении:\n{ex.Message}",
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void lstFiles_DoubleClick(object sender, EventArgs e)
        {
            if (lstFiles.SelectedItem == null)
                return;

            string fileName = lstFiles.SelectedItem.ToString();
            string fullPath = Path.Combine(workingFolder, fileName);

            try
            {
                // Открываем файл программой по умолчанию (Блокнот для .txt)
                System.Diagnostics.Process.Start(fullPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось открыть файл:\n{ex.Message}",
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnOpenFolder_Click(object sender, EventArgs e)
        {
            try
            {
                System.Diagnostics.Process.Start("explorer.exe", workingFolder);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось открыть папку:\n{ex.Message}",
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnChangeFolder_Click(object sender, EventArgs e)
        {
            // Показываем диалог выбора папки
            if (folderBrowserDialog1.ShowDialog() == DialogResult.OK)
            {
                // Сохраняем новый путь (используем поле, а не локальную переменную)
                workingFolder = folderBrowserDialog1.SelectedPath;

                // Обновляем Label
                lblPath.Text = "Папка: " + workingFolder;

                // Обновляем список файлов
                RefreshFileList();

                // Очищаем поля
                txtFileName.Clear();
                txtContent.Clear();
            }
        }
        private void openToolStripMenuItem_Click(object sender, EventArgs e)
        {
            lstFiles_DoubleClick(sender, e);
        }

        private void renameToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // Просто фокус на поле имени
            txtFileName.Focus();
            txtFileName.SelectAll();
        }

        private void deleteToolStripMenuItem_Click(object sender, EventArgs e)
        {
            btnDelete_Click(sender, e);
        }

        private void lstFiles_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                // Определяем индекс элемента под курсором
                int index = lstFiles.IndexFromPoint(e.Location);

                if (index != ListBox.NoMatches)
                {
                    // Выделяем этот элемент
                    lstFiles.SelectedIndex = index;
                }
            }
        }
        private string FormatFileSize(long bytes)
        {
            if (bytes < 1024) return $"{bytes} Б";
            if (bytes < 1024 * 1024) return $"{bytes / 1024.0:F1} КБ";
            if (bytes < 1024 * 1024 * 1024) return $"{bytes / (1024.0 * 1024.0):F1} МБ";
            return $"{bytes / (1024.0 * 1024.0 * 1024.0):F1} ГБ";
        }

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.S)
            {
                // Ctrl+S - Сохранить
                btnSave_Click(sender, e);
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.N)
            {
                // Ctrl+N - Новый файл
                txtFileName.Focus();
                txtFileName.SelectAll();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F5)
            {
                // F5 - Обновить
                RefreshFileList();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Delete && lstFiles.Focused)
            {
                // Delete - Удалить выбранный файл
                btnDelete_Click(sender, e);
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.O)
            {
                // Ctrl+O - Открыть папку
                btnOpenFolder_Click(sender, e);
                e.Handled = true;
            }
        }

        private void lstFiles_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effect = DragDropEffects.Copy;
            else
                e.Effect = DragDropEffects.None;
        }

        private void lstFiles_DragDrop(object sender, DragEventArgs e)
        {
            string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);

            int copiedCount = 0;
            foreach (string file in files)
            {
                try
                {
                    string fileName = Path.GetFileName(file);
                    string destPath = Path.Combine(workingFolder, fileName);

                    // Если файл уже есть, добавляем номер
                    if (File.Exists(destPath))
                    {
                        string nameWithoutExt = Path.GetFileNameWithoutExtension(fileName);
                        string ext = Path.GetExtension(fileName);
                        int counter = 1;
                        do
                        {
                            fileName = $"{nameWithoutExt} ({counter}){ext}";
                            destPath = Path.Combine(workingFolder, fileName);
                            counter++;
                        } while (File.Exists(destPath));
                    }

                    File.Copy(file, destPath);
                    copiedCount++;
                }
                catch { }
            }

            RefreshFileList();
            MessageBox.Show($"Скопировано файлов: {copiedCount} из {files.Length}",
                "Импорт файлов", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        

        private void btnSearch_Click(object sender, EventArgs e)
        {
            string searchText = txtSearch.Text.Trim();
            RefreshFileList(searchText);
        }

        private void btnClearSearch_Click(object sender, EventArgs e)
        {
            txtSearch.Clear();
            RefreshFileList();
        }

        private void txtSearch_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                btnSearch_Click(sender, e);
                e.SuppressKeyPress = true; // чтобы не пищал звук
            }
        }

        private void darkThemeToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (darkThemeToolStripMenuItem.Checked)
                ApplyDarkTheme();
            else
                ApplyLightTheme();

            // Сохраняем выбор
            Properties.Settings.Default.DarkTheme = darkThemeToolStripMenuItem.Checked;
            Properties.Settings.Default.Save();
        }
        private void ApplyDarkTheme()
        {
            // Форма
            this.BackColor = Color.FromArgb(30, 30, 30);
            this.ForeColor = Color.White;

            // MenuStrip
            menuStrip1.BackColor = Color.FromArgb(45, 45, 45);
            menuStrip1.ForeColor = Color.White;

            // StatusStrip
            statusStrip1.BackColor = Color.FromArgb(45, 45, 45);
            statusStrip1.ForeColor = Color.White;

            // TextBox'ы — убираем рамку через BorderStyle
            txtFileName.BackColor = Color.FromArgb(60, 60, 60);
            txtFileName.ForeColor = Color.White;
            txtFileName.BorderStyle = BorderStyle.FixedSingle;

            txtContent.BackColor = Color.FromArgb(60, 60, 60);
            txtContent.ForeColor = Color.White;
            txtContent.BorderStyle = BorderStyle.FixedSingle;

            txtSearch.BackColor = Color.FromArgb(60, 60, 60);
            txtSearch.ForeColor = Color.White;
            txtSearch.BorderStyle = BorderStyle.FixedSingle;

            // ListBox — убираем рамку
            lstFiles.BackColor = Color.FromArgb(60, 60, 60);
            lstFiles.ForeColor = Color.White;
            lstFiles.BorderStyle = BorderStyle.FixedSingle;

            // Кнопки — убираем стандартные рамки
            foreach (Control ctrl in this.Controls)
            {
                if (ctrl is Button btn)
                {
                    btn.BackColor = Color.FromArgb(70, 70, 70);
                    btn.ForeColor = Color.White;
                    btn.FlatStyle = FlatStyle.Flat;
                    btn.FlatAppearance.BorderSize = 1;
                    btn.FlatAppearance.BorderColor = Color.FromArgb(100, 100, 100);
                    btn.TextAlign = ContentAlignment.MiddleCenter;
                    btn.Padding = new Padding(2);          // ← небольшой отступ
                    btn.Margin = new Padding(3);           // ← внешний отступ
                    btn.AutoSize = true;                   // ← кнопка подстроится под текст
                }
            }

            // Label
            lblPath.ForeColor = Color.LightGray;
        }
        private void ApplyLightTheme()
        {
            // Форма
            this.BackColor = SystemColors.Control;
            this.ForeColor = SystemColors.ControlText;

            // MenuStrip
            menuStrip1.BackColor = SystemColors.MenuBar;
            menuStrip1.ForeColor = SystemColors.ControlText;

            // StatusStrip
            statusStrip1.BackColor = SystemColors.Control;
            statusStrip1.ForeColor = SystemColors.ControlText;

            // TextBox'ы
            txtFileName.BackColor = SystemColors.Window;
            txtFileName.ForeColor = SystemColors.WindowText;
            txtContent.BackColor = SystemColors.Window;
            txtContent.ForeColor = SystemColors.WindowText;
            txtSearch.BackColor = SystemColors.Window;
            txtSearch.ForeColor = SystemColors.WindowText;

            // ListBox
            lstFiles.BackColor = SystemColors.Window;
            lstFiles.ForeColor = SystemColors.WindowText;

            // Кнопки
            foreach (Control ctrl in this.Controls)
            {
                if (ctrl is Button btn)
                {
                    btn.BackColor = SystemColors.Control;
                    btn.ForeColor = SystemColors.ControlText;
                    btn.FlatStyle = FlatStyle.Standard;

                }
            }

            // Label
            lblPath.ForeColor = SystemColors.ControlText;
        }

        private void справкаToolStripMenuItem_Click(object sender, EventArgs e)
        {
            HelpForm help = new HelpForm();
            help.ShowDialog(); // ShowDialog - модальное окно, поверх главного
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;           // Отменяем закрытие
                this.Hide();               // Прячем форму
                notifyIcon.Visible = true; // Показываем иконку в трее
                
            }
        }

        private void notifyIcon_DoubleClick(object sender, EventArgs e)
        {
            this.Show();                  // Показываем форму
            this.WindowState = FormWindowState.Normal; // Разворачиваем, если была свёрнута
            notifyIcon.Visible = false;   // Прячем иконку из трея
        }

        private void trayOpenToolStripMenuItem_Click(object sender, EventArgs e)
        {
            notifyIcon_DoubleClick(sender, e);
        }

        private void trayExitToolStripMenuItem_Click(object sender, EventArgs e)
        {
            notifyIcon.Visible = false;
            Application.Exit();
        }

        private void notifyIcon_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                this.Show();
                this.WindowState = FormWindowState.Normal;
                notifyIcon.Visible = false;
            }
        }

        private void оПрограммеToolStripMenuItem_Click(object sender, EventArgs e)
        {
            MessageBox.Show(
    "SimpleFileManager v1.0\n\n" +
    "Учебный файловый менеджер.\n" +
    "Создан для практики WinForms.\n\n" +
    "Разработчик: Олег Житниковский\n" +
    "GitHub: github.com/olebaster\n\n" +
    "© 2026",
    "О программе",
    MessageBoxButtons.OK,
    MessageBoxIcon.Information);
        }
    }


}
