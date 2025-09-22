using System.ComponentModel.DataAnnotations;

namespace Ketabyab.Models.ViewModels
{
    public class UserRegisterViewModel
    {
        [Required, StringLength(100)]
        public string? FullName { get; set; }

        [Required, EmailAddress]
        public string? Email { get; set; }

        [Required, DataType(DataType.Password)]
        [MinLength(6, ErrorMessage = "رمز عبور باید حداقل ۶ کاراکتر باشد")]
        public string? Password { get; set; }

        [Required, DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "رمز عبور و تکرار آن یکسان نیستند")]
        public string? ConfirmPassword { get; set; }
    }
}
