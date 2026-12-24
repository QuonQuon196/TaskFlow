using System.ComponentModel.DataAnnotations;
using System.Text;

namespace TaskFlow.Api.DTOs;

public class RegisterRequest : IValidatableObject
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
    [StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự.")]
    public string? FullName { get; init; }

    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(256, ErrorMessage = "Email tối đa 256 ký tự.")]
    public string? Email { get; init; }

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [MinLength(8, ErrorMessage = "Mật khẩu tối thiểu 8 ký tự.")]
    [RegularExpression(@"^(?=.*\p{L})(?=.*\d).+$", ErrorMessage = "Mật khẩu phải có cả chữ và số.")]
    public string? Password { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Encoding.UTF8.GetByteCount(Password!) > 72)
            yield return new ValidationResult("Mật khẩu quá dài (tối đa 72 byte).", [nameof(Password)]);
    }
}

public class LoginRequest
{
    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [StringLength(256, ErrorMessage = "Email tối đa 256 ký tự.")]
    public string? Email { get; init; }

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [StringLength(100, ErrorMessage = "Mật khẩu quá dài.")]
    public string? Password { get; init; }
}

public record UserResponse(int Id, string FullName, string Email);
