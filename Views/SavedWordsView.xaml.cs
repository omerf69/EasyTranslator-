using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using Microsoft.Data.Sqlite;

namespace EasyTranslator.Views
{
    public class SavedWord
    {
        public int Id { get; set; }
        public string OriginalText { get; set; } = string.Empty;
        public string TranslatedText { get; set; } = string.Empty;
        public string SaveDate { get; set; } = string.Empty;
    }

    public partial class SavedWordsView : Window
    {
        private List<SavedWord> _allWords = new();
        private readonly string _dbPath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "translations.db");

        public SavedWordsView()
        {
            InitializeComponent();
            LoadWords();
        }

        private void LoadWords()
        {
            _allWords.Clear();

            if (!File.Exists(_dbPath))
            {
                TxtCount.Text = "Henüz kayıtlı kelime yok.";
                return;
            }

            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();

            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                CREATE TABLE IF NOT EXISTS SavedWords (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    OriginalText TEXT NOT NULL,
                    TranslatedText TEXT NOT NULL,
                    SaveDate TEXT NOT NULL
                );
                SELECT Id, OriginalText, TranslatedText, SaveDate
                FROM SavedWords
                ORDER BY Id DESC;";

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                _allWords.Add(new SavedWord
                {
                    Id = reader.GetInt32(0),
                    OriginalText = reader.GetString(1),
                    TranslatedText = reader.GetString(2),
                    SaveDate = reader.GetString(3)
                });
            }

            ApplyFilter(TxtSearch?.Text ?? string.Empty);
        }

        private void ApplyFilter(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                LstWords.ItemsSource = _allWords;
            }
            else
            {
                string lower = query.ToLower();
                LstWords.ItemsSource = _allWords.FindAll(w =>
                    w.OriginalText.ToLower().Contains(lower) ||
                    w.TranslatedText.ToLower().Contains(lower));
            }

            int count = ((List<SavedWord>)LstWords.ItemsSource).Count;
            TxtCount.Text = $"{count} kelime";
        }

        private void TxtSearch_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            ApplyFilter(TxtSearch.Text);
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (LstWords.SelectedItem is not SavedWord selected) return;

            var result = System.Windows.MessageBox.Show(
                $"Bu kayıt silinsin mi?\n\n\"{selected.OriginalText}\" → \"{selected.TranslatedText}\"",
                "Silmeyi Onayla",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes) return;

            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();
            var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM SavedWords WHERE Id = $id;";
            cmd.Parameters.AddWithValue("$id", selected.Id);
            cmd.ExecuteNonQuery();

            LoadWords();
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
