using System.Windows;

namespace StarKitchenDemo {
  public partial class MainWindow : Window {
    public MainWindow() {
      InitializeComponent();
      DataContext = new MainViewModel();
    }
  }
}
