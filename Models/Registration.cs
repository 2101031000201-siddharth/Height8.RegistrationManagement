
using System.ComponentModel.DataAnnotations;
using Height8.RegistrationManagement.Identity;

namespace Height8.RegistrationManagement.Models
{
    public class Registration
    {
        public int Id { get; set; }

        [Required]
        public string ApplicationUserId { get; set; } = string.Empty;

        public ApplicationUser ApplicationUser { get; set; } = null!;

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Gender { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        public DateTime DateOfBirth { get; set; }

        [Required]
        [StringLength(250)]
        public string Address { get; set; } = string.Empty;

        // State relationship
        [Required]
        public int StateId { get; set; }

        public State State { get; set; } = null!;

        // City relationship
        [Required]
        public int CityId { get; set; }

        public City City { get; set; } = null!;

        [Required]
        [StringLength(10)]
        public string Pincode { get; set; } = string.Empty;

        public string? Hobbies { get; set; }

        public ICollection<RegistrationDocument> Documents { get; set; }
            = new List<RegistrationDocument>();
    }
}
