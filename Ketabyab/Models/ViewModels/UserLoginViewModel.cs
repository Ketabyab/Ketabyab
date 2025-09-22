using System.ComponentModel.DataAnnotations;

namespace Ketabyab.Models.ViewModels
{
    public class UserLoginViewModel
    {
        [Required, EmailAddress]
        public string? Email { get; set; }

        [Required, DataType(DataType.Password)]
        public string? Password { get; set; }

        public bool RememberMe { get; set; }
    }
}
