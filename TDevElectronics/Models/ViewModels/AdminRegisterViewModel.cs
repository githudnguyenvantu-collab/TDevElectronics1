using System.ComponentModel.DataAnnotations;

namespace TDevElectronics.Models.ViewModels
{
    // Đăng ký tài khoản quản trị bằng mã mời (Admin/Auth/Register). Thông báo lỗi dùng đúng câu của template.
    public class AdminRegisterViewModel
    {
        [Required(ErrorMessage = "Enter your invite code.")]
        public string InviteCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter your full name.")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter a valid email address.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Use 12+ characters with upper-case, lower-case and a number.")]
        [StringLength(100, MinimumLength = 12, ErrorMessage = "Use 12+ characters with upper-case, lower-case and a number.")]
        [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$", ErrorMessage = "Use 12+ characters with upper-case, lower-case and a number.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Passwords don’t match.")]
        [Compare(nameof(Password), ErrorMessage = "Passwords don’t match.")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;

        public bool AcceptTerms { get; set; }
    }
}
