using System.Windows;
using Dnd_Encounter_Generator.ViewModels;

namespace Dnd_Encounter_Generator
{
    public partial class MonsterWindow : Window
    {
        private readonly MonsterWindowViewModel _vm = new();

        public MonsterWindow()
        {
            InitializeComponent();

            // MVVM-wiring: Window binds to ViewModel
            DataContext = _vm;

            // Load monsters when window is ready
            Loaded += async (_, __) => await _vm.LoadAsync();
        }

        private void Home_Button_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = new MainWindow();
            mainWindow.Show();
            Close();
        }

        private void Loot_Button_Click(object sender, RoutedEventArgs e)
        {
            var lootWindow = new LootWindow();
            lootWindow.Show();
            Close();
        }
    }
}
