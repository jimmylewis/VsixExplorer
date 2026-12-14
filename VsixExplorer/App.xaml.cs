using System.Windows;
using VsixExplorer.ViewModels;

namespace VsixExplorer
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var window = new MainWindow();
            window.Show();
            OpenStartupPackage((MainViewModel)window.DataContext, e.Args);
        }

        internal static void OpenStartupPackage(MainViewModel viewModel, string[] args)
        {
            if (args.Length > 0)
                viewModel.OpenPackage(args[0]);
        }
    }

}
