using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using WpfColor = System.Windows.Media.Color;
using WpfColorConverter = System.Windows.Media.ColorConverter;
using EasyTranslator.Services;
using Microsoft.Data.Sqlite;

namespace EasyTranslator.Views
{
    public partial class PopupView : Window
    {
        private readonly string _originalText;
        private string _translatedText = string.Empty;
        private readonly TranslationService _translationService;
        private bool _isClosing = false;

        private readonly string _dbPath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "translations.db");

        // Chip renkleri — her kelime türü farklı renk alır
        private static readonly string[] ChipColors =
        {
            "#EEF2FF", "#F0FFF4", "#FFF5F5", "#FFFAF0", "#F0F4FF", "#FEF9C3"
        };
        private static readonly string[] ChipTextColors =
        {
            "#5B6FD6", "#38A169", "#E53E3E", "#C05621", "#667EEA", "#92400E"
        };

        public PopupView(string text)
        {
            InitializeComponent();
            _originalText = text;
            _translationService = new TranslationService();

            TxtOriginal.Text = text.Length > 80 ? text.Substring(0, 80) + "…" : text;
            TxtTranslated.Text = "Çevriliyor…";

            Loaded += PopupView_Loaded;

            // Mevcut seçili motoru UI'ya yansıt
            UpdateEngineUI(SettingsService.Current.SelectedEngine, triggerTranslate: false);

        }

        private async void PopupView_Loaded(object sender, RoutedEventArgs e)
        {
            await DoTranslateAsync(SettingsService.Current.SelectedEngine);
        }

        // ─── Motor Seçimi Butonları ───────────────────────────────────────

        private async void BtnGoogle_Click(object sender, RoutedEventArgs e)
        {
            if (SettingsService.Current.SelectedEngine == TranslatorEngine.Google) return;
            SettingsService.SetEngine(TranslatorEngine.Google);
            UpdateEngineUI(TranslatorEngine.Google, triggerTranslate: true);
            await DoTranslateAsync(TranslatorEngine.Google);
        }

        private async void BtnDeepL_Click(object sender, RoutedEventArgs e)
        {
            if (SettingsService.Current.SelectedEngine == TranslatorEngine.DeepL) return;
            SettingsService.SetEngine(TranslatorEngine.DeepL);
            UpdateEngineUI(TranslatorEngine.DeepL, triggerTranslate: true);

            // API key yoksa uyarı ver
            if (string.IsNullOrWhiteSpace(SettingsService.Current.DeepLApiKey))
            {
                TxtTranslated.Text = "⚠ DeepL API anahtarı eksik. Lütfen ayarlardan girin.";
                return;
            }

            await DoTranslateAsync(TranslatorEngine.DeepL);
        }

        private async void BtnGemini_Click(object sender, RoutedEventArgs e)
        {
            if (SettingsService.Current.SelectedEngine == TranslatorEngine.Gemini) return;
            SettingsService.SetEngine(TranslatorEngine.Gemini);
            UpdateEngineUI(TranslatorEngine.Gemini, triggerTranslate: true);

            // API key yoksa uyarı ver
            if (string.IsNullOrWhiteSpace(SettingsService.Current.GeminiApiKey))
            {
                TxtTranslated.Text = "⚠ Gemini API anahtarı eksik. Lütfen ayarlardan girin.";
                return;
            }

            await DoTranslateAsync(TranslatorEngine.Gemini);
        }

        // ─── Çeviri ──────────────────────────────────────────────────────

        private async System.Threading.Tasks.Task DoTranslateAsync(TranslatorEngine engine)
        {
            // Loading animasyonu başlat
            TxtTranslated.Text = engine == TranslatorEngine.Gemini ? "Gemini inceliyor…" : (engine == TranslatorEngine.DeepL ? "DeepL çeviriyor…" : "Google çeviriyor…");
            PnlDefinitions.Visibility = Visibility.Collapsed;
            PnlWordMapping.Visibility = Visibility.Collapsed;
            PnlGroups.Children.Clear();
            WrapMappings.Children.Clear();
            ShowLoadingBar();

            var result = await _translationService.TranslateAsync(_originalText, "tr", engine);

            HideLoadingBar();
            _translatedText = result.MainTranslation;
            TxtTranslated.Text = result.MainTranslation;

            // Alternatif anlamlar varsa göster
            if (result.Definitions.Count > 0)
            {
                BuildDefinitionsUI(result.Definitions);
                PnlDefinitions.Visibility = Visibility.Visible;
            }

            // Kelime eşleştirmeleri varsa göster (Gemini)
            if (result.WordMappings.Count > 0)
            {
                BuildWordMappingsUI(result.WordMappings);
                PnlWordMapping.Visibility = Visibility.Visible;
            }
        }

        // ─── UI Güncelleme ────────────────────────────────────────────────

        private void UpdateEngineUI(TranslatorEngine engine, bool triggerTranslate)
        {
            bool isGoogle = engine == TranslatorEngine.Google;
            bool isDeepL = engine == TranslatorEngine.DeepL;
            bool isGemini = engine == TranslatorEngine.Gemini;

            BtnGoogle.Background = isGoogle ? new SolidColorBrush(Colors.White) : new SolidColorBrush(Colors.Transparent);
            BtnDeepL.Background = isDeepL ? new SolidColorBrush((WpfColor)WpfColorConverter.ConvertFromString("#33FFFFFF")!) : new SolidColorBrush(Colors.Transparent);
            BtnGemini.Background = isGemini ? new SolidColorBrush((WpfColor)WpfColorConverter.ConvertFromString("#33FFFFFF")!) : new SolidColorBrush(Colors.Transparent);

            TxtEngineBadge.Text = isGoogle ? "Google" : (isDeepL ? "DeepL" : "Gemini");

            if (isGoogle)
            {
                GradStop1.Color = (WpfColor)WpfColorConverter.ConvertFromString("#1A2980")!;
                GradStop2.Color = (WpfColor)WpfColorConverter.ConvertFromString("#26D0CE")!;
                LoadGrad1.Color = (WpfColor)WpfColorConverter.ConvertFromString("#1A2980")!;
                LoadGrad2.Color = (WpfColor)WpfColorConverter.ConvertFromString("#26D0CE")!;
            }
            else if (isDeepL)
            {
                GradStop1.Color = (WpfColor)WpfColorConverter.ConvertFromString("#0F1923")!;
                GradStop2.Color = (WpfColor)WpfColorConverter.ConvertFromString("#0F66B8")!;
                LoadGrad1.Color = (WpfColor)WpfColorConverter.ConvertFromString("#0F1923")!;
                LoadGrad2.Color = (WpfColor)WpfColorConverter.ConvertFromString("#0F66B8")!;
            }
            else // Gemini (Gradient colors for Gemini AI)
            {
                GradStop1.Color = (WpfColor)WpfColorConverter.ConvertFromString("#312E81")!;
                GradStop2.Color = (WpfColor)WpfColorConverter.ConvertFromString("#A21CAF")!;
                LoadGrad1.Color = (WpfColor)WpfColorConverter.ConvertFromString("#312E81")!;
                LoadGrad2.Color = (WpfColor)WpfColorConverter.ConvertFromString("#A21CAF")!;
            }
        }

        // ─── Loading Bar ─────────────────────────────────────────────────

        private void ShowLoadingBar()
        {
            LoadingBar.Visibility = Visibility.Visible;
            var anim = new DoubleAnimation(0, 1, new Duration(TimeSpan.FromMilliseconds(1200)))
            {
                RepeatBehavior = RepeatBehavior.Forever,
                AutoReverse = true,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            LoadingScale.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
        }

        private void HideLoadingBar()
        {
            LoadingScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            LoadingBar.Visibility = Visibility.Collapsed;
        }

        // ─── Anlam Baloncukları ───────────────────────────────────────────

        private void BuildDefinitionsUI(List<MeaningGroup> definitions)
        {
            PnlGroups.Children.Clear();
            int colorIndex = 0;

            foreach (var group in definitions)
            {
                // Kelime türü etiketi
                var posLabel = new TextBlock
                {
                    Text = group.PartOfSpeech.ToUpper(),
                    FontSize = 9,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = new SolidColorBrush(
                        (WpfColor)WpfColorConverter.ConvertFromString(ChipTextColors[colorIndex % ChipTextColors.Length])!),
                    Margin = new Thickness(0, 0, 0, 4)
                };
                PnlGroups.Children.Add(posLabel);

                // Anlamları yan yana chips olarak göster
                var wrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };

                foreach (var meaning in group.Meanings)
                {
                    string bg = ChipColors[colorIndex % ChipColors.Length];
                    string fg = ChipTextColors[colorIndex % ChipTextColors.Length];

                    var chip = new Border
                    {
                        Background = new SolidColorBrush(
                            (WpfColor)WpfColorConverter.ConvertFromString(bg)!),
                        CornerRadius = new CornerRadius(20),
                        Padding = new Thickness(10, 4, 10, 4),
                        Margin = new Thickness(0, 0, 6, 6)
                    };

                    chip.Child = new TextBlock
                    {
                        Text = meaning,
                        FontSize = 12,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = new SolidColorBrush(
                            (WpfColor)WpfColorConverter.ConvertFromString(fg)!)
                    };

                    wrap.Children.Add(chip);
                }

                PnlGroups.Children.Add(wrap);
                colorIndex++;
            }
        }

        private void BuildWordMappingsUI(List<WordMap> mappings)
        {
            WrapMappings.Children.Clear();
            int colorIndex = 0;

            foreach (var map in mappings)
            {
                string bg = ChipColors[colorIndex % ChipColors.Length];
                string fg = ChipTextColors[colorIndex % ChipTextColors.Length];

                var border = new Border
                {
                    Background = new SolidColorBrush((WpfColor)WpfColorConverter.ConvertFromString(bg)!),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(8, 4, 8, 4),
                    Margin = new Thickness(0, 0, 6, 6)
                };

                var textBlock = new TextBlock
                {
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold
                };
                
                textBlock.Inlines.Add(new System.Windows.Documents.Run { Text = map.Source, Foreground = new SolidColorBrush(Colors.DimGray) });
                textBlock.Inlines.Add(new System.Windows.Documents.Run { Text = " → ", Foreground = new SolidColorBrush(Colors.Gray) });
                textBlock.Inlines.Add(new System.Windows.Documents.Run { Text = map.Target, Foreground = new SolidColorBrush((WpfColor)WpfColorConverter.ConvertFromString(fg)!) });

                border.Child = textBlock;
                WrapMappings.Children.Add(border);

                colorIndex++;
            }
        }

        // ─── Sürükleme (Drag & Move) ──────────────────────────────────────

        private void HeaderBar_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
                this.DragMove();
        }

        // ─── Window Events ────────────────────────────────────────────────

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            _isClosing = true;
            base.OnClosing(e);
        }

        private void Window_Deactivated(object sender, EventArgs e)
        {
            try
            {
                if (!_isClosing) this.Close();
            }
            catch { }
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!_isClosing) this.Close();
            }
            catch { }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using var conn = new SqliteConnection($"Data Source={_dbPath}");
                conn.Open();

                conn.CreateCommand().Let(cmd =>
                {
                    cmd.CommandText = @"
                        CREATE TABLE IF NOT EXISTS SavedWords (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            OriginalText TEXT NOT NULL,
                            TranslatedText TEXT NOT NULL,
                            SaveDate TEXT NOT NULL);";
                    cmd.ExecuteNonQuery();
                });

                var insertCmd = conn.CreateCommand();
                insertCmd.CommandText = "INSERT INTO SavedWords (OriginalText, TranslatedText, SaveDate) VALUES ($o,$t,$d);";
                insertCmd.Parameters.AddWithValue("$o", _originalText);
                insertCmd.Parameters.AddWithValue("$t", _translatedText);
                insertCmd.Parameters.AddWithValue("$d", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                insertCmd.ExecuteNonQuery();

                MainWindow.NotifyWordSaved();
                _isClosing = true;
                this.Close();
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Kaydetme hatası: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    // Tek satır yardımcı extension
    internal static class SqlExt
    {
        internal static T Let<T>(this T obj, Action<T> action) { action(obj); return obj; }
    }
}
