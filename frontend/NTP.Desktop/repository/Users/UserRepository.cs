using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NTP.Desktop.model;
using NTP.Desktop.model.Users;
using NTP.Desktop.service.Api;

namespace NTP.Desktop.repository.Users
{
    public class UserRepository : IUserRepository
    {
        private readonly ApiClient _api;

        public UserRepository(ApiClient api)
        {
            _api = api;
        }

        public async Task<User> GetMeAsync()
        {
            return await _api.GetAsync<User>("/api/users/me");
        }

        public async Task<User> UpdateMeAsync(UpdateUserDto dto)
        {
            return await _api.PutAsync<User>("/api/users/me", dto);
        }

        public async Task<List<User>> GetAllUsersAsync(UserRole? role = null)
        {
            var queryParams = new Dictionary<string, string?>();
            if (role.HasValue)
                queryParams["role"] = role.Value.ToString().ToLower();

            return await _api.GetAsync<List<User>>("/api/users", queryParams);
        }

        public async Task<User> GetUserByIdAsync(Guid id)
        {
            return await _api.GetAsync<User>($"/api/users/{id}");
        }

        public async Task<User> CreateUserAsync(CreateUserDto dto)
        {
            return await _api.PostAsync<User>("/api/users", dto);
        }

        public async Task<User> UpdateUserAsync(Guid id, UpdateUserDto dto)
        {
            return await _api.PutAsync<User>($"/api/users/{id}", dto);
        }

        public async Task DeleteUserAsync(Guid id)
        {
            await _api.DeleteAsync($"/api/users/{id}");
        }
    }
}
