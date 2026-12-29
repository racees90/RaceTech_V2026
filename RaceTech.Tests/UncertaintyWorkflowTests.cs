using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Xunit;

namespace RaceTech.Tests
{
    public class UncertaintyWorkflowTests : IDisposable
    {
        private readonly RaceTechAppFactory _factory;

        public UncertaintyWorkflowTests()
        {
            _factory = new RaceTechAppFactory();
        }

        public void Dispose()
        {
            _factory.Dispose();
        }

        [Fact]
        public async Task SeededModelIsListedAndCertificateSnapshotSurvivesModelEdits()
        {
            var client = await RegisterAsync("gum.admin@racetech.test");
            var modelsPage = await client.GetStringAsync("/Shared/UncertaintyModel_Data/Index");
            Assert.Contains("Micrometer / Caliper GUM Budget", modelsPage);
            Assert.Contains("Reference Gauge Block Uncertainty", await client.GetStringAsync("/Shared/UncertaintyModel_Data/Details?id=" + ExtractModelId(modelsPage)));

            var customerId = await CreateCustomerAsync(client, "GUM Labs", "4 GUM Way", "gum@example.com", "5554040404");
            await CreateInstrumentAsync(client, "GUM-1", customerId);
            var modelId = ExtractModelId(modelsPage);
            var calId = await CreateIsoCalibrationAsync(client, customerId, "GUM-1", modelId);

            var certificate = await client.GetStringAsync("/Shared/Calibration_Data/Details?id=" + calId);
            Assert.Contains("Micrometer / Caliper GUM Budget", certificate);
            Assert.Contains("data-coverage-k", certificate);
            Assert.Contains("data-expanded-u", certificate);
            Assert.DoesNotContain("Built-in Standard ISO Calculation", certificate);

            var editPage = await client.GetStringAsync("/Shared/UncertaintyModel_Data/Edit?id=" + modelId);
            var token = ExtractToken(editPage);
            var editResponse = await client.PostAsync("/Shared/UncertaintyModel_Data/Edit?id=" + modelId, new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["UncertaintyModel.UncertaintyModelID"] = modelId,
                ["UncertaintyModel.Name"] = "Edited GUM Budget",
                ["UncertaintyModel.DimensionID"] = "1",
                ["UncertaintyModel.Unit"] = "mm",
                ["UncertaintyModel.CoverageFactor"] = "3",
                ["UncertaintyModel.IncludeTypeA"] = "true",
                ["UncertaintyModel.IsActive"] = "true",
                ["Contributors[0].Name"] = "Changed Contributor",
                ["Contributors[0].Value"] = "0.5",
                ["Contributors[0].Distribution"] = "NormalDiv1",
                ["Contributors[0].Sensitivity"] = "1",
                ["__RequestVerificationToken"] = token
            }));
            editResponse.EnsureSuccessStatusCode();

            var afterEdit = await client.GetStringAsync("/Shared/Calibration_Data/Details?id=" + calId);
            Assert.Contains("Micrometer / Caliper GUM Budget", afterEdit);
            Assert.DoesNotContain("Edited GUM Budget", afterEdit);

            var deletePage = await client.GetStringAsync("/Shared/UncertaintyModel_Data/Delete?id=" + modelId);
            token = ExtractToken(deletePage);
            var deleteResponse = await client.PostAsync("/Shared/UncertaintyModel_Data/Delete?id=" + modelId, new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["UncertaintyModel.UncertaintyModelID"] = modelId,
                ["__RequestVerificationToken"] = token
            }));
            deleteResponse.EnsureSuccessStatusCode();

            var afterDelete = await client.GetStringAsync("/Shared/Calibration_Data/Details?id=" + calId);
            Assert.Contains("Micrometer / Caliper GUM Budget", afterDelete);
            Assert.Contains("Certificate of Calibration", afterDelete);
        }

        [Fact]
        public async Task CustomerCanReadModelsButCannotCreateThem()
        {
            var admin = await RegisterAsync("gum.owner@racetech.test");
            var customerId = await CreateCustomerAsync(admin, "View Labs", "5 View Way", "view@example.com", "5555050505");
            await CreateUserAsync(admin, "gum.viewer@racetech.test", customerId);

            var viewer = await LoginAsync("gum.viewer@racetech.test");
            var index = await viewer.GetAsync("/Shared/UncertaintyModel_Data/Index");
            index.EnsureSuccessStatusCode();
            var html = await index.Content.ReadAsStringAsync();
            Assert.Contains("Uncertainty Models", html);
            Assert.DoesNotContain("Add Uncertainty Model", html);

            var create = await viewer.GetAsync("/Shared/UncertaintyModel_Data/Create");
            await AssertDeniedAsync(create);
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

        private static string ExtractModelId(string html)
        {
            var match = Regex.Match(html, @"UncertaintyModel_Data/Details\?id=(\d+)");
            Assert.True(match.Success, "Uncertainty model id was not found.");
            return match.Groups[1].Value;
        }

        private async Task<HttpClient> RegisterAsync(string email)
        {
            var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = true,
                HandleCookies = true
            });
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

        private async Task<HttpClient> LoginAsync(string email)
        {
            var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
                HandleCookies = true
            });
            var page = await client.GetStringAsync("/Identity/Account/Login");
            var token = ExtractToken(page);
            var response = await client.PostAsync("/Identity/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.Email"] = email,
                ["Input.Password"] = "LabUser1!",
                ["Input.RememberMe"] = "false",
                ["__RequestVerificationToken"] = token
            }));
            Assert.True(response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.Redirect);
            client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = true,
                HandleCookies = true
            });
            page = await client.GetStringAsync("/Identity/Account/Login");
            token = ExtractToken(page);
            response = await client.PostAsync("/Identity/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.Email"] = email,
                ["Input.Password"] = "LabUser1!",
                ["Input.RememberMe"] = "false",
                ["__RequestVerificationToken"] = token
            }));
            response.EnsureSuccessStatusCode();
            return client;
        }

        private static async Task CreateUserAsync(HttpClient admin, string email, string customerId)
        {
            var page = await admin.GetStringAsync("/Admin/Users/Create");
            var token = ExtractToken(page);
            var response = await admin.PostAsync("/Admin/Users/Create", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.Email"] = email,
                ["Input.Password"] = "LabUser1!",
                ["Input.Role"] = "Customer",
                ["Input.LinkedCustomerId"] = customerId,
                ["__RequestVerificationToken"] = token
            }));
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

        private static async Task CreateInstrumentAsync(HttpClient client, string id, string customerId)
        {
            var page = await client.GetStringAsync("/Shared/Instrument_Data/Create?dimensionId=1");
            var token = ExtractToken(page);
            var typeMatch = Regex.Match(page, @"<option[^>]*value=""(\d+)""[^>]*>Caliper</option>");
            Assert.True(typeMatch.Success);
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

        private static async Task<string> CreateIsoCalibrationAsync(HttpClient client, string customerId, string instrumentId, string modelId)
        {
            var page = await client.GetStringAsync("/Shared/Calibration_Data/Create?instrumentId=" + instrumentId);
            Assert.Contains("Built-in Standard ISO Calculation", page);
            Assert.Contains("Micrometer / Caliper GUM Budget", page);
            var token = ExtractToken(page);
            var response = await client.PostAsync("/Shared/Calibration_Data/Create", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Calibration.CustomerID"] = customerId,
                ["Calibration.InstrumentID"] = instrumentId,
                ["Calibration.CalibrationStandard"] = "ISO",
                ["Calibration.UncertaintyModelID"] = modelId,
                ["Calibration.CalDate"] = "2026-12-27",
                ["Calibration.Tolerance"] = "0.05",
                ["Calibration.Unit"] = "mm",
                ["Calibration.Technician"] = "gum.admin@racetech.test",
                ["Points[0].PointNumber"] = "1",
                ["Points[0].Nominal"] = "10",
                ["Points[0].Reading1"] = "10.01",
                ["Points[0].Reading2"] = "10.00",
                ["Points[0].Reading3"] = "10.02",
                ["Points[1].PointNumber"] = "2",
                ["Points[1].Nominal"] = "20",
                ["Points[1].Reading1"] = "20.00",
                ["Points[1].Reading2"] = "20.01",
                ["Points[1].Reading3"] = "19.99",
                ["Points[2].PointNumber"] = "3",
                ["Points[2].Nominal"] = "30",
                ["Points[2].Reading1"] = "30.02",
                ["Points[2].Reading2"] = "30.01",
                ["Points[2].Reading3"] = "30.00",
                ["__RequestVerificationToken"] = token
            }));
            response.EnsureSuccessStatusCode();
            var html = await response.Content.ReadAsStringAsync();
            var match = Regex.Match(html, @"Certificate ID: CAL-(\d+)");
            Assert.True(match.Success, "Calibration id was not found after create.");
            return match.Groups[1].Value.TrimStart('0');
        }

        private static string ExtractToken(string html)
        {
            var match = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"|value=\"([^\"]+)\"[^>]*name=\"__RequestVerificationToken\"");
            Assert.True(match.Success, "Antiforgery token was not found.");
            return string.IsNullOrEmpty(match.Groups[1].Value) ? match.Groups[2].Value : match.Groups[1].Value;
        }
    }
}
