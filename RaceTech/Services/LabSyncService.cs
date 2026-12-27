using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using RaceTech.Data;
using RaceTech.Models;
using RaceTech.Sync;

namespace RaceTech.Services
{
    public class LabSyncService
    {
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly ApplicationDbContext _context;

        public LabSyncService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<SyncBatchResponse> ApplyBatchAsync(SyncBatchRequest request, string userName)
        {
            var response = new SyncBatchResponse();
            if (request?.Items == null || request.Items.Count == 0)
            {
                return response;
            }

            foreach (var item in OrderItems(request.Items))
            {
                response.Results.Add(await ApplyItemAsync(item, userName).ConfigureAwait(false));
            }

            return response;
        }

        private static IEnumerable<SyncItemRequest> OrderItems(IEnumerable<SyncItemRequest> items)
        {
            return items
                .Select((item, index) => new { item, index })
                .OrderBy(entry => EntityOrder(entry.item?.EntityType))
                .ThenBy(entry => entry.index)
                .Select(entry => entry.item);
        }

        private static int EntityOrder(string entityType)
        {
            if (string.Equals(entityType, "Customer", StringComparison.OrdinalIgnoreCase))
            {
                return 0;
            }

            if (string.Equals(entityType, "Micrometer", StringComparison.OrdinalIgnoreCase))
            {
                return 1;
            }

            if (string.Equals(entityType, "Calibration", StringComparison.OrdinalIgnoreCase)
                || string.Equals(entityType, "Micrometer_Calibration", StringComparison.OrdinalIgnoreCase))
            {
                return 2;
            }

            return 3;
        }

        private async Task<SyncItemResult> ApplyItemAsync(SyncItemRequest item, string userName)
        {
            var result = new SyncItemResult
            {
                ClientSyncId = item?.ClientSyncId,
                EntityType = item?.EntityType
            };

            if (item == null || string.IsNullOrWhiteSpace(item.ClientSyncId))
            {
                result.Status = "error";
                result.Error = "ClientSyncId is required.";
                return result;
            }

            if (!Guid.TryParse(item.ClientSyncId, out _))
            {
                result.Status = "error";
                result.Error = "ClientSyncId must be a GUID.";
                return result;
            }

            var operation = string.IsNullOrWhiteSpace(item.Operation) ? "create" : item.Operation.Trim();

            try
            {
                if (string.Equals(item.EntityType, "Customer", StringComparison.OrdinalIgnoreCase))
                {
                    return await ApplyCustomerAsync(item, operation, userName).ConfigureAwait(false);
                }

                if (string.Equals(item.EntityType, "Micrometer", StringComparison.OrdinalIgnoreCase))
                {
                    return await ApplyMicrometerAsync(item, operation, userName).ConfigureAwait(false);
                }

                if (string.Equals(item.EntityType, "Calibration", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(item.EntityType, "Micrometer_Calibration", StringComparison.OrdinalIgnoreCase))
                {
                    return await ApplyCalibrationAsync(item, operation, userName).ConfigureAwait(false);
                }

                result.Status = "error";
                result.Error = "Unsupported entity type.";
                return result;
            }
            catch (Exception ex)
            {
                result.Status = "error";
                result.Error = ex.Message;
                return result;
            }
        }

        private async Task<SyncItemResult> ApplyCustomerAsync(SyncItemRequest item, string operation, string userName)
        {
            var existing = await _context.Customer
                .FirstOrDefaultAsync(c => c.ClientSyncId == item.ClientSyncId)
                .ConfigureAwait(false);

            if (existing != null && string.Equals(operation, "create", StringComparison.OrdinalIgnoreCase))
            {
                return Duplicate("Customer", item.ClientSyncId, existing.CustomerID.ToString(CultureInfo.InvariantCulture));
            }

            var payload = Deserialize<Customer>(item.Payload);
            ValidateCustomer(payload);

            if (existing == null)
            {
                payload.CustomerID = 0;
                payload.ClientSyncId = item.ClientSyncId;
                AuditStamp.MarkCreated(payload, userName);
                _context.Customer.Add(payload);
                await _context.SaveChangesAsync().ConfigureAwait(false);
                return Created("Customer", item.ClientSyncId, payload.CustomerID.ToString(CultureInfo.InvariantCulture));
            }

            existing.CustomerName = payload.CustomerName;
            existing.CustomerAddress = payload.CustomerAddress;
            existing.Email = payload.Email;
            existing.Mobile = payload.Mobile;
            existing.EnrollmentCustomer = payload.EnrollmentCustomer;
            AuditStamp.MarkUpdated(existing, userName);
            await _context.SaveChangesAsync().ConfigureAwait(false);
            return Updated("Customer", item.ClientSyncId, existing.CustomerID.ToString(CultureInfo.InvariantCulture));
        }

        private async Task<SyncItemResult> ApplyMicrometerAsync(SyncItemRequest item, string operation, string userName)
        {
            var existingBySync = await _context.Micrometer
                .FirstOrDefaultAsync(m => m.ClientSyncId == item.ClientSyncId)
                .ConfigureAwait(false);

            if (existingBySync != null && string.Equals(operation, "create", StringComparison.OrdinalIgnoreCase))
            {
                return Duplicate("Micrometer", item.ClientSyncId, existingBySync.MicrometerID);
            }

            var payload = Deserialize<Micrometer>(item.Payload);
            ValidateMicrometer(payload);

            var existingById = await _context.Micrometer
                .FirstOrDefaultAsync(m => m.MicrometerID == payload.MicrometerID)
                .ConfigureAwait(false);

            if (existingBySync == null && existingById == null)
            {
                payload.ClientSyncId = item.ClientSyncId;
                AuditStamp.MarkCreated(payload, userName);
                _context.Micrometer.Add(payload);
                await _context.SaveChangesAsync().ConfigureAwait(false);
                return Created("Micrometer", item.ClientSyncId, payload.MicrometerID);
            }

            var target = existingBySync ?? existingById;
            if (existingBySync == null && existingById != null
                && string.Equals(operation, "create", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(existingById.ClientSyncId)
                && !string.Equals(existingById.ClientSyncId, item.ClientSyncId, StringComparison.OrdinalIgnoreCase))
            {
                return new SyncItemResult
                {
                    ClientSyncId = item.ClientSyncId,
                    EntityType = "Micrometer",
                    Status = "error",
                    Error = "A micrometer with this ID already exists."
                };
            }

            target.Serial = payload.Serial;
            target.Range = payload.Range;
            target.Scale_Div = payload.Scale_Div;
            target.CalFrecuency = payload.CalFrecuency;
            target.EnrollmentMicrometer = payload.EnrollmentMicrometer;
            if (string.IsNullOrWhiteSpace(target.ClientSyncId))
            {
                target.ClientSyncId = item.ClientSyncId;
            }

            AuditStamp.MarkUpdated(target, userName);
            await _context.SaveChangesAsync().ConfigureAwait(false);
            return existingBySync == null && string.Equals(operation, "create", StringComparison.OrdinalIgnoreCase)
                ? Duplicate("Micrometer", item.ClientSyncId, target.MicrometerID)
                : Updated("Micrometer", item.ClientSyncId, target.MicrometerID);
        }

        private async Task<SyncItemResult> ApplyCalibrationAsync(SyncItemRequest item, string operation, string userName)
        {
            var existing = await _context.Micrometer_Calibration
                .FirstOrDefaultAsync(c => c.ClientSyncId == item.ClientSyncId)
                .ConfigureAwait(false);

            if (existing != null && string.Equals(operation, "create", StringComparison.OrdinalIgnoreCase))
            {
                return Duplicate("Calibration", item.ClientSyncId, existing.ID.ToString(CultureInfo.InvariantCulture));
            }

            var payload = Deserialize<Micrometer_Calibration>(item.Payload);
            ValidateCalibration(payload);

            var customer = await _context.Customer
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.CustomerID == payload.CustomerID)
                .ConfigureAwait(false);
            if (customer == null)
            {
                throw new InvalidOperationException("The selected customer does not exist on the server yet.");
            }

            var micrometerExists = await _context.Micrometer
                .AsNoTracking()
                .AnyAsync(m => m.MicrometerID == payload.MicrometerID)
                .ConfigureAwait(false);
            if (!micrometerExists)
            {
                throw new InvalidOperationException("The selected micrometer does not exist on the server yet.");
            }

            payload.CustomerName = customer.CustomerName;

            if (existing == null)
            {
                payload.ID = 0;
                payload.ClientSyncId = item.ClientSyncId;
                payload.Customer = null;
                payload.Micrometer = null;
                AuditStamp.MarkCreated(payload, userName);
                _context.Micrometer_Calibration.Add(payload);
                await _context.SaveChangesAsync().ConfigureAwait(false);
                return Created("Calibration", item.ClientSyncId, payload.ID.ToString(CultureInfo.InvariantCulture));
            }

            existing.CustomerID = payload.CustomerID;
            existing.MicrometerID = payload.MicrometerID;
            existing.CustomerName = payload.CustomerName;
            existing.DimP1 = payload.DimP1;
            existing.DimP2 = payload.DimP2;
            existing.DimP3 = payload.DimP3;
            existing.DimP4 = payload.DimP4;
            existing.DimP5 = payload.DimP5;
            existing.Read1 = payload.Read1;
            existing.Read2 = payload.Read2;
            existing.Read3 = payload.Read3;
            existing.Read4 = payload.Read4;
            existing.Read5 = payload.Read5;
            existing.Read6 = payload.Read6;
            existing.Read7 = payload.Read7;
            existing.Read8 = payload.Read8;
            existing.Read9 = payload.Read9;
            existing.Read10 = payload.Read10;
            existing.Read11 = payload.Read11;
            existing.Read12 = payload.Read12;
            existing.Read13 = payload.Read13;
            existing.Read14 = payload.Read14;
            existing.Read15 = payload.Read15;
            existing.CalDate = payload.CalDate;
            AuditStamp.MarkUpdated(existing, userName);
            await _context.SaveChangesAsync().ConfigureAwait(false);
            return Updated("Calibration", item.ClientSyncId, existing.ID.ToString(CultureInfo.InvariantCulture));
        }

        private static T Deserialize<T>(JsonElement payload)
        {
            if (payload.ValueKind == JsonValueKind.Undefined || payload.ValueKind == JsonValueKind.Null)
            {
                throw new InvalidOperationException("Payload is required.");
            }

            var value = JsonSerializer.Deserialize<T>(payload.GetRawText(), JsonOptions);
            if (value == null)
            {
                throw new InvalidOperationException("Payload could not be read.");
            }

            return value;
        }

        private static void ValidateCustomer(Customer customer)
        {
            if (string.IsNullOrWhiteSpace(customer.CustomerName)
                || string.IsNullOrWhiteSpace(customer.CustomerAddress)
                || string.IsNullOrWhiteSpace(customer.Email)
                || customer.Mobile <= 0
                || customer.EnrollmentCustomer == default)
            {
                throw new InvalidOperationException("Customer payload is missing required fields.");
            }
        }

        private static void ValidateMicrometer(Micrometer micrometer)
        {
            if (string.IsNullOrWhiteSpace(micrometer.MicrometerID)
                || string.IsNullOrWhiteSpace(micrometer.Serial)
                || string.IsNullOrWhiteSpace(micrometer.Range)
                || micrometer.Scale_Div <= 0
                || micrometer.CalFrecuency < 1
                || micrometer.EnrollmentMicrometer == default)
            {
                throw new InvalidOperationException("Micrometer payload is missing required fields.");
            }
        }

        private static void ValidateCalibration(Micrometer_Calibration calibration)
        {
            if (calibration.CustomerID <= 0
                || string.IsNullOrWhiteSpace(calibration.MicrometerID)
                || calibration.CalDate == default)
            {
                throw new InvalidOperationException("Calibration payload is missing a valid customer, micrometer, or date.");
            }
        }

        private static SyncItemResult Created(string entityType, string clientSyncId, string serverId) =>
            new SyncItemResult
            {
                EntityType = entityType,
                ClientSyncId = clientSyncId,
                Status = "created",
                ServerId = serverId
            };

        private static SyncItemResult Updated(string entityType, string clientSyncId, string serverId) =>
            new SyncItemResult
            {
                EntityType = entityType,
                ClientSyncId = clientSyncId,
                Status = "updated",
                ServerId = serverId
            };

        private static SyncItemResult Duplicate(string entityType, string clientSyncId, string serverId) =>
            new SyncItemResult
            {
                EntityType = entityType,
                ClientSyncId = clientSyncId,
                Status = "duplicate",
                Duplicate = true,
                ServerId = serverId
            };
    }
}
