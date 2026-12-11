using API.Extensions;
using Application.Contracts.InfrastructureContracts;
using Application.DTOs;
using Application.DTOs.ValidationDto;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
namespace Core.Controllers;

[ApiController]
[Route("api/V1/Account")]
public class AccountController(IAuthService authService):ControllerBase
{
    [HttpPost("Register")] // POST api/account/Register
    public async Task<IActionResult> Register(RegisterDto request)
    {
        RegisterResult result = await authService.RegisterAsync(request);

        if (!result.Succeeded)
            return ValidationProblem(result.Errors!.ToModelState());

        return Created();
    }



    [HttpPost("Login")]// POST api/account/Login
    public async Task<IActionResult> Login(LoginDto request)
    {
        LoginResult result = await authService.LoginAsync(request);
        if (!result.Succeeded)
        {
            var modelState = new ModelStateDictionary();
            modelState.AddModelError(result.Error!.Field, result.Error.Description);
            return ValidationProblem(modelState);
        }

        return Ok(result);
    }

    [HttpPost("RefreshTokensAsync")]
    public async Task<ActionResult> RefreshTokensAsync(RefreshTokenRequestDto request)
    {
        if(request is null)return BadRequest("Invalid request");

        var res=await authService.RefreshTokensAsync(request);

        if (res is null)return ValidationProblem();

        return Ok(res);
    }
}
