
using System.ComponentModel.DataAnnotations;

namespace Height8.RegistrationManagement.Models
{
    public class State
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        public ICollection<City> Cities { get; set; }
            = new List<City>();

        public ICollection<Registration> Registrations { get; set; }
            = new List<Registration>();
    }
}
