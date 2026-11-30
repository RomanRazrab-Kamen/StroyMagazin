using System.Windows;
using StroyMagazin.Models;
using StroyMagazin.Services;

namespace StroyMagazin.Views
{
    public partial class AuthorizationView : Window
    {
        private readonly AuthService _authService;

        public AuthorizationView()
        {
            InitializeComponent();
            _authService = new AuthService();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string enteredLogin = LoginInput.Text.Trim();
            string enteredPassword = PasswordInput.Password;

            if (string.IsNullOrEmpty(enteredLogin) || string.IsNullOrEmpty(enteredPassword))
            {
                MessageBox.Show(
                    "Пожалуйста, введите логин и пароль",
                    "Предупреждение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            User? currentUser = _authService.Authenticate(enteredLogin, enteredPassword);

            if (currentUser == null)
            {
                MessageBox.Show(
                    "Неверный логин или пароль",
                    "Ошибка авторизации",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }

            OpenCatalogWindow(currentUser);
        }

        private void GuestButton_Click(object sender, RoutedEventArgs e)
        {
            User guestUser = _authService.CreateGuestUser();
            OpenCatalogWindow(guestUser);
        }

        private void OpenCatalogWindow(User user)
        {
            MainView catalogWindow = new MainView(user);
            catalogWindow.Show();
            this.Close();
        }
    }
}
