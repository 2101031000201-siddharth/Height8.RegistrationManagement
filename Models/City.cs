
using System.ComponentModel.DataAnnotations;

namespace Height8.RegistrationManagement.Models
{
    public class City
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        // Foreign key
        public int StateId { get; set; }

        // Navigation property
        public State State { get; set; } = null!;

        public ICollection<Registration> Registrations { get; set; }
            = new List<Registration>();
    }
}
