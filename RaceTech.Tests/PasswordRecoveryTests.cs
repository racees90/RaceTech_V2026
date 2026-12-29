using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using RaceTech.Services;
using Xunit;

namespace RaceTech.Tests
{
    public class PasswordRecoveryTests
    {
        [Fact]
        public void SmtpTlsModesMapToStartTlsAndImplicitTls()
        {
            Assert.Equal(MailKit.Security.SecureSocketOptions.StartTls, EmailSender.ResolveSecureSocketOptions("StartTls", 587));
            Assert.Equal(MailKit.Security.SecureSocketOptions.SslOnConnect, EmailSender.ResolveSecureSocketOptions("SslOnConnect", 465));
            Assert.Equal(MailKit.Security.SecureSocketOptions.None, EmailSender.ResolveSecureSocketOptions("None", 2525));
        }

        [Fact]
        public void ResetEmailKeepsAClickableLinkAndEncodesUserValues()
        {
            var html = PasswordResetEmail.Html("https://lab.example/reset?code=abc&x=1", "user+lab@example.com");
            Assert.Contains("href=\"https://lab.example/reset?code=abc&amp;x=1\"", html);
            Assert.Contains("user+lab@example.com", html);
            Assert.DoesNotContain("&lt;a href", html);
            var text = PasswordResetEmail.Text("https://lab.example/reset?code=abc", "user@example.com");
            Assert.Contains("https://lab.example/reset?code=abc", text);
        }

        [Fact]
        public async Task ForgotPasswordWithoutEmailTellsTheUserToContactAnAdministrator()
        {
            using var factory = new RaceTechAppFactory();
            var client = factory.CreateClient();
            await RegisterAsync(client, "recover.none@racetech.test");
            var page = await client.GetStringAsync("/Identity/Account/ForgotPassword");
            Assert.Contains("Contact your administrator", page);
            Assert.DoesNotContain("Send reset link", page);
        }

        [Fact]
        public async Task PasswordResetFlowWorksOnceThenRejectsReuseAndUnknownAccountsLookTheSame()
        {
            using var smtp = new LocalSmtpServer();
            using var factory = CreateSmtpFactory(smtp, tokenMinutes: 60, maxRequests: 20);
            var setup = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = true, HandleCookies = true });
            await RegisterAsync(setup, "recover.user@racetech.test");

            var anonymous = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = true, HandleCookies = true });
            var unknown = await SubmitForgotAsync(anonymous, "missing.user@racetech.test");
            var known = await SubmitForgotAsync(anonymous, "recover.user@racetech.test");
            Assert.Contains("If an account exists", unknown);
            Assert.Contains("If an account exists", known);
            Assert.DoesNotContain("recover.user@racetech.test", unknown);

            await WaitForMessagesAsync(smtp, 1);
            var message = DecodeSmtpMessage(smtp.Messages.Last());
            Assert.Contains("Reset your RaceTech password", message);
            Assert.Contains("Choose a new password", message);
            Assert.Contains("https://lab.example.test/Identity/Account/ResetPassword?code=", message);
            Assert.DoesNotContain("&lt;a href", message);

            var link = ExtractResetLink(message);
            var resetPage = await anonymous.GetStringAsync(link);
            Assert.Contains("Reset password", resetPage);
            var token = ExtractToken(resetPage);
            var code = ExtractInputValue(resetPage, "Input.Code");
            var reset = await anonymous.PostAsync("/Identity/Account/ResetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.Email"] = "recover.user@racetech.test",
                ["Input.Password"] = "LabUser2!",
                ["Input.ConfirmPassword"] = "LabUser2!",
                ["Input.Code"] = code,
                ["__RequestVerificationToken"] = token
            }));
            reset.EnsureSuccessStatusCode();
            Assert.Contains("Password updated", await reset.Content.ReadAsStringAsync());

            var reusePage = await anonymous.GetStringAsync(link);
            token = ExtractToken(reusePage);
            var reuse = await anonymous.PostAsync("/Identity/Account/ResetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.Email"] = "recover.user@racetech.test",
                ["Input.Password"] = "LabUser3!",
                ["Input.ConfirmPassword"] = "LabUser3!",
                ["Input.Code"] = code,
                ["__RequestVerificationToken"] = token
            }));
            var reuseHtml = await reuse.Content.ReadAsStringAsync();
            Assert.Contains("invalid or has expired", reuseHtml);

            var login = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = true, HandleCookies = true });
            await LoginAsync(login, "recover.user@racetech.test", "LabUser2!");
            var home = await login.GetStringAsync("/");
            Assert.Contains("Lab Dashboard", home);
        }

        [Fact]
        public async Task ExpiredResetTokenIsRejected()
        {
            using var smtp = new LocalSmtpServer();
            using var factory = CreateSmtpFactory(smtp, tokenMinutes: 60, maxRequests: 20, extra: new Dictionary<string, string>
            {
                ["PasswordReset:TokenLifetimeSeconds"] = "2"
            });
            var setup = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = true, HandleCookies = true });
            await RegisterAsync(setup, "recover.expire@racetech.test");

            var anonymous = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = true, HandleCookies = true });
            await SubmitForgotAsync(anonymous, "recover.expire@racetech.test");
            await WaitForMessagesAsync(smtp, 1);
            var link = ExtractResetLink(smtp.Messages.Last());
            await Task.Delay(3000);

            var resetPage = await anonymous.GetStringAsync(link);
            var response = await anonymous.PostAsync("/Identity/Account/ResetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.Email"] = "recover.expire@racetech.test",
                ["Input.Password"] = "LabUser2!",
                ["Input.ConfirmPassword"] = "LabUser2!",
                ["Input.Code"] = ExtractInputValue(resetPage, "Input.Code"),
                ["__RequestVerificationToken"] = ExtractToken(resetPage)
            }));
            Assert.Contains("invalid or has expired", await response.Content.ReadAsStringAsync());
        }

        [Fact]
        public async Task LockedAccountCannotResetPassword()
        {
            using var smtp = new LocalSmtpServer();
            using var factory = CreateSmtpFactory(smtp, tokenMinutes: 60, maxRequests: 20);
            var admin = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = true, HandleCookies = true });
            await RegisterAsync(admin, "recover.admin@racetech.test");
            await CreateUserAsync(admin, "recover.locked@racetech.test");

            var users = await admin.GetStringAsync("/Admin/Users");
            var id = ExtractManageId(users, "recover.locked@racetech.test");
            var edit = await admin.GetStringAsync("/Admin/Users/Edit?id=" + id);
            var lockResponse = await admin.PostAsync("/Admin/Users/Edit?id=" + id + "&handler=Lock", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractToken(edit)
            }));
            lockResponse.EnsureSuccessStatusCode();

            var anonymous = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = true, HandleCookies = true });
            var confirmation = await SubmitForgotAsync(anonymous, "recover.locked@racetech.test");
            Assert.Contains("If an account exists", confirmation);
            await Task.Delay(400);
            Assert.Empty(smtp.Messages);
        }

        [Fact]
        public async Task ForgotPasswordRequestsAreRateLimitedWithoutRevealingTheAccount()
        {
            using var smtp = new LocalSmtpServer();
            using var factory = CreateSmtpFactory(smtp, tokenMinutes: 60, maxRequests: 2);
            var setup = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = true, HandleCookies = true });
            await RegisterAsync(setup, "recover.limit@racetech.test");

            var anonymous = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = true, HandleCookies = true });
            Assert.Contains("If an account exists", await SubmitForgotAsync(anonymous, "recover.limit@racetech.test"));
            Assert.Contains("If an account exists", await SubmitForgotAsync(anonymous, "recover.limit@racetech.test"));
            Assert.Contains("If an account exists", await SubmitForgotAsync(anonymous, "recover.limit@racetech.test"));
            await WaitForMessagesAsync(smtp, 1);
            Assert.True(smtp.Messages.Count <= 2);
        }

        [Fact]
        public async Task SignedInCustomerCanOpenChangePassword()
        {
            using var factory = new RaceTechAppFactory();
            var admin = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = true, HandleCookies = true });
            await RegisterAsync(admin, "recover.owner@racetech.test");
            var customerId = await CreateCustomerAsync(admin);
            await CreateUserAsync(admin, "recover.viewer@racetech.test", customerId);

            var viewer = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = true, HandleCookies = true });
            await LoginAsync(viewer, "recover.viewer@racetech.test", "LabUser1!");
            var page = await viewer.GetAsync("/Identity/Account/ChangePassword");
            page.EnsureSuccessStatusCode();
            Assert.Contains("Change password", await page.Content.ReadAsStringAsync());
        }

        private static RaceTechAppFactory CreateSmtpFactory(LocalSmtpServer smtp, int tokenMinutes, int maxRequests, Dictionary<string, string> extra = null)
        {
            var values = extra ?? new Dictionary<string, string>();
            values["Smtp:Host"] = "127.0.0.1";
            values["Smtp:Port"] = smtp.Port.ToString();
            values["Smtp:FromAddress"] = "noreply@racetech.test";
            values["Smtp:FromName"] = "RaceTech";
            values["Smtp:TlsMode"] = "None";
            values["PasswordReset:PublicBaseUrl"] = "https://lab.example.test";
            values["PasswordReset:TokenLifetimeMinutes"] = tokenMinutes.ToString();
            values["PasswordReset:MaxRequestsPerWindow"] = maxRequests.ToString();
            values["PasswordReset:WindowMinutes"] = "15";
            return new RaceTechAppFactory(values);
        }

        private static async Task WaitForMessagesAsync(LocalSmtpServer smtp, int count)
        {
            for (var i = 0; i < 40; i++)
            {
                if (smtp.Messages.Count >= count)
                {
                    return;
                }

                await Task.Delay(100);
            }

            Assert.True(smtp.Messages.Count >= count, "The test SMTP server did not receive the reset email.");
        }

        private static string DecodeSmtpMessage(string message)
        {
            var decoded = (message ?? string.Empty).Replace("=\r\n", string.Empty).Replace("=\n", string.Empty).Replace("=3D", "=");
            foreach (Match match in Regex.Matches(decoded, @"(?is)Content-Transfer-Encoding:\s*base64\s*\r?\n(?:.*\r?\n)*?\r?\n([A-Za-z0-9+/=\r\n]+)"))
            {
                try
                {
                    var raw = Convert.FromBase64String(Regex.Replace(match.Groups[1].Value, @"\s+", string.Empty));
                    decoded += "\n" + System.Text.Encoding.UTF8.GetString(raw);
                }
                catch (FormatException)
                {
                }
            }

            return decoded;
        }

        private static string ExtractResetLink(string message)
        {
            var decoded = DecodeSmtpMessage(message);
            var match = Regex.Match(decoded, @"https://lab\.example\.test/Identity/Account/ResetPassword\?code=[A-Za-z0-9_\-]+");
            Assert.True(match.Success, "The reset email did not contain a clickable reset link.");
            return match.Value.Replace("https://lab.example.test", string.Empty);
        }

        private static async Task<string> SubmitForgotAsync(HttpClient client, string email)
        {
            var page = await client.GetStringAsync("/Identity/Account/ForgotPassword");
            var response = await client.PostAsync("/Identity/Account/ForgotPassword", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.Email"] = email,
                ["__RequestVerificationToken"] = ExtractToken(page)
            }));
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync();
        }

        private static async Task RegisterAsync(HttpClient client, string email)
        {
            var page = await client.GetStringAsync("/Identity/Account/Register");
            var response = await client.PostAsync("/Identity/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.Email"] = email,
                ["Input.Password"] = "LabUser1!",
                ["Input.ConfirmPassword"] = "LabUser1!",
                ["__RequestVerificationToken"] = ExtractToken(page)
            }));
            response.EnsureSuccessStatusCode();
        }

        private static async Task LoginAsync(HttpClient client, string email, string password)
        {
            var page = await client.GetStringAsync("/Identity/Account/Login");
            var response = await client.PostAsync("/Identity/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.Email"] = email,
                ["Input.Password"] = password,
                ["Input.RememberMe"] = "false",
                ["__RequestVerificationToken"] = ExtractToken(page)
            }));
            response.EnsureSuccessStatusCode();
        }

        private static async Task CreateUserAsync(HttpClient admin, string email, string customerId = null)
        {
            var page = await admin.GetStringAsync("/Admin/Users/Create");
            var fields = new Dictionary<string, string>
            {
                ["Input.Email"] = email,
                ["Input.Password"] = "LabUser1!",
                ["Input.Role"] = string.IsNullOrWhiteSpace(customerId) ? "Technician" : "Customer",
                ["__RequestVerificationToken"] = ExtractToken(page)
            };
            if (!string.IsNullOrWhiteSpace(customerId))
            {
                fields["Input.LinkedCustomerId"] = customerId;
            }

            var response = await admin.PostAsync("/Admin/Users/Create", new FormUrlEncodedContent(fields));
            response.EnsureSuccessStatusCode();
        }

        private static async Task<string> CreateCustomerAsync(HttpClient client)
        {
            var page = await client.GetStringAsync("/Shared/Customer_Data/Create");
            var response = await client.PostAsync("/Shared/Customer_Data/Create", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Customer.CustomerName"] = "Recover Co",
                ["Customer.CustomerAddress"] = "1 Recover Way",
                ["Customer.Email"] = "recover@example.com",
                ["Customer.Mobile"] = "5551212121",
                ["Customer.EnrollmentCustomer"] = "2026-12-27",
                ["__RequestVerificationToken"] = ExtractToken(page)
            }));
            response.EnsureSuccessStatusCode();
            var index = await client.GetStringAsync("/Shared/Customer_Data/Index");
            var match = Regex.Match(index, @"Customer_Data/Details\?id=(\d+)");
            Assert.True(match.Success);
            return match.Groups[1].Value;
        }

        private static string ExtractManageId(string html, string email)
        {
            var match = Regex.Match(html, Regex.Escape(email) + @"[\s\S]*?Admin/Users/Edit\?id=([^""]+)");
            Assert.True(match.Success);
            return Uri.UnescapeDataString(match.Groups[1].Value);
        }

        private static string ExtractToken(string html)
        {
            var match = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"|value=\"([^\"]+)\"[^>]*name=\"__RequestVerificationToken\"");
            Assert.True(match.Success, "Antiforgery token was not found.");
            return string.IsNullOrEmpty(match.Groups[1].Value) ? match.Groups[2].Value : match.Groups[1].Value;
        }

        private static string ExtractInputValue(string html, string name)
        {
            var match = Regex.Match(html, "name=\"" + Regex.Escape(name) + "\"[^>]*value=\"([^\"]*)\"|value=\"([^\"]*)\"[^>]*name=\"" + Regex.Escape(name) + "\"");
            Assert.True(match.Success, name + " was not found.");
            var value = string.IsNullOrEmpty(match.Groups[1].Value) ? match.Groups[2].Value : match.Groups[1].Value;
            return System.Net.WebUtility.HtmlDecode(value);
        }
    }
}
