using IQStorm.WPFClient.ViewModels;
using System.Windows.Controls;

namespace IQStorm.WPFClient.Views
{
    /// <summary>
    /// Логика взаимодействия для CreateRoomPage.xaml
    /// </summary>
    public partial class CreateRoomPage : Page
    {
        public CreateRoomPage()
        {
            InitializeComponent();

            var viewModel = new CreateRoomViewModel();

            viewModel.OnCancel = NavigateToMain;
            viewModel.OnRoomCreatedSuccessfully = NavigateToRoomPage;

            PasswordBox.PasswordChanged += (s, e) =>
            {
                viewModel.RoomPassword = PasswordBox.Password;
            };

            DataContext = viewModel;
        }

        private void NavigateToMain()
        {
            NavigationService?.Navigate(new MainPage());
        }

        private void NavigateToRoomPage()
        {
            NavigationService?.Navigate(new RoomPage());
        }
    }
}
