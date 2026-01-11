using Dnd_Encounter_Generator.ViewModels;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Dnd_Encounter_Generator
{
    public partial class LootWindow : Window
    {
        private readonly LootWindowViewModel _vm = new();

        // Tillåt bara siffror (0-9). Tom sträng hanteras i VM.
        private static readonly Regex _digitsOnly = new Regex(@"^\d+$", RegexOptions.Compiled);

        public LootWindow()
        {
            InitializeComponent();

            DataContext = _vm;

            Loaded += async (_, __) => await _vm.LoadAsync();

            // Viktigt: stoppa paste med icke-siffror (PreviewTextInput stoppar inte paste)
            DataObject.AddPastingHandler(this, OnPaste);
        }

        private void Home_Button_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = new MainWindow();
            mainWindow.Show();
            Close();
        }

        private void Monster_Button_Click(object sender, RoutedEventArgs e)
        {
            var monsterWindow = new MonsterWindow();
            monsterWindow.Show();
            Close();
        }

        private void RadioButton_Checked(object sender, RoutedEventArgs e)
        {
            // Du kan lämna tom om du inte behöver något här.
        }

        private void ValueTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            // e.Text är bara "det som skrivs just nu", oftast 1 tecken.
            e.Handled = !_digitsOnly.IsMatch(e.Text);
        }

        private void ValueTextBox_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (sender is TextBox tb)
                tb.SelectAll();
        }

        private void OnPaste(object sender, DataObjectPastingEventArgs e)
        {
            if (!e.DataObject.GetDataPresent(DataFormats.UnicodeText))
            {
                e.CancelCommand();
                return;
            }

            var text = e.DataObject.GetData(DataFormats.UnicodeText) as string ?? "";

            // Tillåt tom paste? Normalt nej (för Value), men VM klarar tomt.
            if (text.Length == 0)
                return;

            if (!_digitsOnly.IsMatch(text))
                e.CancelCommand();
        }
    }
}
