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
using Xunit;

namespace RaceTech.Tests
{
    public class LabWorkflowTests : IDisposable
    {
        private readonly RaceTechAppFactory _factory;

        public LabWorkflowTests()
        {
            _factory = new RaceTechAppFactory();
        }

        public void Dispose()
        {
            _factory.Dispose();
        }

        [Fact]
        public async Task HealthEndpointReturnsOk()
        {
            var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });

            var response = await client.GetAsync("/health");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Theory]
        [InlineData("/Shared/Customer_Data")]
        [InlineData("/Shared/Customer_Data/Index")]
        [InlineData("/Shared/Customer_Data/Create")]
        [InlineData("/Shared/Micrometer_Data/Index")]
        [InlineData("/Shared/Micrometer_Data/Create")]
        [InlineData("/Shared/Micrometer_Calibration_Data/Index")]
        [InlineData("/Shared/Micrometer_Calibration_Data/Create")]
        [InlineData("/Shared/Dimension_Data/Create")]
        [InlineData("/Shared/Instrument_Data/Create")]
        [InlineData("/Shared/Calibration_Data/Create")]
        public async Task UnauthenticatedCrudPagesRedirectToLogin(string path)
        {
            var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });

            var response = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Contains("/Identity/Account/Login", response.Headers.Location?.OriginalString ?? response.Headers.Location?.ToString());
        }

        [Fact]
        public async Task AuthenticatedUserCanCreateReadAndEditLabRecords()
        {
            var client = await CreateAuthenticatedClientAsync("lab.user@racetech.test");

            var customerId = await CreateCustomerAsync(client, "Acme Labs", "1 Lab Way", "acme@example.com", "5551112222");
            var customerDetails = await client.GetStringAsync("/Shared/Customer_Data/Details?id=" + customerId);
            Assert.Contains("Acme Labs", customerDetails);
            Assert.Contains("lab.user@racetech.test", customerDetails);

            await EditCustomerAsync(client, customerId, "Acme Labs Updated", "2 Lab Way", "acme@example.com", "5551112222");
            var editedCustomer = await client.GetStringAsync("/Shared/Customer_Data/Details?id=" + customerId);
            Assert.Contains("Acme Labs Updated", editedCustomer);
            Assert.Contains("Updated by", editedCustomer);
            Assert.Contains("lab.user@racetech.test", editedCustomer);

            await CreateMicrometerAsync(client, "MIC-100", "SN-100", "0-1 in", "0.0001", "12");
            var micrometerDetails = await client.GetStringAsync("/Shared/Micrometer_Data/Details?id=MIC-100");
            Assert.Contains("SN-100", micrometerDetails);
            Assert.Contains("lab.user@racetech.test", micrometerDetails);

            await EditMicrometerAsync(client, "MIC-100", "SN-100B", "0-1 in", "0.0001", "12");
            var editedMicrometer = await client.GetStringAsync("/Shared/Micrometer_Data/Details?id=MIC-100");
            Assert.Contains("SN-100B", editedMicrometer);

            var calibrationId = await CreateCalibrationAsync(client, customerId, "MIC-100");
            var calibrationDetails = await client.GetStringAsync("/Shared/Micrometer_Calibration_Data/Details?id=" + calibrationId);
            Assert.Contains("Acme Labs Updated", calibrationDetails);
            Assert.Contains("lab.user@racetech.test", calibrationDetails);

            await EditCalibrationAsync(client, calibrationId, customerId, "MIC-100");
            var editedCalibration = await client.GetStringAsync("/Shared/Micrometer_Calibration_Data/Details?id=" + calibrationId);
            Assert.Contains("Updated by", editedCalibration);
        }

        [Fact]
        public async Task CalibrationDetailsRendersDistinctPointLabelsAndPointFiveMath()
        {
            var client = await CreateAuthenticatedClientAsync("cal.user@racetech.test");
            var customerId = await CreateCustomerAsync(client, "Point Labs", "9 Gauge Rd", "points@example.com", "5553334444");
            await CreateMicrometerAsync(client, "MIC-PTS", "SN-PTS", "0-1 in", "0.0001", "6");
            var calibrationId = await CreateCalibrationAsync(
                client,
                customerId,
                "MIC-PTS",
                read10: "1.000",
                read11: "1.000",
                read12: "1.000",
                read13: "0.100",
                read14: "0.200",
                read15: "0.300");

            var html = await client.GetStringAsync("/Shared/Micrometer_Calibration_Data/Details?id=" + calibrationId);
            Assert.Contains("data-test-point=\"1\"", html);
            Assert.Contains("data-test-point=\"2\"", html);
            Assert.Contains("data-test-point=\"3\"", html);
            Assert.Contains("data-test-point=\"4\"", html);
            Assert.Contains("data-test-point=\"5\"", html);
            Assert.Contains(">4</th>", html);
            Assert.Contains(">5</th>", html);
            var pointFive = Regex.Match(html, "data-uncertainty-point=\"5\">([^<]+)</td>");
            Assert.True(pointFive.Success, "Point 5 uncertainty cell was not rendered.");
            Assert.Equal(0.1, double.Parse(pointFive.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), 5);
            var pointFour = Regex.Match(html, "data-uncertainty-point=\"4\">([^<]+)</td>");
            Assert.True(pointFour.Success, "Point 4 uncertainty cell was not rendered.");
            Assert.Equal(0.0, double.Parse(pointFour.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), 5);
        }

        [Fact]
        public async Task SyncBatchPersistsClientSyncIdAndDeduplicatesRetries()
        {
            var client = await CreateAuthenticatedClientAsync("sync.user@racetech.test");
            var token = await GetAntiForgeryTokenAsync(client, "/Shared/Customer_Data/Create");
            var clientSyncId = Guid.NewGuid().ToString();

            var payload = new
            {
                items = new[]
                {
                    new
                    {
                        entityType = "Customer",
                        operation = "create",
                        clientSyncId,
                        payload = new
                        {
                            customerName = "Offline Customer",
                            customerAddress = "WiFi Lane",
                            email = "offline@example.com",
                            mobile = 5557778888,
                            enrollmentCustomer = "2026-12-27"
                        }
                    }
                }
            };

            var first = await PostSyncAsync(client, token, payload);
            Assert.Equal(HttpStatusCode.OK, first.StatusCode);
            using var firstDoc = JsonDocument.Parse(await first.Content.ReadAsStringAsync());
            var firstResult = firstDoc.RootElement.GetProperty("results")[0];
            Assert.Equal("created", firstResult.GetProperty("status").GetString());
            var serverId = firstResult.GetProperty("serverId").GetString();

            var second = await PostSyncAsync(client, token, payload);
            Assert.Equal(HttpStatusCode.OK, second.StatusCode);
            using var secondDoc = JsonDocument.Parse(await second.Content.ReadAsStringAsync());
            var secondResult = secondDoc.RootElement.GetProperty("results")[0];
            Assert.True(secondResult.GetProperty("duplicate").GetBoolean());
            Assert.Equal(serverId, secondResult.GetProperty("serverId").GetString());

            var index = await client.GetStringAsync("/Shared/Customer_Data/Index");
            Assert.Single(Regex.Matches(index, @"Customer_Data/Details\?id=" + serverId));
            Assert.Contains("Offline Customer", index);
            var details = await client.GetStringAsync("/Shared/Customer_Data/Details?id=" + serverId);
            Assert.Contains("Offline Customer", details);
            Assert.Contains("sync.user@racetech.test", details);
        }

        [Fact]
        public async Task SyncBatchRejectsMoreThanOneHundredItems()
        {
            var client = await CreateAuthenticatedClientAsync("sync.limit@racetech.test");
            var token = await GetAntiForgeryTokenAsync(client, "/Shared/Customer_Data/Create");
            var items = Enumerable.Range(0, 101).Select(i => new
            {
                entityType = "Customer",
                operation = "create",
                clientSyncId = Guid.NewGuid().ToString(),
                payload = new { customerName = "Limit " + i }
            }).ToArray();

            var response = await PostSyncAsync(client, token, new { items });
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        private async Task<HttpClient> CreateAuthenticatedClientAsync(string email)
        {
            var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = true,
                HandleCookies = true
            });

            var registerPage = await client.GetStringAsync("/Identity/Account/Register");
            var token = ExtractToken(registerPage);
            var registerResponse = await client.PostAsync("/Identity/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.Email"] = email,
                ["Input.Password"] = "LabUser1!",
                ["Input.ConfirmPassword"] = "LabUser1!",
                ["__RequestVerificationToken"] = token
            }));
            registerResponse.EnsureSuccessStatusCode();
            return client;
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
            Assert.True(match.Success, "Customer details link was not found after create.");
            return match.Groups[1].Value;
        }

        private static async Task EditCustomerAsync(HttpClient client, string id, string name, string address, string email, string mobile)
        {
            var page = await client.GetStringAsync("/Shared/Customer_Data/Edit?id=" + id);
            var token = ExtractToken(page);
            var stamp = ExtractInputValue(page, "Customer.ConcurrencyStamp") ?? ExtractInputValue(page, "ConcurrencyStamp");
            var response = await client.PostAsync("/Shared/Customer_Data/Edit?id=" + id, new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Customer.CustomerID"] = id,
                ["Customer.CustomerName"] = name,
                ["Customer.CustomerAddress"] = address,
                ["Customer.Email"] = email,
                ["Customer.Mobile"] = mobile,
                ["Customer.EnrollmentCustomer"] = "2026-12-27",
                ["Customer.ConcurrencyStamp"] = stamp ?? string.Empty,
                ["__RequestVerificationToken"] = token
            }));
            response.EnsureSuccessStatusCode();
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

        private static async Task EditMicrometerAsync(HttpClient client, string id, string serial, string range, string scale, string frequency)
        {
            var page = await client.GetStringAsync("/Shared/Micrometer_Data/Edit?id=" + id);
            var token = ExtractToken(page);
            var stamp = ExtractInputValue(page, "Micrometer.ConcurrencyStamp") ?? ExtractInputValue(page, "ConcurrencyStamp");
            var response = await client.PostAsync("/Shared/Micrometer_Data/Edit?id=" + id, new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Micrometer.MicrometerID"] = id,
                ["Micrometer.Serial"] = serial,
                ["Micrometer.Range"] = range,
                ["Micrometer.Scale_Div"] = scale,
                ["Micrometer.CalFrecuency"] = frequency,
                ["Micrometer.EnrollmentMicrometer"] = "2026-12-27",
                ["Micrometer.ConcurrencyStamp"] = stamp ?? string.Empty,
                ["__RequestVerificationToken"] = token
            }));
            response.EnsureSuccessStatusCode();
        }

        private static async Task<string> CreateCalibrationAsync(
            HttpClient client,
            string customerId,
            string micrometerId,
            string read10 = "1.000",
            string read11 = "1.001",
            string read12 = "1.002",
            string read13 = "1.003",
            string read14 = "1.004",
            string read15 = "1.005")
        {
            var page = await client.GetStringAsync("/Shared/Micrometer_Calibration_Data/Create");
            var token = ExtractToken(page);
            var fields = CalibrationFields(customerId, micrometerId, token, read10, read11, read12, read13, read14, read15);
            var response = await client.PostAsync("/Shared/Micrometer_Calibration_Data/Create", new FormUrlEncodedContent(fields));
            response.EnsureSuccessStatusCode();
            var index = await client.GetStringAsync("/Shared/Micrometer_Calibration_Data/Index");
            var match = Regex.Match(index, @"Micrometer_Calibration_Data/Details\?id=(\d+)");
            Assert.True(match.Success, "Calibration details link was not found after create.");
            return match.Groups[1].Value;
        }

        private static async Task EditCalibrationAsync(HttpClient client, string id, string customerId, string micrometerId)
        {
            var page = await client.GetStringAsync("/Shared/Micrometer_Calibration_Data/Edit?id=" + id);
            Assert.Contains("select", page, StringComparison.OrdinalIgnoreCase);
            Assert.Contains(customerId, page);
            var token = ExtractToken(page);
            var stamp = ExtractInputValue(page, "Micrometer_Calibration.ConcurrencyStamp") ?? ExtractInputValue(page, "ConcurrencyStamp");
            var fields = CalibrationFields(customerId, micrometerId, token, "1.000", "1.001", "1.002", "1.003", "1.004", "1.005");
            fields["Micrometer_Calibration.ID"] = id;
            fields["Micrometer_Calibration.ConcurrencyStamp"] = stamp ?? string.Empty;
            var response = await client.PostAsync("/Shared/Micrometer_Calibration_Data/Edit?id=" + id, new FormUrlEncodedContent(fields));
            response.EnsureSuccessStatusCode();
        }

        private static Dictionary<string, string> CalibrationFields(
            string customerId,
            string micrometerId,
            string token,
            string read10,
            string read11,
            string read12,
            string read13,
            string read14,
            string read15)
        {
            return new Dictionary<string, string>
            {
                ["Micrometer_Calibration.CustomerID"] = customerId,
                ["Micrometer_Calibration.MicrometerID"] = micrometerId,
                ["Micrometer_Calibration.DimP1"] = "0.1",
                ["Micrometer_Calibration.DimP2"] = "0.2",
                ["Micrometer_Calibration.DimP3"] = "0.3",
                ["Micrometer_Calibration.DimP4"] = "0.4",
                ["Micrometer_Calibration.DimP5"] = "0.5",
                ["Micrometer_Calibration.Read1"] = "0.100",
                ["Micrometer_Calibration.Read2"] = "0.101",
                ["Micrometer_Calibration.Read3"] = "0.102",
                ["Micrometer_Calibration.Read4"] = "0.200",
                ["Micrometer_Calibration.Read5"] = "0.201",
                ["Micrometer_Calibration.Read6"] = "0.202",
                ["Micrometer_Calibration.Read7"] = "0.300",
                ["Micrometer_Calibration.Read8"] = "0.301",
                ["Micrometer_Calibration.Read9"] = "0.302",
                ["Micrometer_Calibration.Read10"] = read10,
                ["Micrometer_Calibration.Read11"] = read11,
                ["Micrometer_Calibration.Read12"] = read12,
                ["Micrometer_Calibration.Read13"] = read13,
                ["Micrometer_Calibration.Read14"] = read14,
                ["Micrometer_Calibration.Read15"] = read15,
                ["Micrometer_Calibration.CalDate"] = "2026-12-27",
                ["__RequestVerificationToken"] = token
            };
        }

        private static async Task<string> GetAntiForgeryTokenAsync(HttpClient client, string path)
        {
            var page = await client.GetStringAsync(path);
            return ExtractToken(page);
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

        private static string ExtractToken(string html)
        {
            var match = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"|value=\"([^\"]+)\"[^>]*name=\"__RequestVerificationToken\"");
            Assert.True(match.Success, "Antiforgery token was not found.");
            return string.IsNullOrEmpty(match.Groups[1].Value) ? match.Groups[2].Value : match.Groups[1].Value;
        }

        private static string ExtractInputValue(string html, string name)
        {
            var match = Regex.Match(html, "name=\"" + Regex.Escape(name) + "\"[^>]*value=\"([^\"]*)\"|value=\"([^\"]*)\"[^>]*name=\"" + Regex.Escape(name) + "\"");
            if (!match.Success)
            {
                return null;
            }

            return string.IsNullOrEmpty(match.Groups[1].Value) ? match.Groups[2].Value : match.Groups[1].Value;
        }
    }
}
