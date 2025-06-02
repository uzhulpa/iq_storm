using IQStorm.Shared.DTO;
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
    /// Логика взаимодействия для TextInputQuestionPage.xaml
    /// </summary>
    public partial class TextInputQuestionPage : Page
    {
        private readonly MultipleChoiseQuestionViewModel _viewModel;

        public TextInputQuestionPage(TextInputQuestionDTO questionDTO)
        {
            InitializeComponent();

            var viewModel = new TextInputQuestionViewModel(questionDTO);

            _viewModel.OnQuizFinished = NavigateToResultsPage;
            _viewModel.OnMultipleChoiseQuestionReceived = NavigateToMultipleChoiseQuestion;
            _viewModel.OnTextInputQuestionReceived = NavigateToTextInputQuestion;

            DataContext = _viewModel;
        }

        private void NavigateToResultsPage()
        {
            //NavigationService?.Navigate(new ResultsPage());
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
