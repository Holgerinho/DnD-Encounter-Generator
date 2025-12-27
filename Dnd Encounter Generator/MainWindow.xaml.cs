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
using System.Net.Http;
using System.Net.Http.Json;

/* TO DO
fix Json                    [V]
fix party size slider       []
    - displayable counter   []
    - shorten length        []
fix party lvl slider        []
    - displayable counter   []
    - shorten length        []
fix text visibility         []
*/
namespace DnD_Encounter_Generator
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly MainWindow? mainWindow;
        private Window _currentDialog;
        public MainWindow()
        {
            //InitializeComponent();
            mainWindow = new MainWindow();
            DataContext = mainWindow;
        }

        private void Admin_View_Button_Click(object sender, RoutedEventArgs e)
        {

        }

        private void Generate_Encounter_Button_Click(object sender, RoutedEventArgs e)
        {

        }

        private void Exit_Button_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.MainWindow.Close();
        }
    }
}
