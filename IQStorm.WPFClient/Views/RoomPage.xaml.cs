using IQStorm.Shared.DTO;
using IQStorm.Shared.Messages;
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
    /// Логика взаимодействия для RoomPage.xaml
    /// </summary>
    public partial class RoomPage : Page
    {
        public RoomPage()
        {
            InitializeComponent();

            var viewModel = new RoomViewModel();

            viewModel.OnExitRoom = NavigateToMain;
            viewModel.OnMultipleChoiseQuestionReceived = NavigateToMultipleChoiseQuestion;
            viewModel.OnTextInputQuestionReceived = NavigateToTextInputQuestion;

            DataContext = viewModel;
        }

        // переход на MainPage
        private void NavigateToMain()
        {
            NavigationService?.Navigate(new MainPage());
        }

        private void NavigateToMultipleChoiseQuestion(MultipleChoiseQuestionDTO questionDTO)
        {
            

            NavigationService?.Navigate(new MultipleChoiseQuestionPage(questionDTO));
        }

        private void NavigateToTextInputQuestion(TextInputQuestionDTO questionDTO)
        {


            NavigationService?.Navigate(new TextInputQuestionPage(questionDTO));
        }
    }
}
