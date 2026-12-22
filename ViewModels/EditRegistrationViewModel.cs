
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Height8.RegistrationManagement.Validation;

namespace Height8.RegistrationManagement.ViewModels
{
    public class EditRegistrationViewModel
    {
        // Registration ID
        public int Id { get; set; }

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

        // Existing documents
        public List<ExistingDocumentViewModel> ExistingDocuments { get; set; }
            = new();

        // New documents uploaded during editing
        public List<IFormFile> NewDocuments { get; set; } = new();

        // State dropdown
        public List<SelectListItem> States { get; set; } = new();

        public List<int> DocumentsToDelete { get; set; } = new();
    }

    public class ExistingDocumentViewModel
    {
        public int Id { get; set; }

        public string OriginalFileName { get; set; } = string.Empty;

        public long FileSize { get; set; }
    }
}
