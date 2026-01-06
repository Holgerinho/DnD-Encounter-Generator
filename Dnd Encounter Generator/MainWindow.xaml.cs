 using Dnd_Encounter_Generator;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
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

/* TO DO
fix Json                                                [V]
fix party size slider                                   []
    - displayable counter                               []
    - shorten length                                    []
fix party lvl slider                                    []
    - displayable counter                               []
    - shorten length                                    []
fix text visibility                                     []
fix value text block sizes (sliders)                    []
make button for monster/loot in main                    []
check if datatypes are optimal (ex nvarchar(max) atm)   []
*/
namespace Dnd_Encounter_Generator
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            // For now, keep it simple
            DataContext = this;
        }

        private void Admin_View_Button_Click(object sender, RoutedEventArgs e)
        {
            // Open Loot first (you said: "from loot later switch to monster")
            var lootWindow = new LootWindow();
            lootWindow.Show();

            // Close main menu (optional, but typical)
            this.Close();
        }

        private void Generate_Encounter_Button_Click(object sender, RoutedEventArgs e)
        {
            var generatorWindow = new GeneratorWindow();
            generatorWindow.Show();

            // Close main menu (optional)
            this.Close();
        }

        private void Exit_Button_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}
