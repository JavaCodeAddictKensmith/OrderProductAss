using OrderProduct.Shared.Dtos;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OrderProduct.Application.Services.IServices.IAuth
{
    public interface IAuthService
    {
        Task<string> Register(
            RegistrationRequestDto registrationRequestDto,
            CancellationToken cancellationToken = default);

        Task<LoginResponseDto> Login(
            LoginRequestDto loginRequestDto,
            CancellationToken cancellationToken = default);

        Task<bool> AssignRole(
            string email,
            string roleName,
            CancellationToken cancellationToken = default);
    }
    //public interface IAuthService
    //{
    //    Task<string> Register(RegistrationRequestDto registrationRequestDto);
    //    Task<LoginResponseDto> Login(LoginRequestDto loginRequestDto);
    //    Task<bool> AssignRole(string email, string roleName);
    //}
}
