using Microsoft.AspNetCore.Identity;

namespace SalesforceCRM.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string? FullName { get; set; }

        // Salesforce sync fields
        public bool IsSyncedToSalesforce { get; set; } = false;
        public string? SalesforceAccountId { get; set; }
        public string? SalesforceContactId { get; set; }
        public DateTime? SalesforceSyncedAt { get; set; }
    }
}