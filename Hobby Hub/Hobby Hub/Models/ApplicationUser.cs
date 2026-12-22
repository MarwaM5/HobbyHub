using Microsoft.AspNetCore.Identity;

namespace Hobby_Hub.Models
{
    public class ApplicationUser : IdentityUser
    {
        // An indefinite administrative lock is distinct from Identity's timed login lockouts.
        public static readonly DateTimeOffset DisabledUntil = DateTimeOffset.MaxValue;
        public bool IsDeactivated => LockoutEnd == DisabledUntil;

        public bool MustChangePassword { get; set; }
        public DateTimeOffset? NotificationsReadThrough { get; set; }
    }
}
