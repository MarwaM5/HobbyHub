using Microsoft.AspNetCore.Identity;

namespace Hobby_Hub.Models
{
    public class ApplicationUser : IdentityUser
    {
        public bool MustChangePassword { get; set; }
    }
}
