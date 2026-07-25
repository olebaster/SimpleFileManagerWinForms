using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SimpleFileManagerWinForms
{
    public partial class HelpForm : Form
    {
        public HelpForm()
        {
            InitializeComponent();

            rtbHelp.Text = @"СПРАВКА SimpleFileManager

ОСНОВНЫЕ ОПЕРАЦИИ:
• Создать - создаёт новый файл с именем из верхнего поля
• Сохранить - сохраняет содержимое в файл с текущим именем
• Переименовать - изменяет имя выбранного файла
• Удалить - удаляет выбранный файл

ГОРЯЧИЕ КЛАВИШИ:
• Ctrl+S - сохранить файл
• Ctrl+N - новое имя файла (фокус на поле)
• Ctrl+O - открыть папку в проводнике
• F5 - обновить список файлов
• Delete - удалить выбранный файл

DRAG & DROP:
Перетащите файлы из проводника прямо в список -
они автоматически скопируются в рабочую папку.

ДВОЙНОЙ КЛИК по файлу открывает его в Блокноте.

ПРАВЫЙ КЛИК по файлу открывает контекстное меню:
• Открыть - открыть в Блокноте
• Переименовать - фокус на поле имени
• Удалить - удалить файл

СТРОКА СОСТОЯНИЯ показывает:
• Количество файлов в папке
• Общий размер всех файлов
• Размер и дату изменения выбранного файла

ПРИЯТНОЙ РАБОТЫ!
made by Oleg 😎";

            // Выделяем заголовки жирным (опционально, можешь пропустить)
            HighlightHeaders();
        }

        private void HighlightHeaders()
        {
            string[] headers = { "ОСНОВНЫЕ ОПЕРАЦИИ:", "ГОРЯЧИЕ КЛАВИШИ:", "DRAG & DROP:", "ДВОЙНОЙ КЛИК:", "ПРАВЫЙ КЛИК:", "СТРОКА СОСТОЯНИЯ:", "ПРИЯТНОЙ РАБОТЫ!" };

            foreach (string header in headers)
            {
                int index = rtbHelp.Text.IndexOf(header);
                if (index >= 0)
                {
                    rtbHelp.Select(index, header.Length);
                    rtbHelp.SelectionFont = new Font(rtbHelp.Font, FontStyle.Bold);
                }
            }
        }
    }
}
