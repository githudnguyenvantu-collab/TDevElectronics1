using System.ComponentModel.DataAnnotations;

namespace TDevElectronics.Models.ViewModels
{
    // Đăng ký khách hàng (Account/Register)
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Enter your first name.")]
        [StringLength(50)]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter your last name.")]
        [StringLength(50)]
        public string LastName { get; set; } = string.Empty;

        // Họ tên đầy đủ ghép từ 2 ô First/Last, dùng cho cột User.FullName (get-only nên không bind từ form)
        public string FullName => $"{FirstName.Trim()} {LastName.Trim()}".Trim();

        [Required(ErrorMessage = "Enter a valid email address.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter your phone number.")]
        [StringLength(30)]
        [RegularExpression(@"^(?=(?:\D*\d){7,})[0-9+()\-.\s]+$", ErrorMessage = "Enter a valid phone number.")]
        [DataType(DataType.PhoneNumber)]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Use 8+ characters with a number and a capital letter.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Use 8+ characters with a number and a capital letter.")]
        [RegularExpression(@"^(?=.*\d)(?=.*[A-Z]).+$", ErrorMessage = "Use 8+ characters with a number and a capital letter.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Passwords don’t match.")]
        [Compare(nameof(Password), ErrorMessage = "Passwords don’t match.")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;

        // Hai checkbox cuối form (template: điều khoản bắt buộc, nhận tin khuyến mãi tùy chọn)
        public bool AcceptTerms { get; set; }
        public bool Newsletter { get; set; }
    }
}
