using System.Windows;
using System.Threading.Tasks;

namespace EasyTranslator
{
    public partial class App : System.Windows.Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // UI Thread Hataları
            this.DispatcherUnhandledException += (s, ev) =>
            {
                System.Windows.MessageBox.Show($"Beklenmedik Hata Oluştu:\n\n{ev.Exception.Message}\n\nUygulama çalışmaya devam edecek.", 
                    "Hata Yakalandı", MessageBoxButton.OK, MessageBoxImage.Error);
                ev.Handled = true; // Uygulamanın çökmesini engelle
            };

            // Arka Plan Görev Hataları
            TaskScheduler.UnobservedTaskException += (s, ev) =>
            {
                ev.SetObserved(); // Çökmeyi engelle
            };

            var mainWindow = new MainWindow();
            mainWindow.Show();
        }
    }
}
