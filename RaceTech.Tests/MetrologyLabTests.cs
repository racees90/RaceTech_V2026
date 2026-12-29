using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Xunit;

namespace RaceTech.Tests
{
    public class MetrologyLabTests : IDisposable
    {
        private readonly RaceTechAppFactory _factory;

        public MetrologyLabTests()
        {
            _factory = new RaceTechAppFactory();
        }

        public void Dispose()
        {
            _factory.Dispose();
        }

        [Theory]
        [InlineData("/Shared/Dimension_Data/Index")]
        [InlineData("/Shared/Instrument_Data/Index")]
        [InlineData("/Shared/Calibration_Data/Index")]
        [InlineData("/Search")]
        public async Task UnauthenticatedCatalogPagesRedirectToLogin(string path)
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
        public async Task StartupSeedsStarterDimensions()
        {
            var client = await CreateAuthenticatedClientAsync("seed.user@racetech.test");
            var html = await client.GetStringAsync("/Shared/Dimension_Data/Index");
            Assert.Contains("Dimensional", html);
            Assert.Contains("Force", html);
            Assert.Contains("Temperature", html);
            Assert.Contains("mm, in", html);
        }

        [Fact]
        public async Task UserCanCreateDimensionInstrumentAndPassingCalibration()
        {
            var client = await CreateAuthenticatedClientAsync("metro.user@racetech.test");
            var customerId = await CreateCustomerAsync(client, "Torque House", "4 Bench Rd", "torque@example.com", "5558889999");

            var dimensionPage = await client.GetStringAsync("/Shared/Dimension_Data/Create");
            var dimensionToken = ExtractToken(dimensionPage);
            var dimensionResponse = await client.PostAsync("/Shared/Dimension_Data/Create", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Dimension.Name"] = "Torque",
                ["Dimension.Description"] = "Rotational force tools",
                ["Dimension.Units"] = "N·m, lbf·ft",
                ["Dimension.DefaultUnit"] = "N·m",
                ["Dimension.DefaultTolerance"] = "0.2",
                ["Dimension.Icon"] = "τ",
                ["Dimension.ColorAccent"] = "#a78bfa",
                ["__RequestVerificationToken"] = dimensionToken
            }));
            dimensionResponse.EnsureSuccessStatusCode();
            var dimensions = await client.GetStringAsync("/Shared/Dimension_Data/Index");
            Assert.Contains("Torque", dimensions);
            var dimensionId = Regex.Match(dimensions, @"Torque[\s\S]*?Dimension_Data/Details\?id=(\d+)").Groups[1].Value;
            Assert.False(string.IsNullOrWhiteSpace(dimensionId), "Torque dimension details link was not found.");

            var typePage = await client.GetStringAsync("/Shared/InstrumentType_Data/Create?dimensionId=" + dimensionId);
            var typeToken = ExtractToken(typePage);
            var typeResponse = await client.PostAsync("/Shared/InstrumentType_Data/Create", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["InstrumentType.DimensionID"] = dimensionId,
                ["InstrumentType.Name"] = "Bench Torque Wrench",
                ["InstrumentType.Description"] = "Click type",
                ["__RequestVerificationToken"] = typeToken
            }));
            typeResponse.EnsureSuccessStatusCode();

            var details = await client.GetStringAsync("/Shared/Dimension_Data/Details?id=" + dimensionId);
            Assert.Contains("Bench Torque Wrench", details);
            var typeIdMatch = Regex.Match(await client.GetStringAsync("/Shared/Instrument_Data/Create?dimensionId=" + dimensionId), @"<option[^>]*value=""(\d+)""[^>]*>Bench Torque Wrench</option>");
            Assert.True(typeIdMatch.Success, "Bench Torque Wrench option was not rendered.");
            var typeId = typeIdMatch.Groups[1].Value;

            var instrumentPage = await client.GetStringAsync("/Shared/Instrument_Data/Create");
            var instrumentToken = ExtractToken(instrumentPage);
            var instrumentResponse = await client.PostAsync("/Shared/Instrument_Data/Create", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Instrument.InstrumentID"] = "TQ-100",
                ["Instrument.DimensionID"] = dimensionId,
                ["Instrument.InstrumentTypeID"] = typeId,
                ["Instrument.CustomerID"] = customerId,
                ["Instrument.Serial"] = "SN-TQ-100",
                ["Instrument.Manufacturer"] = "RaceTools",
                ["Instrument.Model"] = "TW-50",
                ["Instrument.Range"] = "10-50",
                ["Instrument.Resolution"] = "0.1",
                ["Instrument.Unit"] = "N·m",
                ["Instrument.CalibrationIntervalMonths"] = "12",
                ["__RequestVerificationToken"] = instrumentToken
            }));
            instrumentResponse.EnsureSuccessStatusCode();
            var instrumentIndex = await client.GetStringAsync("/Shared/Instrument_Data/Index");
            Assert.Contains("TQ-100", instrumentIndex);
            var instrumentDetails = await client.GetStringAsync("/Shared/Instrument_Data/Details?id=TQ-100");
            Assert.Contains("SN-TQ-100", instrumentDetails);
            Assert.Contains("metro.user@racetech.test", instrumentDetails);

            var calPage = await client.GetStringAsync("/Shared/Calibration_Data/Create?instrumentId=TQ-100");
            var calToken = ExtractToken(calPage);
            var calResponse = await client.PostAsync("/Shared/Calibration_Data/Create", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Calibration.CustomerID"] = customerId,
                ["Calibration.InstrumentID"] = "TQ-100",
                ["Calibration.CalDate"] = "2026-12-27",
                ["Calibration.Tolerance"] = "0.2",
                ["Calibration.Unit"] = "N·m",
                ["Calibration.Technician"] = "metro.user@racetech.test",
                ["Calibration.Notes"] = "Bench check",
                ["Points[0].PointNumber"] = "1",
                ["Points[0].Nominal"] = "10",
                ["Points[0].Reading1"] = "10.05",
                ["Points[0].Reading2"] = "10.04",
                ["Points[0].Reading3"] = "10.06",
                ["Points[1].PointNumber"] = "2",
                ["Points[1].Nominal"] = "20",
                ["Points[1].Reading1"] = "20.01",
                ["Points[1].Reading2"] = "20.00",
                ["Points[1].Reading3"] = "19.99",
                ["Points[2].PointNumber"] = "3",
                ["Points[2].Nominal"] = "30",
                ["Points[2].Reading1"] = "30.02",
                ["Points[2].Reading2"] = "30.01",
                ["Points[2].Reading3"] = "30.00",
                ["__RequestVerificationToken"] = calToken
            }));
            calResponse.EnsureSuccessStatusCode();
            var certificate = await calResponse.Content.ReadAsStringAsync();
            if (!certificate.Contains("Certificate of Calibration"))
            {
                var index = await client.GetStringAsync("/Shared/Calibration_Data/Index");
                var id = Regex.Match(index, @"Calibration_Data/Details\?id=(\d+)").Groups[1].Value;
                certificate = await client.GetStringAsync("/Shared/Calibration_Data/Details?id=" + id);
            }

            Assert.Contains("Certificate of Calibration", certificate);
            Assert.Contains("data-pass-fail=\"Pass\"", certificate);
            Assert.Contains("TQ-100", certificate);
            Assert.Contains("metro.user@racetech.test", certificate);
            var error = Regex.Match(certificate, "data-error-point=\"1\">([^<]+)</td>");
            Assert.True(error.Success);
            Assert.Equal(0.05, double.Parse(error.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), 5);

            var dashboard = await client.GetStringAsync("/");
            Assert.Contains("Lab Dashboard", dashboard);
            Assert.Contains("Total Instruments", dashboard);
            Assert.Contains("Active Dimensions", dashboard);
            Assert.Contains("Overall Pass Rate", dashboard);
            Assert.Contains("TQ-100", dashboard);
        }

        [Fact]
        public async Task DashboardQueriesIncludeSeededDimensionsAndCustomers()
        {
            var client = await CreateAuthenticatedClientAsync("dash.user@racetech.test");
            await CreateCustomerAsync(client, "Dash Labs", "1 Metric Ave", "dash@example.com", "5551212121");
            var html = await client.GetStringAsync("/");
            Assert.Contains("data-metric=\"dimensions\"", html);
            Assert.Contains("data-metric=\"customers\"", html);
            Assert.Contains("Instruments by Dimension", html);
            Assert.Contains("Recent Calibrations", html);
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

        private static string ExtractToken(string html)
        {
            var match = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"|value=\"([^\"]+)\"[^>]*name=\"__RequestVerificationToken\"");
            Assert.True(match.Success, "Antiforgery token was not found.");
            return string.IsNullOrEmpty(match.Groups[1].Value) ? match.Groups[2].Value : match.Groups[1].Value;
        }
    }
}
