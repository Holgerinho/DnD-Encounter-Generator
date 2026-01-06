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
using System.Windows.Shapes;

namespace Dnd_Encounter_Generator
{
    public partial class MonsterWindow : Window
    {
        private readonly MonsterWindowViewModel _vm = new MonsterWindowViewModel();

        public MonsterWindow()
        {
            InitializeComponent();

            DataContext = _vm;

            Loaded += async (_, __) =>
            {
                await _vm.LoadAsync();
            };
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
