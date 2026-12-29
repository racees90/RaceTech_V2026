using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Xunit;

namespace RaceTech.Tests
{
    public class CalibrationWorkflowTests : IDisposable
    {
        private readonly RaceTechAppFactory _factory;

        public CalibrationWorkflowTests()
        {
            _factory = new RaceTechAppFactory();
        }

        public void Dispose()
        {
            _factory.Dispose();
        }

        [Fact]
        public async Task IsoAndUsaCertificatesRenderTheirOwnColumns()
        {
            var client = await RegisterAsync("cal.modes@racetech.test");
            var customerId = await CreateCustomerAsync(client, "Mode Labs", "1 Mode Way", "mode@example.com", "5551010101");
            await CreateInstrumentAsync(client, "ISO-1", customerId);
            await CreateInstrumentAsync(client, "USA-1", customerId);

            var isoId = await CreateCalibrationAsync(client, customerId, "ISO-1", "ISO");
            var iso = await client.GetStringAsync("/Shared/Calibration_Data/Details?id=" + isoId);
            Assert.Contains("ISO/IEC 17025", iso);
            Assert.Contains("data-iso-table", iso);
            Assert.Contains("Uncertainty U (k=", iso);
            Assert.Contains("Built-in Standard ISO Calculation", iso);
            Assert.Contains("data-uncertainty-point=\"1\"", iso);
            Assert.DoesNotContain("data-usa-table", iso);

            var usaId = await CreateCalibrationAsync(client, customerId, "USA-1", "USA");
            var usa = await client.GetStringAsync("/Shared/Calibration_Data/Details?id=" + usaId);
            Assert.Contains("USA Standard", usa);
            Assert.Contains("data-usa-table", usa);
            Assert.Contains("As Found", usa);
            Assert.Contains("As Left", usa);
            Assert.DoesNotContain("Uncertainty U (k=2)", usa);
            Assert.DoesNotContain("data-uncertainty-point", usa);
        }

        [Fact]
        public async Task DeletedInstrumentKeepsCertificateAndCustomerAccess()
        {
            var admin = await RegisterAsync("retire.admin@racetech.test");
            var customerId = await CreateCustomerAsync(admin, "Keep Co", "2 Keep Rd", "keep@example.com", "5552020202");
            await CreateInstrumentAsync(admin, "KEEP-1", customerId);
            var calId = await CreateCalibrationAsync(admin, customerId, "KEEP-1", "ISO");

            var deletePage = await admin.GetStringAsync("/Shared/Instrument_Data/Delete?id=KEEP-1");
            var token = ExtractToken(deletePage);
            var deleteResponse = await admin.PostAsync("/Shared/Instrument_Data/Delete?id=KEEP-1", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Instrument.InstrumentID"] = "KEEP-1",
                ["__RequestVerificationToken"] = token
            }));
            deleteResponse.EnsureSuccessStatusCode();

            var catalog = await admin.GetStringAsync("/Shared/Instrument_Data/Index");
            Assert.DoesNotContain("KEEP-1", catalog);

            var certificate = await admin.GetStringAsync("/Shared/Calibration_Data/Details?id=" + calId);
            Assert.Contains("Certificate of Calibration", certificate);
            Assert.Contains("KEEP-1", certificate);
            Assert.Contains("Keep Co", certificate);
            Assert.Contains("SN-KEEP-1", certificate);
            Assert.Contains("Retired / Deleted Tool", certificate);
            Assert.Contains("Print certificate", certificate);

            await CreateUserAsync(admin, "keep.viewer@racetech.test", customerId);
            var viewer = await LoginAsync("keep.viewer@racetech.test");
            var customerCert = await viewer.GetStringAsync("/Shared/Calibration_Data/Details?id=" + calId);
            Assert.Contains("KEEP-1", customerCert);
            Assert.Contains("Keep Co", customerCert);
            Assert.Contains("Retired / Deleted Tool", customerCert);
            var customerCatalog = await viewer.GetStringAsync("/Shared/Instrument_Data/Index");
            Assert.DoesNotContain("KEEP-1", customerCatalog);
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
                AllowAutoRedirect = true,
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

        private static async Task<string> CreateCalibrationAsync(HttpClient client, string customerId, string instrumentId, string standard)
        {
            var page = await client.GetStringAsync("/Shared/Calibration_Data/Create?instrumentId=" + instrumentId);
            var token = ExtractToken(page);
            var fields = new Dictionary<string, string>
            {
                ["Calibration.CustomerID"] = customerId,
                ["Calibration.InstrumentID"] = instrumentId,
                ["Calibration.CalibrationStandard"] = standard,
                ["Calibration.CalDate"] = "2026-12-27",
                ["Calibration.Tolerance"] = "0.05",
                ["Calibration.Unit"] = "mm",
                ["Calibration.Technician"] = "cal.modes@racetech.test",
                ["Points[0].PointNumber"] = "1",
                ["Points[0].Nominal"] = "10",
                ["Points[1].PointNumber"] = "2",
                ["Points[1].Nominal"] = "20",
                ["Points[2].PointNumber"] = "3",
                ["Points[2].Nominal"] = "30",
                ["__RequestVerificationToken"] = token
            };

            if (standard == "USA")
            {
                fields["Points[0].AsFoundReading"] = "10.01";
                fields["Points[0].AsLeftReading"] = "10.00";
                fields["Points[1].AsFoundReading"] = "20.02";
                fields["Points[1].AsLeftReading"] = "20.01";
                fields["Points[2].AsFoundReading"] = "30.00";
                fields["Points[2].AsLeftReading"] = "30.00";
            }
            else
            {
                fields["Points[0].Reading1"] = "10.01";
                fields["Points[0].Reading2"] = "10.00";
                fields["Points[0].Reading3"] = "10.02";
                fields["Points[1].Reading1"] = "20.00";
                fields["Points[1].Reading2"] = "20.01";
                fields["Points[1].Reading3"] = "19.99";
                fields["Points[2].Reading1"] = "30.02";
                fields["Points[2].Reading2"] = "30.01";
                fields["Points[2].Reading3"] = "30.00";
            }

            var response = await client.PostAsync("/Shared/Calibration_Data/Create", new FormUrlEncodedContent(fields));
            response.EnsureSuccessStatusCode();
            var html = await response.Content.ReadAsStringAsync();
            var match = Regex.Match(html, @"Certificate ID: CAL-(\d+)");
            if (!match.Success)
            {
                var index = await client.GetStringAsync("/Shared/Calibration_Data/Index");
                match = Regex.Match(index, @"Calibration_Data/Details\?id=(\d+)");
            }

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
