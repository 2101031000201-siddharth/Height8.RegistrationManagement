
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Height8.RegistrationManagement.Validation;

namespace Height8.RegistrationManagement.ViewModels
{
    public class RegisterViewModel
    {
        // Account details
        [Required]
        [StringLength(50)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [MinLength(8)]
        public string Password { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [Compare("Password")]
        public string ConfirmPassword { get; set; } = string.Empty;


        // Personal details
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        [NotFutureDate]
        public DateTime? DateOfBirth { get; set; }

        [Required]
        public string Gender { get; set; } = string.Empty;

        [Required]
        public List<string> Hobbies { get; set; } = new();


        // Address details
        [Required]
        [StringLength(250)]
        public string Address { get; set; } = string.Empty;

        [Required]
        public int? StateId { get; set; }

        [Required]
        public int? CityId { get; set; }

        [Required]
        [RegularExpression(@"^\d{6}$",
            ErrorMessage = "Pincode must contain exactly 6 digits.")]
        public string Pincode { get; set; } = string.Empty;


        // Document uploads
        [Required(ErrorMessage = "Please upload at least one document.")]
        public List<IFormFile> Documents { get; set; } = new();
    }
}
