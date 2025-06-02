using IQStorm.WPFClient.Views;
using System.Windows;

namespace IQStorm.WPFClient
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            // Навигация на ServerConnectionPage
            MainFrame.Navigate(new ServerConnectionPage());
        }
    }
}