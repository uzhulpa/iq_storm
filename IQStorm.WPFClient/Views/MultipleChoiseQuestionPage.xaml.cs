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
    /// Логика взаимодействия для MultipleChoiseQuestionPage.xaml
    /// </summary>
    public partial class MultipleChoiseQuestionPage : Page
    {
        private readonly MultipleChoiseQuestionViewModel _viewModel;
        public MultipleChoiseQuestionPage(MultipleChoiseQuestionDTO questionDTO)
        {
            InitializeComponent();

            _viewModel = new MultipleChoiseQuestionViewModel(questionDTO);

            _viewModel.OnQuizFinished = NavigateToResultsPage;
            _viewModel.OnMultipleChoiseQuestionReceived = UpdateQuestion;
            _viewModel.OnTextInputQuestionReceived = NavigateToTextInputQuestion;

            DataContext = _viewModel;
        }

        private void NavigateToResultsPage()
        {
            //NavigationService?.Navigate(new ResultsPage());
        }

        private void UpdateQuestion(MultipleChoiseQuestionDTO questionDTO)
        {
            _viewModel.UpdateQuestion(questionDTO);
        }

        private void NavigateToTextInputQuestion(TextInputQuestionDTO questionDTO)
        {


            NavigationService?.Navigate(new TextInputQuestionPage(questionDTO));
        }
    }
}
