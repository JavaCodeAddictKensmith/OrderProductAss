using BuildingBlocks.Exceptions;
using Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OrderProduct.Application.Services.IServices.IAuth;
using OrderProduct.Domain.Entities;
using OrderProduct.Infrastructure.Data;
using OrderProduct.Infrastructure.Repository.IRepository;
using OrderProduct.Shared.Dtos;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace OrderProduct.Application.Services.auth
{
    public class AuthService : IAuthService
    {
        //private readonly ApplicationDbContext _db;
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IJwtTokenGenerator _jwtTokenGenerator;

        public AuthService(IUnitOfWork unitOfWork, IJwtTokenGenerator jwtTokenGenerator,
            UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
        {
            //_db = db;
            _unitOfWork = unitOfWork;
            _jwtTokenGenerator = jwtTokenGenerator;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        //public async Task<bool> AssignRole(string email, string roleName)
        //{
        //    //var user = _db.ApplicationUsers.FirstOrDefault(u => u.Email.ToLower() == email.ToLower());


        //    var user = _unitOfWork.ApplicationUser.Get(u => u.Email.ToLower() == email.ToLower());         
        //    if (user != null)
        //    {

        //        // ✅ CHANGED: Validate and parse roleName against the enum
        //        if (!Enum.TryParse<UserRole>(roleName, true, out var parsedRole) ||
        //            !Enum.IsDefined(typeof(UserRole), parsedRole))
        //        {
        //            throw new BadRequestException("Role must be either 'Admin' or 'Customer'.");
        //        }
        //        if (!_roleManager.RoleExistsAsync(roleName).GetAwaiter().GetResult())
        //        {
        //            //create role if it does not exist
        //            _roleManager.CreateAsync(new IdentityRole(roleName)).GetAwaiter().GetResult();
        //        }
        //        await _userManager.AddToRoleAsync(user, roleName);
        //        return true;
        //    }
        //    return false;

        //}
        public async Task<bool> AssignRole(string email, string roleName, CancellationToken cancellationToken = default)
        {
            var user = await _userManager.FindByEmailAsync(email);
            if (user == null) return false;

            // ✅ validate against enum
            if (!Enum.TryParse<UserRole>(roleName, true, out var parsedRole) ||
                !Enum.IsDefined(typeof(UserRole), parsedRole))
            {
                throw new BadRequestException("Role must be either 'Admin' or 'Customer'.");
            }

            string normalizedRoleName = parsedRole.ToString();

            // ✅ ensure role exists
            if (!await _roleManager.RoleExistsAsync(normalizedRoleName))
            {
                await _roleManager.CreateAsync(new IdentityRole(normalizedRoleName));
            }

            // ✅ remove old roles
            var currentRoles = await _userManager.GetRolesAsync(user);
            if (currentRoles.Any())
            {
                await _userManager.RemoveFromRolesAsync(user, currentRoles);
            }

            // ✅ assign new role
            var result = await _userManager.AddToRoleAsync(user, normalizedRoleName);
            return result.Succeeded;
        }


        //public async Task<bool> AssignRole(string email, string roleName)
        //{
        //    var user = await _userManager.FindByEmailAsync(email);
        //    if (user == null) return false;

        //    // ✅ validate role against enum
        //    if (!Enum.TryParse<UserRole>(roleName, true, out var parsedRole) ||
        //        !Enum.IsDefined(typeof(UserRole), parsedRole))
        //    {
        //        throw new BadRequestException("Role must be either 'Admin' or 'Customer'.");
        //    }

        //    string normalizedRoleName = parsedRole.ToString();

        //    // ✅ ensure role exists
        //    if (!await _roleManager.RoleExistsAsync(normalizedRoleName))
        //    {
        //        await _roleManager.CreateAsync(new IdentityRole(normalizedRoleName));
        //    }

        //    // ✅ remove old roles
        //    var currentRoles = await _userManager.GetRolesAsync(user);
        //    if (currentRoles.Any())
        //    {
        //        await _userManager.RemoveFromRolesAsync(user, currentRoles);
        //    }

        //    // ✅ assign new role
        //    var result = await _userManager.AddToRoleAsync(user, normalizedRoleName);
        //    return result.Succeeded;
        //}


        //public async Task<bool> AssignRole(string email, string roleName)
        //{
        //    var user = await _userManager.FindByEmailAsync(email); // ✅ always use UserManager
        //    if (user == null) return false;

        //    // ✅ CHANGED: Validate and parse roleName against the enum
        //    if (!Enum.TryParse<UserRole>(roleName, true, out var parsedRole) ||
        //        !Enum.IsDefined(typeof(UserRole), parsedRole))
        //    {
        //        throw new BadRequestException("Role must be either 'Admin' or 'Customer'.");
        //    }

        //    // ✅ CHANGED: Always use enum.ToString() as the Identity role string
        //    string normalizedRoleName = parsedRole.ToString();

        //    // ✅ CHANGED: Ensure role exists using enum-derived string
        //    if (!await _roleManager.RoleExistsAsync(normalizedRoleName))
        //    {
        //        await _roleManager.CreateAsync(new IdentityRole(normalizedRoleName));
        //    }

        //    await _userManager.AddToRoleAsync(user, normalizedRoleName);
        //    return true;
        //}

        public async Task<LoginResponseDto> Login(LoginRequestDto loginRequestDto, CancellationToken cancellationToken = default)
        {
            var user = await _userManager.FindByNameAsync(loginRequestDto.UserName);
            if (user == null)
            {
                return new LoginResponseDto { User = null, Token = "" };
            }

            bool isValid = await _userManager.CheckPasswordAsync(user, loginRequestDto.Password);
            if (!isValid)
            {
                return new LoginResponseDto { User = null, Token = "" };
            }

            var roles = await _userManager.GetRolesAsync(user);
            var token = _jwtTokenGenerator.GenerateToken(user, roles);

            return new LoginResponseDto
            {
                User = new UserDto
                {
                    Email = user.Email,
                    ID = user.Id,
                    Name = user.Name,
                    PhoneNumber = user.PhoneNumber
                },
                Token = token
            };
        }


        //public async Task<LoginResponseDto> Login(LoginRequestDto loginRequestDto)
        //{
        //    var user = _unitOfWork.ApplicationUser.GetAsync(u => u.UserName.ToLower() == loginRequestDto.UserName.ToLower());

        //    bool isValid = await _userManager.CheckPasswordAsync(user, loginRequestDto.Password);

        //    if (user == null || isValid == false)
        //    {
        //        return new LoginResponseDto() { User = null, Token = "" };
        //    }

        //    //if user was found , Generate JWT Token
        //    var roles = await _userManager.GetRolesAsync(user);
        //    var token = _jwtTokenGenerator.GenerateToken(user, roles);

        //    UserDto userDTO = new()
        //    {
        //        Email = user.Email,
        //        ID = user.Id,
        //        Name = user.Name,
        //        PhoneNumber = user.PhoneNumber
        //    };

        //    LoginResponseDto loginResponseDto = new LoginResponseDto()
        //    {
        //        User = userDTO,
        //        Token = token
        //    };

        //    return loginResponseDto;
        //}


        public async Task<string> Register(RegistrationRequestDto registrationRequestDto, CancellationToken cancellationToken = default)
        {
            string password = registrationRequestDto.Password;

            // ✅ password validation
            if (!Regex.IsMatch(password, @"[A-Z]") ||
                !Regex.IsMatch(password, @"[a-z]") ||
                !Regex.IsMatch(password, @"[\W_]"))
            {
                return "Password must contain at least one uppercase letter, one lowercase letter, and one special character.";
            }

            // ✅ role validation
            if (!Enum.TryParse<UserRole>(registrationRequestDto.Role, true, out var parsedRole) ||
                !Enum.IsDefined(typeof(UserRole), parsedRole))
            {
                throw new BadRequestException("Role must be either 'Admin' or 'Customer'.");
            }

            string roleName = parsedRole.ToString();

            try
            {
                // ensure role exists
                if (!await _roleManager.RoleExistsAsync(roleName))
                {
                    var roleResult = await _roleManager.CreateAsync(new IdentityRole(roleName));
                    if (!roleResult.Succeeded)
                    {
                        return "Failed to create role.";
                    }
                }

                var user = new ApplicationUser
                {
                    UserName = registrationRequestDto.Email,
                    Email = registrationRequestDto.Email,
                    NormalizedEmail = registrationRequestDto.Email.ToUpper(),
                    Name = registrationRequestDto.Name,
                    PhoneNumber = registrationRequestDto.PhoneNumber
                };

                var result = await _userManager.CreateAsync(user, password);
                if (!result.Succeeded)
                {
                    return result.Errors.FirstOrDefault()?.Description ?? "User creation failed.";
                }

                var roleAssignResult = await _userManager.AddToRoleAsync(user, roleName);
                if (!roleAssignResult.Succeeded)
                {
                    return "User was created but role assignment failed.";
                }

                return string.Empty; // success
            }
            catch (DbUpdateConcurrencyException)
            {
                return "A concurrency error occurred while registering the user. Please try again.";
            }
            catch (Exception ex)
            {
                return $"Error encountered: {ex.Message}";
            }
        }



        //public async Task<string> Register(RegistrationRequestDto registrationRequestDto)
        //{
        //    string password = registrationRequestDto.Password;

        //    // Password validation (unchanged)
        //    if (!Regex.IsMatch(password, @"[A-Z]") ||
        //        !Regex.IsMatch(password, @"[a-z]") ||
        //        !Regex.IsMatch(password, @"[\W_]"))
        //    {
        //        return "Password must contain at least one uppercase letter, one lowercase letter, and one special character.";
        //    }

        //    // ✅ CHANGED: Parse role into enum safely
        //    if (!Enum.TryParse<UserRole>(registrationRequestDto.Role, true, out var parsedRole) ||
        //        !Enum.IsDefined(typeof(UserRole), parsedRole))
        //    {
        //        throw new BadRequestException("Role must be either 'Admin' or 'Customer'.");
        //    }

        //    // ✅ CHANGED: Get proper Identity role string from enum
        //    string roleName = parsedRole.ToString();

        //    try
        //    {
        //        // ✅ CHANGED: Ensure role exists using enum-derived string
        //        if (!await _roleManager.RoleExistsAsync(roleName))
        //        {
        //            var roleResult = await _roleManager.CreateAsync(new IdentityRole(roleName));
        //            if (!roleResult.Succeeded)
        //            {
        //                return "Failed to create role.";
        //            }
        //        }

        //        // Create user (unchanged)
        //        ApplicationUser user = new()
        //        {
        //            UserName = registrationRequestDto.Email,
        //            Email = registrationRequestDto.Email,
        //            NormalizedEmail = registrationRequestDto.Email.ToUpper(),
        //            Name = registrationRequestDto.Name,
        //            PhoneNumber = registrationRequestDto.PhoneNumber
        //        };

        //        var result = await _userManager.CreateAsync(user, password);
        //        if (!result.Succeeded)
        //        {
        //            return result.Errors.FirstOrDefault()?.Description ?? "User creation failed.";
        //        }

        //        // ✅ CHANGED: Assign role using enum-derived string
        //        var roleAssignResult = await _userManager.AddToRoleAsync(user, roleName);
        //        if (!roleAssignResult.Succeeded)
        //        {
        //            return "User was created but role assignment failed.";
        //        }

        //        return ""; // success
        //    }
        //    catch (Exception ex)
        //    {
        //        return $"Error encountered: {ex.Message}";
        //    }
        //}


        //public async Task<string> Register(RegistrationRequestDto registrationRequestDto)
        //{
        //    // Validate password strength
        //    string password = registrationRequestDto.Password;
        //    if (!Regex.IsMatch(password, @"[A-Z]") ||          // at least one uppercase
        //        !Regex.IsMatch(password, @"[a-z]") ||          // at least one lowercase
        //        !Regex.IsMatch(password, @"[\W_]"))            // at least one special character
        //    {
        //        return "Password must contain at least one uppercase letter, one lowercase letter, and one special character.";
        //    }

        //    ///ValidateRole
        //    ///
        //    if (!Enum.TryParse<UserRole>(registrationRequestDto.Role, true, out var parsedRole) ||
        //          !Enum.IsDefined(typeof(UserRole), parsedRole))
        //    {
        //        throw new BadRequestException("Role must be either 'Admin' or 'Customer'.");
        //    }


        //    // Validate role before user creation
        //    string roleName = registrationRequestDto.Role?.ToUpper();


        //    try
        //    {
        //        // Ensure role exists in the system
        //        if (!await _roleManager.RoleExistsAsync(roleName))
        //        {
        //            var roleResult = await _roleManager.CreateAsync(new IdentityRole(roleName));
        //            if (!roleResult.Succeeded)
        //            {
        //                return "Failed to create role.";
        //            }
        //        }

        //        // Create the user
        //        ApplicationUser user = new()
        //        {
        //            UserName = registrationRequestDto.Email,
        //            Email = registrationRequestDto.Email,
        //            NormalizedEmail = registrationRequestDto.Email.ToUpper(),
        //            Name = registrationRequestDto.Name,
        //            PhoneNumber = registrationRequestDto.PhoneNumber
        //        };

        //        var result = await _userManager.CreateAsync(user, password);
        //        if (!result.Succeeded)
        //        {
        //            return result.Errors.FirstOrDefault()?.Description ?? "User creation failed.";
        //        }

        //        // Assign role to user
        //        var roleAssignResult = await _userManager.AddToRoleAsync(user, roleName);
        //        if (!roleAssignResult.Succeeded)
        //        {
        //            return "User was created but role assignment failed.";
        //        }

        //        return ""; // success
        //    }
        //    catch (Exception ex)
        //    {
        //        // You should log the exception in real-world scenarios
        //        return $"Error encountered: {ex.Message}";
        //    }
        //}








    }
}
