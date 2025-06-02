using IQStorm.WPFClient.ViewModels;
using System.Windows.Controls;

namespace IQStorm.WPFClient.Views
{
    /// <summary>
    /// Логика взаимодействия для LoginPage.xaml
    /// </summary>
    public partial class LoginPage : Page
    {
        public LoginPage()
        {
            InitializeComponent();

            var viewModel = new LoginViewModel();

            viewModel.OnLoginSuccess = NavigateToMain;

            PasswordBox.PasswordChanged += (s, e) =>
            {
                viewModel.Password = PasswordBox.Password;
            };

            DataContext = viewModel;
        }

        // переход на MainPage
        private void NavigateToMain()
        {
            NavigationService?.Navigate(new MainPage());
        }
    }
}
