using IQStorm.Shared.DTO;
using IQStorm.WPFClient.ViewModels;
using System.Windows.Controls;

namespace IQStorm.WPFClient.Views
{
    /// <summary>
    /// Логика взаимодействия для MainPage.xaml
    /// </summary>
    public partial class MainPage : Page
    {
        public MainPage()
        {
            InitializeComponent();

            var viewModel = new MainViewModel();
            viewModel.OnJoinRoomRequested = NavigateToJoinRoom;
            viewModel.OnCreateRoomRequested = NavigateToCreateRoom;
            DataContext = viewModel;
        }

        private void NavigateToJoinRoom(MainPageRoomDTO roomDTO)
        {
            NavigationService?.Navigate(new JoinRoomPage(roomDTO));
        }

        private void NavigateToCreateRoom()
        {
            NavigationService?.Navigate(new CreateRoomPage());
        }
    }
}
