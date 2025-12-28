using System.ComponentModel.DataAnnotations;

namespace HR_MVC.Models
{
    public class LoginViewModel
    {
        [Required]
        public string Username { get; set; }
        [Required]
        public string Password { get; set; }
    }

}
