using Microsoft.AspNetCore.Authorization;

namespace ChineseSaleApi.Attributes
{
    public class AdminOnlyAttribute : AuthorizeAttribute
    {
        public AdminOnlyAttribute()
        {
            Roles = "Admin";
        }
    }
}
