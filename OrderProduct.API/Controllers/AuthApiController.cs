using Microsoft.AspNetCore.Mvc;
using OrderProduct.Application.Services.IServices.IAuth;
using OrderProduct.Shared.Dtos;
using Org.BouncyCastle.Asn1.Ocsp;

namespace OrderProduct.API.Controllers
{

    [Route("api/auth")]
    [ApiController]
    public class AuthAPIController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly ResponseDto _response;

        public AuthAPIController(IAuthService authService)
        {
            _authService = authService;
            _response = new ResponseDto();
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegistrationRequestDto model, CancellationToken cancellationToken)
        {
            var errorMessage = await _authService.Register(model, cancellationToken);

            if (!string.IsNullOrEmpty(errorMessage))
            {
                _response.IsSuccess = false;
                _response.Message = errorMessage;
                return BadRequest(_response);
            }

            _response.IsSuccess = true;
            _response.Message = "Registration successful.";
            return Ok(_response);
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequestDto model, CancellationToken cancellationToken)
        {
            var loginResponse = await _authService.Login(model, cancellationToken);

            if (loginResponse.User == null)
            {
                _response.IsSuccess = false;
                _response.Message = "Username or password is incorrect.";
                return Unauthorized(_response);
            }

            _response.IsSuccess = true;
            _response.Result = loginResponse;
            return Ok(_response);
        }

        [HttpPost("assign-role")]
        public async Task<IActionResult> AssignRole([FromBody] AssignRoleRequestDto model, CancellationToken cancellationToken)
        {
            var assignRoleSuccessful = await _authService.AssignRole(model.Email, model.Role, cancellationToken);

            if (!assignRoleSuccessful)
            {
                _response.IsSuccess = false;
                _response.Message = "Failed to assign role. User not found or invalid role.";
                return BadRequest(_response);
            }

            _response.IsSuccess = true;
            _response.Message = "Role assigned successfully.";
            return Ok(_response);
        }
    }

    //[Route("api/auth")]
    //[ApiController]
    //public class AuthAPIController : ControllerBase
    //{
    //    private readonly IAuthService _authService;

    //    private readonly IConfiguration _configuration;
    //    protected ResponseDto _response;
    //    public AuthAPIController(IAuthService authService, IConfiguration configuration)
    //    {
    //        _authService = authService;
    //        _configuration = configuration;

    //        _response = new();
    //    }



    //    [HttpPost("register")]
    //    public async Task<IActionResult> Register([FromBody] RegistrationRequestDto model)
    //    {

    //        var errorMessage = await _authService.Register(model);
    //        if (!string.IsNullOrEmpty(errorMessage))
    //        {
    //            _response.IsSuccess = false;
    //            _response.Message = errorMessage;
    //            return BadRequest(_response);
    //        }

    //        return Ok(_response);
    //    }

    //    [HttpPost("login")]
    //    public async Task<IActionResult> Login([FromBody] LoginRequestDto model)
    //    {
    //        var loginResponse = await _authService.Login(model);
    //        if (loginResponse.User == null)
    //        {
    //            _response.IsSuccess = false;
    //            _response.Message = "Username or password is incorrect";
    //            return BadRequest(_response);
    //        }
    //        _response.Result = loginResponse;
    //        return Ok(_response);

    //    }

    //    [HttpPost("AssignRole")]
    //    public async Task<IActionResult> AssignRole([FromBody] RegistrationRequestDto model)
    //    {
    //        var assignRoleSuccessful = await _authService.AssignRole(model.Email, model.Role.ToUpper());
    //        if (!assignRoleSuccessful)
    //        {
    //            _response.IsSuccess = false;
    //            _response.Message = "Error encountered";
    //            return BadRequest(_response);
    //        }
    //        return Ok(_response);

    //    }


    //}
}
