
using System.ComponentModel.DataAnnotations;

namespace Height8.RegistrationManagement.Models
{
    public class RegistrationDocument
    {
        public int Id { get; set; }

        [Required]
        [StringLength(255)]
        public string OriginalFileName { get; set; } = string.Empty;

        [Required]
        [StringLength(255)]
        public string StoredFileName { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string ContentType { get; set; } = string.Empty;

        public long FileSize { get; set; }

        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

        // Foreign key
        public int RegistrationId { get; set; }

        // Navigation property
        public Registration Registration { get; set; } = null!;
    }
}
