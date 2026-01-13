using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Dnd_Encounter_Generator.ViewModels;

namespace Dnd_Encounter_Generator;

public partial class MonsterWindow : Window
{
    private readonly MonsterWindowViewModel _vm = new();
    private static readonly Regex _digitsOnly = new Regex("^[0-9]+$");

    public MonsterWindow()
    {
        InitializeComponent();

        // MVVM-wiring: Window binds to ViewModel
        DataContext = _vm;

        // Load monsters when window is ready
        Loaded += async (_, __) => await _vm.LoadAsync();

        Closing += MonsterWindow_Closing;
    }

    private void MonsterWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (_vm.IsInEditMode)
        {
            MessageBox.Show(
                "You have unsaved changes. Please save your work or press 'Cancel' before leaving.",
                "Unsaved changes.",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            e.Cancel = true;
        }
    }

    private void Home_Button_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.IsInEditMode)
        {
            MessageBox.Show(
                "You have unsaved changes. Please save your work or press 'Cancel' before leaving.",
                "Unsaved changes.",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        var mainWindow = new MainWindow();
        mainWindow.Show();
        Close();
    }

    private void Loot_Button_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.IsInEditMode)
        {
            MessageBox.Show(
                "You have unsaved changes. Please save your work or press 'Cancel' before leaving.",
                "Unsaved changes.",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        var lootWindow = new LootWindow();
        lootWindow.Show();
        Close();
    }
    private void NumberOnly_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        e.Handled = !_digitsOnly.IsMatch(e.Text);
    }

    private void NumberOnly_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        if (!e.SourceDataObject.GetDataPresent(DataFormats.UnicodeText, true))
        {
            e.CancelCommand();
            return;
        }

        var text = e.SourceDataObject.GetData(DataFormats.UnicodeText) as string ?? "";
        if (!_digitsOnly.IsMatch(text))
            e.CancelCommand();
    }
}
