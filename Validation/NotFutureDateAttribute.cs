
using System.ComponentModel.DataAnnotations;

namespace Height8.RegistrationManagement.Validation
{
    public class NotFutureDateAttribute : ValidationAttribute
    {
        public NotFutureDateAttribute()
        {
            ErrorMessage = "Date of birth cannot be in the future.";
        }

        public override bool IsValid(object? value)
        {
            if (value == null)
                return true;

            if (value is DateTime date)
                return date.Date <= DateTime.Today;

            return false;
        }
    }
}
