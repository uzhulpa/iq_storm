using IQStorm.WPFClient.ViewModels;
using System.Windows.Controls;

namespace IQStorm.WPFClient.Views
{
    /// <summary>
    /// Логика взаимодействия для ServerConnectionPage.xaml
    /// </summary>
    public partial class ServerConnectionPage : Page
    {
        public ServerConnectionPage()
        {
            InitializeComponent();

            var viewModel = new ServerConnectionViewModel();
            viewModel.OnConnectedSuccessfully = NavigateToLogin;
            DataContext = viewModel;
        }

        private void NavigateToLogin()
        {
            // Переход на LoginPage
            NavigationService?.Navigate(new LoginPage());
        }
    }
}
