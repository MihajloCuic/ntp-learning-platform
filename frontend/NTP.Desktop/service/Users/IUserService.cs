using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NTP.Desktop.model;
using NTP.Desktop.model.Users;

namespace NTP.Desktop.service.Users
{
    public interface IUserService
    {
        Task<User> GetMeAsync();
        Task<User> UpdateMeAsync(UpdateUserDto dto);
        Task<List<User>> GetAllUsersAsync(UserRole? role = null);
        Task<User> GetUserByIdAsync(Guid id);
        Task<User> CreateUserAsync(CreateUserDto dto);
        Task<User> UpdateUserAsync(Guid id, UpdateUserDto dto);
        Task DeleteUserAsync(Guid id);
    }
}
