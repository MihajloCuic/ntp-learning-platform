using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NTP.Desktop.model;
using NTP.Desktop.model.Users;
using NTP.Desktop.repository.Users;

namespace NTP.Desktop.service.Users
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;

        public UserService(IUserRepository userRepository)
        {
            _userRepository = userRepository;
        }

        public async Task<User> GetMeAsync()
        {
            return await _userRepository.GetMeAsync();
        }

        public async Task<User> UpdateMeAsync(UpdateUserDto dto)
        {
            return await _userRepository.UpdateMeAsync(dto);
        }

        public async Task<List<User>> GetAllUsersAsync(UserRole? role = null)
        {
            return await _userRepository.GetAllUsersAsync(role);
        }

        public async Task<User> GetUserByIdAsync(Guid id)
        {
            return await _userRepository.GetUserByIdAsync(id);
        }

        public async Task<User> CreateUserAsync(CreateUserDto dto)
        {
            return await _userRepository.CreateUserAsync(dto);
        }

        public async Task<User> UpdateUserAsync(Guid id, UpdateUserDto dto)
        {
            return await _userRepository.UpdateUserAsync(id, dto);
        }

        public async Task DeleteUserAsync(Guid id)
        {
            await _userRepository.DeleteUserAsync(id);
        }
    }
}
