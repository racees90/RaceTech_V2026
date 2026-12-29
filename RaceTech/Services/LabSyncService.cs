using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Security.Claims;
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
        private readonly LabAccessService _access;
        private LabAccess _currentAccess;

        public LabSyncService(ApplicationDbContext context, LabAccessService access)
        {
            _context = context;
            _access = access;
        }

        public async Task<SyncBatchResponse> ApplyBatchAsync(SyncBatchRequest request, string userName, ClaimsPrincipal user = null)
        {
            var response = new SyncBatchResponse();
            if (request?.Items == null || request.Items.Count == 0)
            {
                return response;
            }

            _currentAccess = user == null ? null : await _access.GetAsync(user).ConfigureAwait(false);
            if (_currentAccess != null && !_currentAccess.CanWrite)
            {
                foreach (var item in request.Items)
                {
                    response.Results.Add(new SyncItemResult
                    {
                        ClientSyncId = item?.ClientSyncId,
                        EntityType = item?.EntityType,
                        Status = "error",
                        Error = "Customer accounts cannot sync write operations."
                    });
                }

                return response;
            }

            foreach (var item in OrderItems(request.Items))
            {
                response.Results.Add(await ApplyItemAsync(item, userName).ConfigureAwait(false));
            }

            return response;
        }

        private bool Owns(string createdBy)
        {
            if (_currentAccess == null || _currentAccess.IsAdmin)
            {
                return true;
            }

            return string.Equals(createdBy, _currentAccess.UserName, StringComparison.OrdinalIgnoreCase);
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
            if (string.Equals(entityType, "Dimension", StringComparison.OrdinalIgnoreCase))
            {
                return 0;
            }

            if (string.Equals(entityType, "InstrumentType", StringComparison.OrdinalIgnoreCase))
            {
                return 1;
            }

            if (string.Equals(entityType, "Customer", StringComparison.OrdinalIgnoreCase))
            {
                return 2;
            }

            if (string.Equals(entityType, "Micrometer", StringComparison.OrdinalIgnoreCase)
                || string.Equals(entityType, "Instrument", StringComparison.OrdinalIgnoreCase))
            {
                return 3;
            }

            if (string.Equals(entityType, "Calibration", StringComparison.OrdinalIgnoreCase)
                || string.Equals(entityType, "Micrometer_Calibration", StringComparison.OrdinalIgnoreCase)
                || string.Equals(entityType, "InstrumentCalibration", StringComparison.OrdinalIgnoreCase))
            {
                return 4;
            }

            return 5;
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
                if (string.Equals(item.EntityType, "Dimension", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(item.EntityType, "InstrumentType", StringComparison.OrdinalIgnoreCase))
                {
                    if (_currentAccess != null && !_currentAccess.CanManageCatalog)
                    {
                        result.Status = "error";
                        result.Error = "Only an Admin can sync catalog changes.";
                        return result;
                    }
                }

                if (string.Equals(item.EntityType, "Dimension", StringComparison.OrdinalIgnoreCase))
                {
                    return await ApplyDimensionAsync(item, operation, userName).ConfigureAwait(false);
                }

                if (string.Equals(item.EntityType, "InstrumentType", StringComparison.OrdinalIgnoreCase))
                {
                    return await ApplyInstrumentTypeAsync(item, operation, userName).ConfigureAwait(false);
                }

                if (string.Equals(item.EntityType, "Instrument", StringComparison.OrdinalIgnoreCase))
                {
                    return await ApplyInstrumentAsync(item, operation, userName).ConfigureAwait(false);
                }

                if (string.Equals(item.EntityType, "InstrumentCalibration", StringComparison.OrdinalIgnoreCase))
                {
                    return await ApplyInstrumentCalibrationAsync(item, operation, userName).ConfigureAwait(false);
                }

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

            if (existing != null && !Owns(existing.CreatedBy))
            {
                throw new InvalidOperationException("You cannot sync another technician's customer.");
            }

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

            if (existingBySync != null && !Owns(existingBySync.CreatedBy))
            {
                throw new InvalidOperationException("You cannot sync another technician's micrometer.");
            }

            if (existingBySync != null && string.Equals(operation, "create", StringComparison.OrdinalIgnoreCase))
            {
                return Duplicate("Micrometer", item.ClientSyncId, existingBySync.MicrometerID);
            }

            var payload = Deserialize<Micrometer>(item.Payload);
            ValidateMicrometer(payload);

            var existingById = await _context.Micrometer
                .FirstOrDefaultAsync(m => m.MicrometerID == payload.MicrometerID)
                .ConfigureAwait(false);

            if (existingById != null && !Owns(existingById.CreatedBy))
            {
                throw new InvalidOperationException("You cannot sync another technician's micrometer.");
            }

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

            if (existing != null && !Owns(existing.CreatedBy))
            {
                throw new InvalidOperationException("You cannot sync another technician's calibration.");
            }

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

            if (!Owns(customer.CreatedBy) && _currentAccess != null && !_currentAccess.IsAdmin)
            {
                throw new InvalidOperationException("You cannot sync a calibration for another technician's customer.");
            }

            var micrometer = await _context.Micrometer
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.MicrometerID == payload.MicrometerID)
                .ConfigureAwait(false);
            if (micrometer == null)
            {
                throw new InvalidOperationException("The selected micrometer does not exist on the server yet.");
            }

            if (!Owns(micrometer.CreatedBy) && _currentAccess != null && !_currentAccess.IsAdmin)
            {
                throw new InvalidOperationException("You cannot sync a calibration for another technician's micrometer.");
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

        private async Task<SyncItemResult> ApplyDimensionAsync(SyncItemRequest item, string operation, string userName)
        {
            var existing = await _context.Dimension
                .FirstOrDefaultAsync(d => d.ClientSyncId == item.ClientSyncId)
                .ConfigureAwait(false);
            if (existing != null && string.Equals(operation, "create", StringComparison.OrdinalIgnoreCase))
            {
                return Duplicate("Dimension", item.ClientSyncId, existing.DimensionID.ToString(CultureInfo.InvariantCulture));
            }

            var payload = Deserialize<Dimension>(item.Payload);
            if (string.IsNullOrWhiteSpace(payload.Name) || string.IsNullOrWhiteSpace(payload.Units) || string.IsNullOrWhiteSpace(payload.DefaultUnit))
            {
                throw new InvalidOperationException("Dimension payload is missing required fields.");
            }

            if (existing == null)
            {
                payload.DimensionID = 0;
                payload.IsActive = true;
                payload.ClientSyncId = item.ClientSyncId;
                AuditStamp.MarkCreated(payload, userName);
                _context.Dimension.Add(payload);
                await _context.SaveChangesAsync().ConfigureAwait(false);
                return Created("Dimension", item.ClientSyncId, payload.DimensionID.ToString(CultureInfo.InvariantCulture));
            }

            existing.Name = payload.Name;
            existing.Description = payload.Description;
            existing.Units = payload.Units;
            existing.DefaultUnit = payload.DefaultUnit;
            existing.DefaultTolerance = payload.DefaultTolerance;
            existing.Icon = payload.Icon;
            existing.ColorAccent = payload.ColorAccent;
            AuditStamp.MarkUpdated(existing, userName);
            await _context.SaveChangesAsync().ConfigureAwait(false);
            return Updated("Dimension", item.ClientSyncId, existing.DimensionID.ToString(CultureInfo.InvariantCulture));
        }

        private async Task<SyncItemResult> ApplyInstrumentTypeAsync(SyncItemRequest item, string operation, string userName)
        {
            var existing = await _context.InstrumentType
                .FirstOrDefaultAsync(t => t.ClientSyncId == item.ClientSyncId)
                .ConfigureAwait(false);
            if (existing != null && string.Equals(operation, "create", StringComparison.OrdinalIgnoreCase))
            {
                return Duplicate("InstrumentType", item.ClientSyncId, existing.InstrumentTypeID.ToString(CultureInfo.InvariantCulture));
            }

            var payload = Deserialize<InstrumentType>(item.Payload);
            if (payload.DimensionID <= 0 || string.IsNullOrWhiteSpace(payload.Name))
            {
                throw new InvalidOperationException("Tool type payload is missing required fields.");
            }

            var dimensionExists = await _context.Dimension.AnyAsync(d => d.DimensionID == payload.DimensionID).ConfigureAwait(false);
            if (!dimensionExists)
            {
                throw new InvalidOperationException("The selected dimension does not exist on the server yet.");
            }

            if (existing == null)
            {
                payload.InstrumentTypeID = 0;
                payload.IsActive = true;
                payload.Dimension = null;
                payload.ClientSyncId = item.ClientSyncId;
                AuditStamp.MarkCreated(payload, userName);
                _context.InstrumentType.Add(payload);
                await _context.SaveChangesAsync().ConfigureAwait(false);
                return Created("InstrumentType", item.ClientSyncId, payload.InstrumentTypeID.ToString(CultureInfo.InvariantCulture));
            }

            existing.Name = payload.Name;
            existing.Description = payload.Description;
            existing.DimensionID = payload.DimensionID;
            AuditStamp.MarkUpdated(existing, userName);
            await _context.SaveChangesAsync().ConfigureAwait(false);
            return Updated("InstrumentType", item.ClientSyncId, existing.InstrumentTypeID.ToString(CultureInfo.InvariantCulture));
        }

        private async Task<SyncItemResult> ApplyInstrumentAsync(SyncItemRequest item, string operation, string userName)
        {
            var existing = await _context.Instrument
                .FirstOrDefaultAsync(i => i.ClientSyncId == item.ClientSyncId)
                .ConfigureAwait(false);
            if (existing != null && !Owns(existing.CreatedBy))
            {
                throw new InvalidOperationException("You cannot sync another technician's instrument.");
            }

            if (existing != null && string.Equals(operation, "create", StringComparison.OrdinalIgnoreCase))
            {
                return Duplicate("Instrument", item.ClientSyncId, existing.InstrumentID);
            }

            var payload = Deserialize<Instrument>(item.Payload);
            if (string.IsNullOrWhiteSpace(payload.InstrumentID)
                || string.IsNullOrWhiteSpace(payload.Serial)
                || string.IsNullOrWhiteSpace(payload.Range)
                || payload.DimensionID <= 0
                || payload.InstrumentTypeID <= 0)
            {
                throw new InvalidOperationException("Instrument payload is missing required fields.");
            }

            if (existing == null)
            {
                payload.IsActive = true;
                payload.ClientSyncId = item.ClientSyncId;
                payload.Dimension = null;
                payload.InstrumentType = null;
                payload.Customer = null;
                if (payload.CustomerID.HasValue && payload.CustomerID.Value <= 0)
                {
                    payload.CustomerID = null;
                }

                if (!payload.NextDueDate.HasValue)
                {
                    payload.NextDueDate = InstrumentCalibrationMath.ComputeNextDue(DateTime.Today, payload.CalibrationIntervalMonths);
                }

                AuditStamp.MarkCreated(payload, userName);
                _context.Instrument.Add(payload);
                await _context.SaveChangesAsync().ConfigureAwait(false);
                return Created("Instrument", item.ClientSyncId, payload.InstrumentID);
            }

            existing.Serial = payload.Serial;
            existing.Manufacturer = payload.Manufacturer;
            existing.Model = payload.Model;
            existing.Range = payload.Range;
            existing.Resolution = payload.Resolution;
            existing.Unit = payload.Unit;
            existing.CalibrationIntervalMonths = payload.CalibrationIntervalMonths;
            AuditStamp.MarkUpdated(existing, userName);
            await _context.SaveChangesAsync().ConfigureAwait(false);
            return Updated("Instrument", item.ClientSyncId, existing.InstrumentID);
        }

        private async Task<SyncItemResult> ApplyInstrumentCalibrationAsync(SyncItemRequest item, string operation, string userName)
        {
            var existing = await _context.InstrumentCalibration
                .Include(c => c.Points)
                .FirstOrDefaultAsync(c => c.ClientSyncId == item.ClientSyncId)
                .ConfigureAwait(false);
            if (existing != null && !Owns(existing.CreatedBy))
            {
                throw new InvalidOperationException("You cannot sync another technician's calibration.");
            }

            if (existing != null && string.Equals(operation, "create", StringComparison.OrdinalIgnoreCase))
            {
                return Duplicate("InstrumentCalibration", item.ClientSyncId, existing.ID.ToString(CultureInfo.InvariantCulture));
            }

            var payload = Deserialize<InstrumentCalibrationSyncPayload>(item.Payload);
            if (payload.CustomerID <= 0 || string.IsNullOrWhiteSpace(payload.InstrumentID) || payload.CalDate == default)
            {
                throw new InvalidOperationException("Calibration payload is missing a valid customer, instrument, or date.");
            }

            var customer = await _context.Customer.AsNoTracking().FirstOrDefaultAsync(c => c.CustomerID == payload.CustomerID).ConfigureAwait(false);
            var instrument = await _context.Instrument
                .Include(i => i.InstrumentType)
                .Include(i => i.Dimension)
                .FirstOrDefaultAsync(i => i.InstrumentID == payload.InstrumentID)
                .ConfigureAwait(false);
            if (customer == null || instrument == null || instrument.IsDeleted)
            {
                throw new InvalidOperationException("The selected customer or instrument does not exist on the server yet.");
            }

            if (_currentAccess != null && !_currentAccess.IsAdmin
                && (!Owns(customer.CreatedBy) || !Owns(instrument.CreatedBy)))
            {
                throw new InvalidOperationException("You cannot sync a calibration for another technician's records.");
            }

            var inputs = payload.Points ?? new List<CalibrationPointInput>();
            var standard = CalibrationStandards.Normalize(payload.CalibrationStandard);
            var uncertainty = await CalibrationUncertainty.ResolveAsync(_context, instrument, standard, payload.UncertaintyModelID).ConfigureAwait(false);
            var computed = CalibrationUncertainty.BuildPoints(inputs, payload.Tolerance > 0 ? payload.Tolerance : 0.01, standard, uncertainty);
            if (existing == null)
            {
                var calibration = new InstrumentCalibration
                {
                    InstrumentID = payload.InstrumentID,
                    CustomerID = payload.CustomerID,
                    DimensionID = instrument.DimensionID,
                    CalDate = payload.CalDate,
                    Unit = string.IsNullOrWhiteSpace(payload.Unit) ? instrument.Unit : payload.Unit,
                    Tolerance = payload.Tolerance > 0 ? payload.Tolerance : 0.01,
                    Technician = payload.Technician,
                    Notes = payload.Notes,
                    CustomerName = customer.CustomerName,
                    CalibrationStandard = standard,
                    PassFail = InstrumentCalibrationMath.OverallPassFail(computed, standard),
                    AsFoundPassFail = CalibrationStandards.IsUsa(standard) ? InstrumentCalibrationMath.OverallAsFound(computed) : null,
                    AsLeftPassFail = CalibrationStandards.IsUsa(standard) ? InstrumentCalibrationMath.OverallAsLeft(computed) : null,
                    Points = computed,
                    ClientSyncId = item.ClientSyncId
                };
                CalibrationSnapshot.Apply(calibration, instrument, customer, instrument.Dimension);
                CalibrationUncertainty.ApplyToCalibration(calibration, standard, uncertainty, computed);
                AuditStamp.MarkCreated(calibration, userName);
                instrument.LastCalibrationDate = calibration.CalDate;
                instrument.NextDueDate = InstrumentCalibrationMath.ComputeNextDue(calibration.CalDate, instrument.CalibrationIntervalMonths);
                _context.InstrumentCalibration.Add(calibration);
                await _context.SaveChangesAsync().ConfigureAwait(false);
                return Created("InstrumentCalibration", item.ClientSyncId, calibration.ID.ToString(CultureInfo.InvariantCulture));
            }

            existing.CustomerID = payload.CustomerID;
            existing.InstrumentID = payload.InstrumentID;
            existing.CustomerName = customer.CustomerName;
            existing.CalDate = payload.CalDate;
            existing.Notes = payload.Notes;
            existing.CalibrationStandard = standard;
            existing.PassFail = InstrumentCalibrationMath.OverallPassFail(computed, standard);
            existing.AsFoundPassFail = CalibrationStandards.IsUsa(standard) ? InstrumentCalibrationMath.OverallAsFound(computed) : null;
            existing.AsLeftPassFail = CalibrationStandards.IsUsa(standard) ? InstrumentCalibrationMath.OverallAsLeft(computed) : null;
            CalibrationSnapshot.Apply(existing, instrument, customer, instrument.Dimension);
            CalibrationUncertainty.ApplyToCalibration(existing, standard, uncertainty, computed);
            AuditStamp.MarkUpdated(existing, userName);
            await _context.SaveChangesAsync().ConfigureAwait(false);
            return Updated("InstrumentCalibration", item.ClientSyncId, existing.ID.ToString(CultureInfo.InvariantCulture));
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

    public class InstrumentCalibrationSyncPayload
    {
        public string InstrumentID { get; set; }
        public int CustomerID { get; set; }
        public DateTime CalDate { get; set; }
        public string Unit { get; set; }
        public double Tolerance { get; set; }
        public string Technician { get; set; }
        public string Notes { get; set; }
        public string CalibrationStandard { get; set; }
        public int? UncertaintyModelID { get; set; }
        public List<CalibrationPointInput> Points { get; set; }
    }
}
