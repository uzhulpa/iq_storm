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
    /// Логика взаимодействия для ResultsPage.xaml
    /// </summary>
    public partial class ResultsPage : Page
    {
        public ResultsPage()
        {
            InitializeComponent();

            var viewModel = new ResultsViewModel();

            viewModel.OnExitRoom = NavigateToMain;

            DataContext = viewModel;
        }

        // переход на MainPage
        private void NavigateToMain()
        {
            NavigationService?.Navigate(new MainPage());
        }
    }
}
