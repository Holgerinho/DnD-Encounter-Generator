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

            Closing += LootWindow_Closing;

            DataContext = _vm;

            Loaded += async (_, __) => await _vm.LoadAsync();

            // Viktigt: stoppa paste med icke-siffror (PreviewTextInput stoppar inte paste)
            DataObject.AddPastingHandler(this, OnPaste);
        }

        private void Home_Button_Click(object sender, RoutedEventArgs e)
        {
            if (BlockIfUnsaved()) return;
            var mainWindow = new MainWindow();
            mainWindow.Show();
            Close();
        }

        private void Monster_Button_Click(object sender, RoutedEventArgs e)
        {
            if (BlockIfUnsaved()) return;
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

        private void LootWindow_Deactivated(object? sender, EventArgs e)
        {
            if (_vm.IsInEditMode && _vm.HasUnsavedChanges)
            {
                _vm.RequireSaveOrCancelAttention();

                // Försök ta tillbaka fokus (valfritt men matchar ditt "hindras")
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    Activate();
                    Focus();
                }));
            }
        }
        private void LootListBox_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            // Om vi har osparade ändringar: stoppa list-klick helt
            if (_vm.IsInEditMode && _vm.HasUnsavedChanges)
            {
                e.Handled = true; // <-- stoppar selection change
                _vm.RequireSaveOrCancelAttention();
                return;
            }
        }

        private void LootListBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            // Stoppa navigation med piltangenter/page up/down etc när osparat finns
            if (!(_vm.IsInEditMode && _vm.HasUnsavedChanges))
                return;

            // Dessa tangenter kan byta selection
            if (e.Key == Key.Up ||
                e.Key == Key.Down ||
                e.Key == Key.PageUp ||
                e.Key == Key.PageDown ||
                e.Key == Key.Home ||
                e.Key == Key.End)
            {
                e.Handled = true;
                _vm.RequireSaveOrCancelAttention();
            }
        }

        private bool BlockIfUnsaved()
        {
            if (_vm.IsInEditMode && _vm.HasUnsavedChanges)
            {
                _vm.RequireSaveOrCancelAttention();
                return true; // blockera action
            }

            return false; // ok att fortsätta
        }
        private void LootWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            if (_vm.IsInEditMode && _vm.HasUnsavedChanges)
            {
                _vm.RequireSaveOrCancelAttention();
                e.Cancel = true; // stoppa stängning
            }
        }

    }
}
