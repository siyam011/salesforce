using System.ComponentModel.DataAnnotations;

namespace SalesforceCRM.Models
{
    // Salesforce Sync form এর ViewModel — Profile page থেকে submit হয়
    public class SalesforceSyncViewModel
    {
        // ── Contact fields ────────────────────────────────────────────────────
        [Required(ErrorMessage = "First name is required")]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Last name is required")]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Enter a valid email")]
        public string Email { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Enter a valid phone number")]
        [Display(Name = "Phone Number")]
        public string? Phone { get; set; }

        [Display(Name = "Job Title")]
        public string? Title { get; set; }

        // ── Account / Company fields ──────────────────────────────────────────
        [Required(ErrorMessage = "Company name is required")]
        [Display(Name = "Company / Account Name")]
        public string AccountName { get; set; } = string.Empty;

        [Display(Name = "Industry")]
        public string? Industry { get; set; }

        [Display(Name = "Number of Employees")]
        [Range(1, 1_000_000, ErrorMessage = "Must be between 1 and 1,000,000")]
        public int? NumberOfEmployees { get; set; }

        [Display(Name = "Website")]
        [Url(ErrorMessage = "Enter a valid URL (e.g. https://example.com)")]
        public string? Website { get; set; }

        // ── Billing Address — Salesforce Account এ যাবে ──────────────────────
        [Display(Name = "Billing Street")]
        public string? BillingStreet { get; set; }

        [Display(Name = "Billing City")]
        public string? BillingCity { get; set; }

        [Display(Name = "Billing State")]
        public string? BillingState { get; set; }

        [Display(Name = "Billing Country")]
        public string? BillingCountry { get; set; }

        [Display(Name = "Billing Zip")]
        public string? BillingPostalCode { get; set; }

        // ── Notes — Salesforce Description এ যাবে ────────────────────────────
        [Display(Name = "Notes / Marketing Preferences")]
        [MaxLength(1000, ErrorMessage = "Max 1000 characters")]
        public string? Description { get; set; }
    }

    // ── Salesforce REST API DTOs ───────────────────────────────────────────────

    public class SalesforceTokenResponse
    {
        public string access_token { get; set; } = string.Empty;
        public string instance_url { get; set; } = string.Empty;
        public string token_type { get; set; } = string.Empty;
    }

    public class SalesforceCreateResponse
    {
        public string id { get; set; } = string.Empty;
        public bool success { get; set; }
        public List<string>? errors { get; set; }
    }

    // ── Internal result carrier ───────────────────────────────────────────────

    public class SalesforceSyncResult
    {
        public bool Success { get; set; }
        public string? AccountId { get; set; }
        public string? ContactId { get; set; }
        public string? ErrorMessage { get; set; }
    }
}