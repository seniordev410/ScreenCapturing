using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using System.Threading.Tasks;

namespace ScreenCapturing
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            WindowManager.AllWindows.Add(this);
        }

        private void OnButtonClick(object sender, RoutedEventArgs e)
        {
            this.Hide();
            Task.Run(async () =>
            {
                await Task.Delay(200);
                Dispatcher.UIThread.Post(() =>
                {
                    var win = new ScreenRect();
                    win.Show();
                    WindowManager.AllWindows.Add(win);
                });
            });
        }
    }
}