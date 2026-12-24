using TaskFlow.Api.Common;
using TaskFlow.Api.DTOs;
using TaskFlow.Api.Entities;
using TaskFlow.Api.Repositories.Interfaces;
using TaskFlow.Api.Services.Interfaces;

namespace TaskFlow.Api.Services;

public class AuthService(IUserRepository users, IJwtTokenService jwt, AppClock clock) : IAuthService
{
    private const int WorkFactor = 11;

    // Dùng khi email không tồn tại để thời gian phản hồi gần giống nhau
    private static readonly string DummyHash = BCrypt.Net.BCrypt.HashPassword("dummy-password", WorkFactor);

    public async Task<UserResponse> RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        var email = Normalize(request.Email!);

        if (await users.GetByEmailAsync(email, ct) is not null)
            throw AppException.Conflict("Email đã được sử dụng.");

        var user = new User
        {
            FullName = request.FullName!.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password!, WorkFactor),
            CreatedAt = clock.UtcNow
        };
        await users.AddAsync(user, ct);

        return ToResponse(user);
    }

    public async Task<(UserResponse User, string Token, DateTime ExpiresAt)> LoginAsync(
        LoginRequest request, CancellationToken ct)
    {
        var user = await users.GetByEmailAsync(Normalize(request.Email!), ct);
        var isValid = BCrypt.Net.BCrypt.Verify(request.Password!, user?.PasswordHash ?? DummyHash);

        if (user is null || !isValid)
            throw AppException.Unauthorized("Email hoặc mật khẩu không đúng.");

        var (token, expiresAt) = jwt.Create(user);
        return (ToResponse(user), token, expiresAt);
    }

    public async Task<UserResponse> GetCurrentAsync(int userId, CancellationToken ct)
    {
        var user = await users.GetByIdAsync(userId, ct)
            ?? throw AppException.Unauthorized("Tài khoản không còn tồn tại.");
        return ToResponse(user);
    }

    private static string Normalize(string email) => email.Trim().ToLowerInvariant();

    private static UserResponse ToResponse(User u) => new(u.Id, u.FullName, u.Email);
}
