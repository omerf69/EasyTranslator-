using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using EasyTranslator.Services;
using EasyTranslator.Views;
using Microsoft.Data.Sqlite;

namespace EasyTranslator
{
    public class SavedWordItem
    {
        public int Id { get; set; }
        public string OriginalText { get; set; } = string.Empty;
        public string TranslatedText { get; set; } = string.Empty;
        public string SaveDate { get; set; } = string.Empty;
    }

    public partial class MainWindow : Window
    {
        [DllImport("user32.dll")]
        private static extern bool AddClipboardFormatListener(IntPtr hwnd);

        [DllImport("user32.dll")]
        private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetCursorPos(out POINT lpPoint);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int X; public int Y; }

        private const int WM_CLIPBOARDUPDATE = 0x031D;
        private HwndSource? _hwndSource;
        private PopupView? _currentPopup;
        private string _lastClipboardText = string.Empty;

        private readonly string _dbPath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "translations.db");

        private List<SavedWordItem> _allWords = new();

        // Popup'tan kaydetme yapıldığında listeyi yenilesin
        public static event EventHandler? WordSaved;

        public MainWindow()
        {
            InitializeComponent();
            WordSaved += (s, e) => Dispatcher.Invoke(LoadWords);
            Loaded += (s, e) =>
            {
                RegisterClipboardListener();
                LoadWords();
                StartPulseAnimation();
                UpdateEngineLabel();
            };
            // Pencere kapandığında uygulamasıyı tamamen sonlandır
            Closing += (s, e) => System.Windows.Application.Current.Shutdown();
        }

        // ── Clipboard ────────────────────────────────────────────────

        public void RegisterClipboardListener()
        {
            IntPtr handle = new WindowInteropHelper(this).Handle;
            _hwndSource = HwndSource.FromHwnd(handle);
            _hwndSource?.AddHook(HwndHook);
            AddClipboardFormatListener(handle);
        }

        private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_CLIPBOARDUPDATE)
                HandleClipboardChange();
            return IntPtr.Zero;
        }

        private void HandleClipboardChange()
        {
            try
            {
                if (!System.Windows.Clipboard.ContainsText()) return;

                string text = System.Windows.Clipboard.GetText().Trim();
                if (string.IsNullOrWhiteSpace(text) || text == _lastClipboardText) return;

                _lastClipboardText = text;

                Dispatcher.Invoke(() =>
                {
                    TxtLastCopied.Text = $"Son kopyalama: {DateTime.Now:HH:mm}";
                });

                GetCursorPos(out POINT mousePos);

                if (_currentPopup != null && _currentPopup.IsLoaded)
                    _currentPopup.Close();

                _currentPopup = new PopupView(text);

                double screenWidth = SystemParameters.PrimaryScreenWidth;
                double screenHeight = SystemParameters.PrimaryScreenHeight;

                double left = mousePos.X + 15;
                double top = mousePos.Y + 15;

                if (left + 340 > screenWidth) left = screenWidth - 350;
                if (top + 200 > screenHeight) top = mousePos.Y - 210;

                _currentPopup.Left = left;
                _currentPopup.Top = top;
                _currentPopup.Show();
            }
            catch (Exception ex)
            {
                File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "error.log"), "Clipboard Error: " + ex.Message + "\n" + ex.StackTrace);
            }
        }

        // ── Pulse Animasyonu ─────────────────────────────────────────

        private void StartPulseAnimation()
        {
            var scaleAnim = new DoubleAnimationUsingKeyFrames
            {
                RepeatBehavior = RepeatBehavior.Forever,
                Duration = new Duration(TimeSpan.FromSeconds(2))
            };
            scaleAnim.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            scaleAnim.KeyFrames.Add(new EasingDoubleKeyFrame(2.2, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.8))));
            scaleAnim.KeyFrames.Add(new EasingDoubleKeyFrame(2.2, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1.0))));
            scaleAnim.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(2.0))));

            var opacityAnim = new DoubleAnimationUsingKeyFrames
            {
                RepeatBehavior = RepeatBehavior.Forever,
                Duration = new Duration(TimeSpan.FromSeconds(2))
            };
            opacityAnim.KeyFrames.Add(new EasingDoubleKeyFrame(0.8, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            opacityAnim.KeyFrames.Add(new EasingDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1.0))));
            opacityAnim.KeyFrames.Add(new EasingDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(2.0))));

            PulseRing.RenderTransform.BeginAnimation(ScaleTransform.ScaleXProperty, scaleAnim);
            PulseRing.RenderTransform.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnim);
            PulseRing.BeginAnimation(OpacityProperty, opacityAnim);
        }

        // ── Veritabanı ───────────────────────────────────────────────

        public void LoadWords(string filter = "")
        {
            _allWords.Clear();

            EnsureDatabase();

            using var conn = new SqliteConnection($"Data Source={_dbPath}");
            conn.Open();
            var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT Id, OriginalText, TranslatedText, SaveDate
                FROM SavedWords ORDER BY Id DESC;";

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                _allWords.Add(new SavedWordItem
                {
                    Id = reader.GetInt32(0),
                    OriginalText = reader.GetString(1),
                    TranslatedText = reader.GetString(2),
                    SaveDate = reader.GetString(3)
                });
            }

            ApplyFilter(filter);
            UpdateStats();
        }

        private void EnsureDatabase()
        {
            using var conn = new SqliteConnection($"Data Source={_dbPath}");
            conn.Open();
            var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                CREATE TABLE IF NOT EXISTS SavedWords (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    OriginalText TEXT NOT NULL,
                    TranslatedText TEXT NOT NULL,
                    SaveDate TEXT NOT NULL
                );";
            cmd.ExecuteNonQuery();
        }

        private void ApplyFilter(string query)
        {
            List<SavedWordItem> filtered;
            if (string.IsNullOrWhiteSpace(query))
                filtered = new List<SavedWordItem>(_allWords); // Yeni referans → WPF güncellenir
            else
            {
                string lower = query.ToLower();
                filtered = _allWords.FindAll(w =>
                    w.OriginalText.ToLower().Contains(lower) ||
                    w.TranslatedText.ToLower().Contains(lower));
            }

            LstWords.ItemsSource = null; // Önce sıfırla, sonra ata
            LstWords.ItemsSource = filtered;
            TxtCount.Text = $"{filtered.Count} kelime gösteriliyor";
        }

        private void UpdateStats()
        {
            TxtTotalCount.Text = _allWords.Count.ToString();

            string today = DateTime.Now.ToString("yyyy-MM-dd");
            int todayCount = _allWords.FindAll(w => w.SaveDate.StartsWith(today)).Count;
            TxtTodayCount.Text = todayCount.ToString();
        }

        // ── Event Handlers ──────────────────────────────────────────

        private void TxtSearch_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            ApplyFilter(TxtSearch.Text);
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            LoadWords(TxtSearch.Text);
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (LstWords.SelectedItem is not SavedWordItem selected) return;

            var result = System.Windows.MessageBox.Show(
                $"Bu kayıt silinsin mi?\n\n\"{selected.OriginalText}\" → \"{selected.TranslatedText}\"",
                "Silmeyi Onayla", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes) return;

            using var conn = new SqliteConnection($"Data Source={_dbPath}");
            conn.Open();
            var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM SavedWords WHERE Id = $id;";
            cmd.Parameters.AddWithValue("$id", selected.Id);
            cmd.ExecuteNonQuery();

            LoadWords(TxtSearch.Text);
        }

        private void BtnClearAll_Click(object sender, RoutedEventArgs e)
        {
            if (_allWords.Count == 0) return;

            var result = System.Windows.MessageBox.Show(
                $"Tüm {_allWords.Count} kayıt silinsin mi? Bu işlem geri alınamaz.",
                "Tümünü Sil", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            using var conn = new SqliteConnection($"Data Source={_dbPath}");
            conn.Open();
            var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM SavedWords;";
            cmd.ExecuteNonQuery();

            LoadWords();
        }

        // ── Motor Seçim Butonları ──────────────────────────────────────────

        private void EngineBadge_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            // Google ↔ DeepL ↔ Gemini toggle
            var newEngine = SettingsService.Current.SelectedEngine == TranslatorEngine.Google ? TranslatorEngine.DeepL :
                            SettingsService.Current.SelectedEngine == TranslatorEngine.DeepL ? TranslatorEngine.Gemini : TranslatorEngine.Google;

            SettingsService.SetEngine(newEngine);
            UpdateEngineLabel();
        }

        private void BtnDeepLSettings_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new DeepLSettingsWindow();
            dlg.Owner = this;
            dlg.ShowDialog();
            UpdateEngineLabel();
        }

        private void UpdateEngineLabel()
        {
            bool isGoogle = SettingsService.Current.SelectedEngine == TranslatorEngine.Google;
            bool isDeepL = SettingsService.Current.SelectedEngine == TranslatorEngine.DeepL;

            if (isGoogle)
            {
                TxtEngineIcon.Text = "G";
                TxtEngineIcon.Foreground = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString("#4FC3F7")!;
                TxtActiveEngine.Text = "Google";
                EngineBadgeBg.ToolTip = "Google Translate kullanılıyor. Değiştirmek için tıklayın.";
            }
            else if (isDeepL)
            {
                TxtEngineIcon.Text = "🔵";
                TxtEngineIcon.Foreground = System.Windows.Media.Brushes.White;
                TxtActiveEngine.Text = "DeepL";
                EngineBadgeBg.ToolTip = "DeepL kullanılıyor. Değiştirmek için tıklayın.";
            }
            else
            {
                TxtEngineIcon.Text = "✨";
                TxtEngineIcon.Foreground = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString("#F472B6")!;
                TxtActiveEngine.Text = "Gemini";
                EngineBadgeBg.ToolTip = "Gemini AI kullanılıyor. Değiştirmek için tıklayın.";
            }
        }

        // ── Statik tetikleyici ───────────────────────────────────────

        public static void NotifyWordSaved()
        {
            WordSaved?.Invoke(null, EventArgs.Empty);
        }

        protected override void OnClosed(EventArgs e)
        {
            if (_hwndSource != null)
            {
                RemoveClipboardFormatListener(_hwndSource.Handle);
                _hwndSource.RemoveHook(HwndHook);
            }
            base.OnClosed(e);
        }
    }
}