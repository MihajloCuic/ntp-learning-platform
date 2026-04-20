using System.Threading.Tasks;
using NTP.Desktop.model.Auth;
using NTP.Desktop.model.Users;

namespace NTP.Desktop.service.Api
{
    public class AuthService
    {
        private readonly ApiClient _apiClient;

        public AuthService(ApiClient apiClient)
        {
            _apiClient = apiClient;
        }

        public User? CurrentUser { get; private set; }

        public async Task<User> LoginAsync(string email, string password)
        {
            var dto = new LoginDto { Email = email, Password = password };
            var response = await _apiClient.PostAsync<AuthResponse>("/api/auth/login", dto);

            _apiClient.SetToken(response.Token);
            CurrentUser = response.User;
            return response.User;
        }

        public async Task<User> RegisterAsync(RegisterDto dto)
        {
            var response = await _apiClient.PostAsync<AuthResponse>("/api/auth/register", dto);

            _apiClient.SetToken(response.Token);
            CurrentUser = response.User;
            return response.User;
        }

        public async Task LogoutAsync()
        {
            try
            {
                await _apiClient.PostAsync("/api/auth/logout");
            }
            finally
            {
                _apiClient.ClearToken();
                CurrentUser = null;
            }
        }

        public void ClearSession()
        {
            _apiClient.ClearToken();
            CurrentUser = null;
        }
    }
}
