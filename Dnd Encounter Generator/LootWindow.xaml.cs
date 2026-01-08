using Dnd_Encounter_Generator.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;


namespace Dnd_Encounter_Generator
{
    public partial class LootWindow : Window
    {
        private readonly LootWindowViewModel _vm = new();

        private static readonly Regex _digitsOnly = new Regex("^[0-9]+$");
        public LootWindow()
        {
            InitializeComponent();

            DataContext = _vm;

            Loaded += async (_, __) => await _vm.LoadAsync();
        }

        private void Home_Button_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = new MainWindow();
            mainWindow.Show();

            this.Close();
        }

        private void Monster_Button_Click(object sender, RoutedEventArgs e)
        {
            var monsterWindow = new MonsterWindow();
            monsterWindow.Show();

            this.Close();
        }

        private void RadioButton_Checked(object sender, RoutedEventArgs e)
        {

        }

        private void ValueTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !_digitsOnly.IsMatch(e.Text);
        }

        private void ValueTextBox_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (sender is TextBox tb)
                tb.SelectAll();
        }

    }
}
