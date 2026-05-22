using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPremises.API.Data;
using SmartPremises.API.DTOs;
using SmartPremises.API.Models;
using SmartPremises.API.Services;
namespace SmartPremises.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DevicesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public DevicesController(AppDbContext context)
        {
            _context = context;
        }

        // POST api/devices/scan
        [HttpPost("scan")]
        public async Task<IActionResult> ScanDevice(DeviceScanDto dto)
        {
            var device = await _context.Devices
                .FirstOrDefaultAsync(d => d.DeviceHash == dto.DeviceHash);

            if (device == null)
            {
                device = new Device
                {
                    DeviceHash = dto.DeviceHash,
                    DeviceType = dto.DeviceType,
                    FirstSeen = DateTime.UtcNow,
                    LastSeen = DateTime.UtcNow,
                    Zone = dto.Zone
                };

                _context.Devices.Add(device);
                await _context.SaveChangesAsync();
            }
            else
            {
                device.LastSeen = DateTime.UtcNow;
                device.Zone = dto.Zone;
                await _context.SaveChangesAsync();
            }

            var log = new PremisesLog
            {
                DeviceHash = dto.DeviceHash,
                RSSI = dto.RSSI,
                Zone = dto.Zone,
                Timestamp = DateTime.UtcNow,
                DeviceId = device.Id
            };

            _context.PremisesLogs.Add(log);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Device scanned successfully",
                device.DeviceHash,
                device.Zone
            });
        }
        [HttpPost("scan/network")]
         public async Task<IActionResult> TriggerNetworkScan(
              [FromServices] NetworkScannerService scanner)
        {
            await scanner.ScanAndRegisterDevicesAsync();
            return Ok(new { message = "Network scan triggered" });
        }
        // GET api/devices
        [HttpGet]
        public async Task<IActionResult> GetDevices()
        {
            var devices = await _context.Devices
                .Include(d => d.PremisesLogs)
                .Select(d => new DeviceResponseDto
                {
                    Id = d.Id,
                    DeviceHash = d.DeviceHash,
                    DeviceType = d.DeviceType,
                    Zone = d.Zone,
                    FirstSeen = d.FirstSeen,
                    LastSeen = d.LastSeen,
                    Movements = d.PremisesLogs.Select(m => new DeviceMovementDto
                    {
                        Id = m.Id,
                        RSSI = m.RSSI,
                        Zone = m.Zone,
                        Timestamp = m.Timestamp
                    }).ToList()
                })
                .ToListAsync();

            return Ok(devices);
        }

        // GET api/devices/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetDevice(int id)
        {
            var device = await _context.Devices
                .Include(d => d.PremisesLogs)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (device == null)
                return NotFound(new { message = $"Device {id} not found" });

            var response = new DeviceResponseDto
            {
                Id = device.Id,
                DeviceHash = device.DeviceHash,
                DeviceType = device.DeviceType,
                Zone = device.Zone,
                FirstSeen = device.FirstSeen,
                LastSeen = device.LastSeen,
                Movements = device.PremisesLogs.Select(m => new DeviceMovementDto
                {
                    Id = m.Id,
                    RSSI = m.RSSI,
                    Zone = m.Zone,
                    Timestamp = m.Timestamp
                }).ToList()
            };

            return Ok(response);
        }

        // GET api/devices/zone/{zone}
        [HttpGet("zone/{zone}")]
        public async Task<IActionResult> GetDevicesByZone(string zone)
        {
            var devices = await _context.Devices
                .Where(d => d.Zone == zone)
                .Include(d => d.PremisesLogs)
                .Select(d => new DeviceResponseDto
                {
                    Id = d.Id,
                    DeviceHash = d.DeviceHash,
                    DeviceType = d.DeviceType,
                    Zone = d.Zone,
                    FirstSeen = d.FirstSeen,
                    LastSeen = d.LastSeen,
                    Movements = d.PremisesLogs.Select(m => new DeviceMovementDto
                    {
                        Id = m.Id,
                        RSSI = m.RSSI,
                        Zone = m.Zone,
                        Timestamp = m.Timestamp
                    }).ToList()
                })
                .ToListAsync();

            return Ok(devices);
        }

        [HttpGet("active")]
        public async Task<IActionResult> GetActiveDevices()
        {
            var fiveMinutesAgo = DateTime.UtcNow.AddMinutes(-5);

            var activeDevices = await _context.Devices
                .Where(d => d.LastSeen >= fiveMinutesAgo)
                .Select(d => new
                {
                    d.Id,
                    d.DeviceHash,
                    d.DeviceType,
                    d.Zone,
                    d.LastSeen
                })
                .ToListAsync();

            return Ok(activeDevices);
        }

        [HttpGet("stats/active-count")]
        public async Task<IActionResult> GetActiveCount()
        {
            var fiveMinutesAgo = DateTime.UtcNow.AddMinutes(-5);

            var count = await _context.Devices
                .CountAsync(d => d.LastSeen >= fiveMinutesAgo);

            return Ok(new
            {
                ActiveDevices = count,
                Timestamp = DateTime.UtcNow
            });
        }

        [HttpGet("stats/zones")]
        public async Task<IActionResult> GetZoneStats()
        {
            var fiveMinutesAgo = DateTime.UtcNow.AddMinutes(-5);

            var zones = await _context.Devices
                .Where(d => d.LastSeen >= fiveMinutesAgo)
                .GroupBy(d => d.Zone)
                .Select(g => new
                {
                    Zone = g.Key,
                    Count = g.Count()
                })
                .ToListAsync();

            return Ok(zones);
        }
        [HttpGet("stats/events")]
        public async Task<IActionResult> GetPresenceEvents()
        {
            var eventsList = await _context.PresenceEvents
                .OrderByDescending(e => e.Timestamp)
                .Take(100)
                .ToListAsync();

            return Ok(eventsList);
        }

        [HttpGet("{deviceHash}/movements")]
        public async Task<IActionResult> GetMovementHistory(string deviceHash)
        {
            var history = await _context.PremisesLogs
                .Where(p => p.DeviceHash == deviceHash)
                .OrderByDescending(p => p.Timestamp)
                .Select(p => new
                {
                    p.Zone,
                    p.RSSI,
                    p.Timestamp
                })
                .ToListAsync();

            return Ok(history);
        }
        // DELETE api/devices/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteDevice(int id)
        {
            var device = await _context.Devices.FindAsync(id);

            if (device == null)
                return NotFound(new { message = $"Device {id} not found" });

            _context.Devices.Remove(device);
            await _context.SaveChangesAsync();

            return Ok(new { message = $"Device {id} deleted successfully" });
        }
    }
}