using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace RaceTech.Tests
{
    public class RoleAccessTests : IDisposable
    {
        private readonly RaceTechAppFactory _factory;

        public RoleAccessTests()
        {
            _factory = new RaceTechAppFactory();
        }

        public void Dispose()
        {
            _factory.Dispose();
        }

        [Fact]
        public async Task FirstRegisteredUserBecomesAdminAndPublicRegistrationCloses()
        {
            var admin = await RegisterAsync("admin.boot@racetech.test");
            var dashboard = await admin.GetStringAsync("/");
            Assert.Contains("Admin", dashboard);

            var registerPage = await admin.GetStringAsync("/Identity/Account/Register");
            Assert.Contains("Accounts are managed by the lab administrator", registerPage);

            var loginClient = _factory.CreateClient();
            var login = await loginClient.GetStringAsync("/Identity/Account/Login");
            Assert.DoesNotContain("Register as a new user", login);
        }

        [Fact]
        public async Task BootstrapDoesNotPromoteACustomerToAdmin()
        {
            var admin = await RegisterAsync("admin.keep@racetech.test");
            var customerId = await CreateCustomerAsync(admin, "Boot Co", "1 Boot Way", "boot@example.com", "5550001111");
            await CreateUserAsync(admin, "boot.viewer@racetech.test", "LabUser1!", "Customer", customerId);

            using var scope = _factory.Services.CreateScope();
            var users = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<RaceTech.Models.ApplicationUser>>();
            var adminUser = await users.FindByEmailAsync("admin.keep@racetech.test");
            await users.RemoveFromRoleAsync(adminUser, "Admin");

            await RaceTech.Services.IdentityBootstrap.SeedAsync(scope.ServiceProvider);

            var viewer = await users.FindByEmailAsync("boot.viewer@racetech.test");
            Assert.False(await users.IsInRoleAsync(viewer, "Admin"));
            Assert.True(await users.IsInRoleAsync(viewer, "Customer"));
            Assert.True(await users.IsInRoleAsync(adminUser, "Admin"));
        }

        [Fact]
        public async Task AdminCanCreateManageLockAndProtectLastAdmin()
        {
            var admin = await RegisterAsync("admin.users@racetech.test");
            var customerId = await CreateCustomerAsync(admin, "Linked Co", "1 Role Way", "linked@example.com", "5550001111");

            await CreateUserAsync(admin, "tech.one@racetech.test", "LabUser1!", "Technician", null);
            await CreateUserAsync(admin, "cust.one@racetech.test", "LabUser1!", "Customer", customerId);

            var users = await admin.GetStringAsync("/Admin/Users");
            Assert.Contains("tech.one@racetech.test", users);
            Assert.Contains("cust.one@racetech.test", users);
            Assert.Contains("Technician", users);
            Assert.Contains("Customer", users);
            Assert.Contains("Linked Co", users);

            var techId = ExtractManageId(users, "tech.one@racetech.test");
            var manage = await admin.GetStringAsync("/Admin/Users/Edit?id=" + techId);
            var token = ExtractToken(manage);
            var lockResponse = await admin.PostAsync("/Admin/Users/Edit?id=" + techId + "&handler=Lock", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
            lockResponse.EnsureSuccessStatusCode();
            var lockedList = await admin.GetStringAsync("/Admin/Users");
            Assert.Contains("Locked", lockedList);

            manage = await admin.GetStringAsync("/Admin/Users/Edit?id=" + techId);
            token = ExtractToken(manage);
            var unlockResponse = await admin.PostAsync("/Admin/Users/Edit?id=" + techId + "&handler=Unlock", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
            unlockResponse.EnsureSuccessStatusCode();

            manage = await admin.GetStringAsync("/Admin/Users/Edit?id=" + techId);
            token = ExtractToken(manage);
            var reset = await admin.PostAsync("/Admin/Users/Edit?handler=ResetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.Id"] = techId,
                ["Input.Email"] = "tech.one@racetech.test",
                ["Input.Role"] = "Technician",
                ["Input.NewPassword"] = "LabUser2!",
                ["__RequestVerificationToken"] = token
            }));
            reset.EnsureSuccessStatusCode();

            var techLogin = await LoginAsync("tech.one@racetech.test", "LabUser2!");
            var techHome = await techLogin.GetStringAsync("/");
            Assert.Contains("Lab Dashboard", techHome);

            var adminId = ExtractManageId(await admin.GetStringAsync("/Admin/Users"), "admin.users@racetech.test");
            var adminManage = await admin.GetStringAsync("/Admin/Users/Edit?id=" + adminId);
            token = ExtractToken(adminManage);
            var demote = await admin.PostAsync("/Admin/Users/Edit", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.Id"] = adminId,
                ["Input.Email"] = "admin.users@racetech.test",
                ["Input.Role"] = "Technician",
                ["__RequestVerificationToken"] = token
            }));
            var demoteHtml = await demote.Content.ReadAsStringAsync();
            Assert.Contains("last Admin", demoteHtml);
        }

        [Fact]
        public async Task TechnicianCannotSeeAnotherTechniciansRecords()
        {
            var admin = await RegisterAsync("admin.iso@racetech.test");
            await CreateUserAsync(admin, "tech.a@racetech.test", "LabUser1!", "Technician", null);
            await CreateUserAsync(admin, "tech.b@racetech.test", "LabUser1!", "Technician", null);

            var techA = await LoginAsync("tech.a@racetech.test", "LabUser1!");
            var customerA = await CreateCustomerAsync(techA, "Alpha Customer", "1 A St", "a@example.com", "5551110001");
            await CreateInstrumentAsync(techA, "ISO-A", customerA);

            var techB = await LoginAsync("tech.b@racetech.test", "LabUser1!");
            var customersB = await techB.GetStringAsync("/Shared/Customer_Data/Index");
            Assert.DoesNotContain("Alpha Customer", customersB);
            var instrumentsB = await techB.GetStringAsync("/Shared/Instrument_Data/Index");
            Assert.DoesNotContain("ISO-A", instrumentsB);

            var details = await techB.GetAsync("/Shared/Customer_Data/Details?id=" + customerA);
            await AssertDeniedAsync(details);

            var instrumentDetails = await techB.GetAsync("/Shared/Instrument_Data/Details?id=ISO-A");
            await AssertDeniedAsync(instrumentDetails);

            var token = ExtractToken(await techB.GetStringAsync("/Shared/Customer_Data/Create"));
            var sync = await PostSyncAsync(techB, token, new
            {
                items = new[]
                {
                    new
                    {
                        entityType = "Customer",
                        operation = "update",
                        clientSyncId = Guid.NewGuid().ToString(),
                        payload = new
                        {
                            customerName = "Hijack",
                            customerAddress = "Nope",
                            email = "nope@example.com",
                            mobile = 5550002222,
                            enrollmentCustomer = "2026-12-27"
                        }
                    }
                }
            });
            Assert.Equal(HttpStatusCode.OK, sync.StatusCode);
        }

        [Fact]
        public async Task TechnicianCannotSyncAnotherTechniciansMicrometerById()
        {
            var admin = await RegisterAsync("admin.micro@racetech.test");
            await CreateUserAsync(admin, "tech.micro.a@racetech.test", "LabUser1!", "Technician", null);
            await CreateUserAsync(admin, "tech.micro.b@racetech.test", "LabUser1!", "Technician", null);

            var techA = await LoginAsync("tech.micro.a@racetech.test", "LabUser1!");
            await CreateMicrometerAsync(techA, "MIC-OWNED", "SN-OWNED", "0-25", "0.01", "12");

            var techB = await LoginAsync("tech.micro.b@racetech.test", "LabUser1!");
            var token = ExtractToken(await techB.GetStringAsync("/Shared/Customer_Data/Create"));
            var sync = await PostSyncAsync(techB, token, new
            {
                items = new[]
                {
                    new
                    {
                        entityType = "Micrometer",
                        operation = "update",
                        clientSyncId = Guid.NewGuid().ToString(),
                        payload = new
                        {
                            micrometerID = "MIC-OWNED",
                            serial = "HIJACKED",
                            range = "0-50",
                            scale_Div = 0.01,
                            calFrecuency = 12,
                            enrollmentMicrometer = "2026-12-27"
                        }
                    }
                }
            });
            Assert.Equal(HttpStatusCode.OK, sync.StatusCode);
            using var doc = JsonDocument.Parse(await sync.Content.ReadAsStringAsync());
            var result = doc.RootElement.GetProperty("results")[0];
            Assert.Equal("error", result.GetProperty("status").GetString());
            Assert.Contains("another technician", result.GetProperty("error").GetString());

            var details = await techA.GetStringAsync("/Shared/Micrometer_Data/Details?id=MIC-OWNED");
            Assert.Contains("SN-OWNED", details);
            Assert.DoesNotContain("HIJACKED", details);
        }

        [Fact]
        public async Task CustomerIsViewOnlyAndScopedToLinkedCustomer()
        {
            var admin = await RegisterAsync("admin.view@racetech.test");
            var customerA = await CreateCustomerAsync(admin, "View Co", "9 View Rd", "view@example.com", "5552223333");
            var customerB = await CreateCustomerAsync(admin, "Other Co", "8 Other Rd", "other@example.com", "5552224444");
            await CreateInstrumentAsync(admin, "VIEW-1", customerA);
            await CreateInstrumentAsync(admin, "OTHER-1", customerB);
            await CreateUserAsync(admin, "viewer@racetech.test", "LabUser1!", "Customer", customerA);

            var viewer = await LoginAsync("viewer@racetech.test", "LabUser1!");
            var home = await viewer.GetStringAsync("/");
            Assert.Contains("Lab Dashboard", home);
            Assert.DoesNotContain("Add Instrument", home);
            Assert.DoesNotContain(">Admin<", home);

            var instruments = await viewer.GetStringAsync("/Shared/Instrument_Data/Index");
            Assert.Contains("VIEW-1", instruments);
            Assert.DoesNotContain("OTHER-1", instruments);
            Assert.DoesNotContain("Add Instrument", instruments);

            var other = await viewer.GetAsync("/Shared/Instrument_Data/Details?id=OTHER-1");
            await AssertDeniedAsync(other);

            var create = await viewer.GetAsync("/Shared/Instrument_Data/Create");
            await AssertDeniedAsync(create);
            var adminPage = await viewer.GetAsync("/Admin/Users");
            await AssertDeniedAsync(adminPage);

            var tokenPage = await viewer.GetStringAsync("/");
            var token = ExtractMetaToken(tokenPage);
            var sync = await PostSyncAsync(viewer, token, new { items = Array.Empty<object>() });
            Assert.Equal(HttpStatusCode.Forbidden, sync.StatusCode);
        }

        [Fact]
        public async Task TechnicianCannotOpenAdminPages()
        {
            var admin = await RegisterAsync("admin.gate@racetech.test");
            await CreateUserAsync(admin, "tech.gate@racetech.test", "LabUser1!", "Technician", null);
            var tech = await LoginAsync("tech.gate@racetech.test", "LabUser1!");
            var response = await tech.GetAsync("/Admin/Users");
            await AssertDeniedAsync(response);
        }

        private async Task<HttpClient> RegisterAsync(string email)
        {
            var client = CreateClient();
            var page = await client.GetStringAsync("/Identity/Account/Register");
            var token = ExtractToken(page);
            var response = await client.PostAsync("/Identity/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.Email"] = email,
                ["Input.Password"] = "LabUser1!",
                ["Input.ConfirmPassword"] = "LabUser1!",
                ["__RequestVerificationToken"] = token
            }));
            response.EnsureSuccessStatusCode();
            return client;
        }

        private async Task<HttpClient> LoginAsync(string email, string password)
        {
            var client = CreateClient();
            var page = await client.GetStringAsync("/Identity/Account/Login");
            var token = ExtractToken(page);
            var response = await client.PostAsync("/Identity/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.Email"] = email,
                ["Input.Password"] = password,
                ["Input.RememberMe"] = "false",
                ["__RequestVerificationToken"] = token
            }));
            response.EnsureSuccessStatusCode();
            return client;
        }

        private HttpClient CreateClient()
        {
            return _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = true,
                HandleCookies = true
            });
        }

        private static async Task CreateUserAsync(HttpClient admin, string email, string password, string role, string customerId)
        {
            var page = await admin.GetStringAsync("/Admin/Users/Create");
            var token = ExtractToken(page);
            var fields = new Dictionary<string, string>
            {
                ["Input.Email"] = email,
                ["Input.Password"] = password,
                ["Input.Role"] = role,
                ["__RequestVerificationToken"] = token
            };
            if (!string.IsNullOrWhiteSpace(customerId))
            {
                fields["Input.LinkedCustomerId"] = customerId;
            }

            var response = await admin.PostAsync("/Admin/Users/Create", new FormUrlEncodedContent(fields));
            response.EnsureSuccessStatusCode();
        }

        private static async Task<string> CreateCustomerAsync(HttpClient client, string name, string address, string email, string mobile)
        {
            var page = await client.GetStringAsync("/Shared/Customer_Data/Create");
            var token = ExtractToken(page);
            var response = await client.PostAsync("/Shared/Customer_Data/Create", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Customer.CustomerName"] = name,
                ["Customer.CustomerAddress"] = address,
                ["Customer.Email"] = email,
                ["Customer.Mobile"] = mobile,
                ["Customer.EnrollmentCustomer"] = "2026-12-27",
                ["__RequestVerificationToken"] = token
            }));
            response.EnsureSuccessStatusCode();
            var index = await client.GetStringAsync("/Shared/Customer_Data/Index");
            var match = Regex.Match(index, @"Customer_Data/Details\?id=(\d+)");
            Assert.True(match.Success);
            return match.Groups[1].Value;
        }

        private static async Task CreateMicrometerAsync(HttpClient client, string id, string serial, string range, string scale, string frequency)
        {
            var page = await client.GetStringAsync("/Shared/Micrometer_Data/Create");
            var token = ExtractToken(page);
            var response = await client.PostAsync("/Shared/Micrometer_Data/Create", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Micrometer.MicrometerID"] = id,
                ["Micrometer.Serial"] = serial,
                ["Micrometer.Range"] = range,
                ["Micrometer.Scale_Div"] = scale,
                ["Micrometer.CalFrecuency"] = frequency,
                ["Micrometer.EnrollmentMicrometer"] = "2026-12-27",
                ["__RequestVerificationToken"] = token
            }));
            response.EnsureSuccessStatusCode();
        }

        private static async Task CreateInstrumentAsync(HttpClient client, string id, string customerId)
        {
            var page = await client.GetStringAsync("/Shared/Instrument_Data/Create?dimensionId=1");
            var token = ExtractToken(page);
            var typeMatch = Regex.Match(page, @"<option[^>]*value=""(\d+)""[^>]*>Caliper</option>");
            Assert.True(typeMatch.Success, "Caliper type was not listed.");
            var response = await client.PostAsync("/Shared/Instrument_Data/Create", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Instrument.InstrumentID"] = id,
                ["Instrument.DimensionID"] = "1",
                ["Instrument.InstrumentTypeID"] = typeMatch.Groups[1].Value,
                ["Instrument.CustomerID"] = customerId,
                ["Instrument.Serial"] = "SN-" + id,
                ["Instrument.Manufacturer"] = "Lab",
                ["Instrument.Model"] = "C1",
                ["Instrument.Range"] = "0-150",
                ["Instrument.Resolution"] = "0.01",
                ["Instrument.Unit"] = "mm",
                ["Instrument.CalibrationIntervalMonths"] = "12",
                ["__RequestVerificationToken"] = token
            }));
            response.EnsureSuccessStatusCode();
        }

        private static string ExtractManageId(string html, string email)
        {
            var match = Regex.Match(html, Regex.Escape(email) + @"[\s\S]*?Admin/Users/Edit\?id=([^""]+)");
            Assert.True(match.Success, "Manage link for " + email + " was not found.");
            return Uri.UnescapeDataString(match.Groups[1].Value);
        }

        private static async Task<HttpResponseMessage> PostSyncAsync(HttpClient client, string token, object payload)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/api/sync/batch")
            {
                Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
            };
            request.Headers.Add("RequestVerificationToken", token);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            return await client.SendAsync(request);
        }

        private static async Task AssertDeniedAsync(HttpResponseMessage response)
        {
            if (response.StatusCode == HttpStatusCode.Forbidden || response.StatusCode == HttpStatusCode.NotFound)
            {
                return;
            }

            if (response.StatusCode == HttpStatusCode.Redirect)
            {
                var location = response.Headers.Location?.OriginalString ?? response.Headers.Location?.ToString() ?? string.Empty;
                Assert.Contains("AccessDenied", location);
                return;
            }

            var body = await response.Content.ReadAsStringAsync();
            Assert.True(
                body.Contains("Access denied") || body.Contains("Access Denied"),
                "Expected access to be denied, but got " + (int)response.StatusCode);
        }

        private static string ExtractToken(string html)
        {
            var match = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"|value=\"([^\"]+)\"[^>]*name=\"__RequestVerificationToken\"");
            Assert.True(match.Success, "Antiforgery token was not found.");
            return string.IsNullOrEmpty(match.Groups[1].Value) ? match.Groups[2].Value : match.Groups[1].Value;
        }

        private static string ExtractMetaToken(string html)
        {
            var match = Regex.Match(html, "name=\"request-verification-token\" content=\"([^\"]+)\"");
            Assert.True(match.Success, "Request verification meta token was not found.");
            return match.Groups[1].Value;
        }
    }
}
