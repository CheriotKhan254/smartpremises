using System.Net;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Text;
using SmartPremises.API.Data;
using SmartPremises.API.Models;

namespace SmartPremises.API.Services
{
    public class NetworkScannerService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<NetworkScannerService> _logger;
        private readonly string _zone;
        private readonly OuiLookupService _ouiService;
        private readonly HostnameLookupService _hostnameService;

        // Single constructor with all dependencies
        public NetworkScannerService(
            IServiceScopeFactory scopeFactory,
            ILogger<NetworkScannerService> logger,
            IConfiguration config,
            OuiLookupService ouiService,
            HostnameLookupService hostnameService)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
            _zone = config["Scanner:Zone"] ?? "Main";
            _ouiService = ouiService;
            _hostnameService = hostnameService;
        }

        public async Task ScanAndRegisterDevicesAsync()
        {
            _logger.LogInformation("Starting network scan...");

            var devices = await GetConnectedDevicesAsync();

            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            foreach (var (ipAddress, macAddress) in devices)
            {
                var deviceHash = HashMac(macAddress);

                // Get OUI (manufacturer) and hostname info
                var ouiInfo = _ouiService.GetDeviceInfo(macAddress);
                var hostnameInfo = await _hostnameService.GetHostnameInfoAsync(ipAddress);
                var fullDeviceType = CombineDeviceInfo(ouiInfo, hostnameInfo);

                // Check if device exists
                var device = context.Devices
                    .FirstOrDefault(d => d.DeviceHash == deviceHash);

                if (device == null)
                {
                    device = new Device
                    {
                        DeviceHash = deviceHash,
                        DeviceType = fullDeviceType,
                        Vendor = ouiInfo?.Vendor ?? "Unknown",
                        IpAddress = ipAddress,
                        FirstSeen = DateTime.UtcNow,
                        LastSeen = DateTime.UtcNow,
                        Zone = _zone
                    };
                    context.Devices.Add(device);
                    await context.SaveChangesAsync();

                    _logger.LogInformation($"New device found: {ipAddress} | {fullDeviceType}");
                }
                else
                {
                    device.LastSeen = DateTime.UtcNow;
                    device.Zone = _zone;
                    device.DeviceType = fullDeviceType;
                    device.Vendor = ouiInfo?.Vendor ?? device.Vendor;
                    device.IpAddress = ipAddress;
                    await context.SaveChangesAsync();
                }

                // Log the scan
                var log = new PremisesLog
                {
                    DeviceHash = deviceHash,
                    RSSI = EstimateRSSI(ipAddress),
                    Zone = _zone,
                    Timestamp = DateTime.UtcNow,
                    DeviceId = device.Id
                };

                context.PremisesLogs.Add(log);
                await context.SaveChangesAsync();
            }

            _logger.LogInformation($"Scan complete. {devices.Count} devices found.");
        }

        // Gets devices from ARP table (works on any OS/router)
        private async Task<List<(string ip, string mac)>> GetConnectedDevicesAsync()
        {
            var results = new List<(string, string)>();

            try
            {
                var localIp = GetLocalIPAddress();
                var subnet = localIp[..localIp.LastIndexOf('.')];

                // Ping sweep to populate ARP table first
                var pingTasks = Enumerable.Range(1, 254)
                    .Select(i => PingAsync($"{subnet}.{i}"));
                await Task.WhenAll(pingTasks);

                // Read ARP table
                var arpOutput = await RunCommandAsync("arp", "-a");
                results = ParseArpOutput(arpOutput);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Scan error: {ex.Message}");
            }

            return results;
        }

        // Combine OUI + Hostname into one readable device type string
        private static string CombineDeviceInfo(DeviceInfo oui, HostnameInfo host)
        {
            var os = host.OsType != "Unknown" ? host.OsType : oui.DeviceType;

            if (host.FriendlyName != "Unknown" && host.FriendlyName != host.IpAddress)
                return $"{host.FriendlyName} ({os})";  // e.g. "JOHNS-PC (Windows Desktop)"

            if (oui.Vendor != "Unknown")
                return $"{oui.Vendor} ({os})";          // e.g. "Apple Inc. (iPhone)"

            return os;                                   // fallback
        }

        private List<(string, string)> ParseArpOutput(string arpOutput)
        {
            var results = new List<(string, string)>();
            var lines = arpOutput.Split('\n');

            foreach (var line in lines)
            {
                var parts = line.Trim().Split(
                    new[] { ' ', '\t' },
                    StringSplitOptions.RemoveEmptyEntries);

                if (parts.Length >= 2)
                {
                    var ip = parts[0];
                    var mac = parts[1];

                    if (IsValidIp(ip) && IsValidMac(mac))
                        results.Add((ip, mac));
                }
            }

            return results;
        }

        private static async Task PingAsync(string ip)
        {
            try
            {
                using var ping = new Ping();
                await ping.SendPingAsync(ip, 50); // 50ms timeout
            }
            catch { /* ignore unreachable hosts */ }
        }

        private static async Task<string> RunCommandAsync(string cmd, string args)
        {
            var process = new System.Diagnostics.Process
            {
                StartInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = cmd,
                    Arguments = args,
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };
            process.Start();
            var output = await process.StandardOutput.ReadToEndAsync();
            await process.WaitForExitAsync();
            return output;
        }

        private static string HashMac(string mac)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(mac));
            return Convert.ToHexString(bytes)[..16];
        }

        private static int EstimateRSSI(string ip) => -60;

        private static string GetLocalIPAddress()
        {
            return Dns.GetHostEntry(Dns.GetHostName())
                .AddressList
                .FirstOrDefault(a => a.AddressFamily ==
                    System.Net.Sockets.AddressFamily.InterNetwork)
                ?.ToString() ?? "192.168.1.1";
        }

        private static bool IsValidIp(string ip) =>
            IPAddress.TryParse(ip, out _);

        private static bool IsValidMac(string mac) =>
            mac.Length >= 17 && (mac.Contains('-') || mac.Contains(':'));
    }
}