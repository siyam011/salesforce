using System.Net.Http.Headers;
using System.Text;
using Newtonsoft.Json;
using SalesforceCRM.Models;

namespace SalesforceCRM.Services
{
    public interface ISalesforceService
    {
        Task<SalesforceSyncResult> CreateAccountAndContactAsync(SalesforceSyncViewModel model);
    }

    public class SalesforceService : ISalesforceService
    {
        private readonly IConfiguration _config;
        private readonly IHttpClientFactory _clientFactory;
        private readonly ILogger<SalesforceService> _logger;

        public SalesforceService(
            IConfiguration config,
            IHttpClientFactory clientFactory,
            ILogger<SalesforceService> logger)
        {
            _config = config;
            _clientFactory = clientFactory;
            _logger = logger;
        }

        // ── STEP 1: OAuth2 Username-Password Flow ─────────────────────────────
        private async Task<SalesforceTokenResponse?> GetTokenAsync()
        {
            var sf = _config.GetSection("Salesforce");
            var url = sf["LoginUrl"] ?? "https://login.salesforce.com";

            var password = (sf["Password"] ?? "") + (sf["SecurityToken"] ?? "");

            var form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "password",
                ["client_id"] = sf["ClientId"] ?? "",
                ["client_secret"] = sf["ClientSecret"] ?? "",
                ["username"] = sf["Username"] ?? "",
                ["password"] = password  // FormUrlEncodedContent auto-encode করবে
            });

            var client = _clientFactory.CreateClient();

            // ← timeout বাড়ান
            client.Timeout = TimeSpan.FromSeconds(30);

            var response = await client.PostAsync(
                $"{url}/services/oauth2/token", form);
            var body = await response.Content.ReadAsStringAsync();

            _logger.LogInformation("SF Auth [{Code}]: {Body}",
                (int)response.StatusCode, body);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("SF Auth FAILED: {Body}", body);
                return null;
            }

            if (!body.TrimStart().StartsWith("{"))
            {
                _logger.LogError("SF response not JSON: {Body}", body);
                return null;
            }

            return JsonConvert.DeserializeObject<SalesforceTokenResponse>(body);
        }

        // ── STEP 2: Generic SObject create helper ─────────────────────────────
        private async Task<string?> CreateSObjectAsync(
            HttpClient client, string instanceUrl, string sObjectName, object payload)
        {
            var json = JsonConvert.SerializeObject(payload,
                               new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var url = $"{instanceUrl}/services/data/v59.0/sobjects/{sObjectName}";

            var response = await client.PostAsync(url, content);
            var body = await response.Content.ReadAsStringAsync();

            _logger.LogInformation("Create {Obj} [{Code}]: {Body}",
                sObjectName, (int)response.StatusCode, body);

            if (!response.IsSuccessStatusCode) return null;

            var result = JsonConvert.DeserializeObject<SalesforceCreateResponse>(body);
            return result?.success == true ? result.id : null;
        }

        // ── Public entry point ────────────────────────────────────────────────
        public async Task<SalesforceSyncResult> CreateAccountAndContactAsync(
            SalesforceSyncViewModel m)
        {
            try
            {
                // 1. Token নাও
                var token = await GetTokenAsync();
                if (token == null)
                    return Fail("Salesforce authentication failed. Check credentials in appsettings.");

                var client = _clientFactory.CreateClient();
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", token.access_token);

                // 2. Account তৈরি করো
                var accountPayload = new
                {
                    Name = m.AccountName,
                    Industry = m.Industry,
                    Website = m.Website,
                    NumberOfEmployees = m.NumberOfEmployees,
                    Description = m.Description,
                    Phone = m.Phone,
                    // ✅ BillingXxx নামে model এর সাথে match
                    BillingStreet = m.BillingStreet,
                    BillingCity = m.BillingCity,
                    BillingState = (string?)null,
                    BillingPostalCode = m.BillingPostalCode,
                    BillingCountry = m.BillingCountry
                };

                var accountId = await CreateSObjectAsync(
                    client, token.instance_url, "Account", accountPayload);

                if (accountId == null)
                    return Fail("Failed to create Salesforce Account. Check logs for details.");

                // 3. Contact তৈরি করো (Account এর সাথে linked)
                var contactPayload = new
                {
                    AccountId = accountId,
                    FirstName = m.FirstName,
                    LastName = m.LastName,
                    Email = m.Email,
                    Phone = m.Phone,
                    Title = m.Title,
                    Description = m.Description,
                    MailingStreet = m.BillingStreet,
                    MailingCity = m.BillingCity,
                    MailingState = (string?)null,  // ✅ null করুন
                    MailingPostalCode = m.BillingPostalCode,
                    MailingCountry = m.BillingCountry
                };

                var contactId = await CreateSObjectAsync(
                    client, token.instance_url, "Contact", contactPayload);

                if (contactId == null)
                    return Fail($"Account created (ID: {accountId}) but Contact creation failed.");

                return new SalesforceSyncResult
                {
                    Success = true,
                    AccountId = accountId,
                    ContactId = contactId
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected Salesforce sync error");
                return Fail(ex.Message);
            }
        }

        private static SalesforceSyncResult Fail(string msg) =>
            new() { Success = false, ErrorMessage = msg };
    }
}