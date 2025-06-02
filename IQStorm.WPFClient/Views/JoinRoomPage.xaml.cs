using IQStorm.Shared.DTO;
using IQStorm.Shared.Models;
using IQStorm.WPFClient.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace IQStorm.WPFClient.Views
{
    /// <summary>
    /// Логика взаимодействия для JoinRoomPage.xaml
    /// </summary>
    public partial class JoinRoomPage : Page
    {
        private MainPageRoomDTO _roomDTO;

        public JoinRoomPage(MainPageRoomDTO roomDTO)
        {
            InitializeComponent();

            _roomDTO = roomDTO;

            var viewModel = new JoinRoomViewModel(roomDTO);

            viewModel.OnCancel = NavigateToMain;
            viewModel.OnRoomJoinedSuccessfully = NavigateToRoomPage;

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
