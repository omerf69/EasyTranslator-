using System.Windows;
using EasyTranslator.Services;

namespace EasyTranslator.Views
{
    public partial class DeepLSettingsWindow : Window
    {
        public DeepLSettingsWindow()
        {
            InitializeComponent();

            // Mevcut ayarları yükle
            TxtDeepLApiKey.Text = SettingsService.Current.DeepLApiKey;
            TxtGeminiApiKey.Text = SettingsService.Current.GeminiApiKey;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            string deepLKey = TxtDeepLApiKey.Text?.Trim() ?? string.Empty;
            string geminiKey = TxtGeminiApiKey.Text?.Trim() ?? string.Empty;

            SettingsService.SetDeepLApiKey(deepLKey);
            SettingsService.SetGeminiApiKey(geminiKey);

            // Ayarları kaydettikten sonra açıkta hangisi varsa ona geç
            if (!string.IsNullOrWhiteSpace(geminiKey))
                SettingsService.SetEngine(TranslatorEngine.Gemini);
            else if (!string.IsNullOrWhiteSpace(deepLKey))
                SettingsService.SetEngine(TranslatorEngine.DeepL);

            // Kısa gecikmeyle kapat
            var timer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = System.TimeSpan.FromMilliseconds(400)
            };
            timer.Tick += (s, args) => { timer.Stop(); Close(); };
            timer.Start();
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
