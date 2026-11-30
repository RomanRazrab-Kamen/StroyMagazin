using System;
using System.Linq;
using System.Windows;
using StroyMagazin.Models;
using Microsoft.EntityFrameworkCore;

namespace StroyMagazin.Services
{
    public class AuthService
    {
        public User? Authenticate(string login, string password)
        {
            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            {
                return null;
            }

            try
            {
                using (var db = new Up02DbContext())
                {
                    return db.Users
                        .Include(u => u.RoleNavigation)
                        .FirstOrDefault(u => u.Login == login && u.Password == password);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка подключения к базе данных:\n{ex.Message}\n\nПроверьте работу сервера PostgreSQL.",
                    "Ошибка БД",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return null;
            }
        }

        public User CreateGuestUser()
        {
            return new User
            {
                Id = 0,
                SecondName = "Гость",
                FirstName = "",
                LastName = "",
                Login = "guest",
                Role = 0
            };
        }
    }
}
