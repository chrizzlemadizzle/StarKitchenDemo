using System.Windows;

namespace StarKitchenDemo {
  public partial class MainWindow : Window {
    public MainWindow() {
      InitializeComponent();
      var vm = new MainViewModel();
      DataContext = vm;

      GuardianKeyBox.PasswordChanged += (s, e) => vm.GuardianApiKey = GuardianKeyBox.Password;
      DataContext = new MainViewModel();
    }
  }
}
