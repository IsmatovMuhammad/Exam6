using Application.DTOs.User;
using Domain.Models;
using Infrastructure.Data;
using Infrastructure.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]

public class UserController : ControllerBase
{
    private readonly TokenService tokenService;
    private readonly Database dataBase;
    private readonly PasswordHasher<User> passwordHasher = new();
    public UserController(TokenService service, Database data)
    {
        tokenService = service;
        dataBase = data;
    }

    [HttpPost("Register")]
    public async Task<IActionResult> Register(UserRequest request)
    {
        if(string.IsNullOrWhiteSpace(request.Name) ||
        string.IsNullOrWhiteSpace(request.Password))
        return BadRequest(new { message = "Name and Password are required." });
        
        var exists = await dataBase.Users.AnyAsync(u => u.Name == request.Name);
        if (exists)
        {
            return Conflict(new { message = "Такой пользователь уже существует." });
        }

        var user = new User{Name = request.Name};
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        dataBase.Users.Add(user);
        await dataBase.SaveChangesAsync();
        return Ok(new {message = "Регистрация прошла успешно"});
    }

    [HttpPost("Login")]
    public async Task<IActionResult> Login(UserRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) ||
            string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { message = "Username и Password обязательны" });

        var user = await dataBase.Users.FirstOrDefaultAsync(u => u.Name == request.Name);
        if(user is null)
        {
            return Unauthorized(new { message = "Неверное имя пользователя или пароль"});
        }

        var result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if(result == PasswordVerificationResult.Failed)
            return Unauthorized(new { message = "Неверное имя пользователя или пароль"});

        var token = tokenService.CreateToken(user);
        return Ok(new UserResponse(){Token = token});
    }

    [Authorize]
    [HttpPost("Logout")]
    public IActionResult Logout()
    {
        return Ok(new { message = "Вы вышли из системы. Удалите токен на клиенте." });
    }
}
