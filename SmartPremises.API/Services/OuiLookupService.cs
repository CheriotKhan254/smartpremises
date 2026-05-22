using System.Text.Json;

namespace SmartPremises.API.Services
{
    public class OuiLookupService
    {
        private Dictionary<string, string> _ouiDatabase = new();
        private readonly ILogger<OuiLookupService> _logger;
        private readonly HttpClient _httpClient;

        public OuiLookupService(ILogger<OuiLookupService> logger)
        {
            _logger = logger;
            _httpClient = new HttpClient();
            LoadOuiDatabase().Wait();
        }

        private async Task LoadOuiDatabase()
        {
            try
            {
                // Download OUI database
                var json = await _httpClient
                    .GetStringAsync("https://maclookup.app/downloads/json-database/get-db");

                var entries = JsonSerializer
                    .Deserialize<List<OuiEntry>>(json);

                _ouiDatabase = entries?
                    .Where(entries => entries.MacPrefix != null)
                    .ToDictionary(e => e.MacPrefix!.ToUpper(), e => e.VendorName ?? "Unknown") ?? new Dictionary<string, string>();


                _logger.LogInformation($"OUI database loaded: {_ouiDatabase.Count} entries");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to load OUI database: {ex.Message}");
            }
        }

        public DeviceInfo GetDeviceInfo(string macAddress)
        {
            // Normalize MAC
            var mac = macAddress.Replace("-", ":").ToUpper();
            var oui = mac[..8]; // First 3 bytes e.g. "A4:C3:F0"

            var vendor = _ouiDatabase.GetValueOrDefault(oui, "Unknown");

            return new DeviceInfo
            {
                MacAddress = macAddress,
                Vendor = vendor,
                DeviceType = GuessDeviceType(vendor),
                IsLikelyPhone = IsPhone(vendor),
                IsLikelyDesktop = IsDesktop(vendor)
            };
        }

        private static string GuessDeviceType(string vendor)
        {
            vendor = vendor.ToLower();

            if (vendor.Contains("apple")) return "Apple Device";
            if (vendor.Contains("samsung")) return "Samsung Device";
            if (vendor.Contains("huawei")) return "Huawei Device";
            if (vendor.Contains("xiaomi")) return "Xiaomi Phone";
            if (vendor.Contains("dell")) return "Dell PC/Laptop";
            if (vendor.Contains("hp") ||
                vendor.Contains("hewlett")) return "HP PC/Laptop";
            if (vendor.Contains("lenovo")) return "Lenovo PC/Laptop";
            if (vendor.Contains("intel")) return "PC/Laptop (Intel NIC)";
            if (vendor.Contains("raspberry")) return "Raspberry Pi";
            if (vendor.Contains("cisco")) return "Network Equipment";
            if (vendor.Contains("tp-link")) return "TP-Link Device";

            return "Unknown Device";
        }

        private static bool IsPhone(string vendor)
        {
            vendor = vendor.ToLower();
            return vendor.Contains("apple") ||
                   vendor.Contains("samsung") ||
                   vendor.Contains("xiaomi") ||
                   vendor.Contains("huawei") ||
                   vendor.Contains("oppo") ||
                   vendor.Contains("vivo");
        }

        private static bool IsDesktop(string vendor)
        {
            vendor = vendor.ToLower();
            return vendor.Contains("dell") ||
                   vendor.Contains("hp") ||
                   vendor.Contains("lenovo") ||
                   vendor.Contains("intel") ||
                   vendor.Contains("realtek");
        }
    }

    public class OuiEntry
    {
        public string? MacPrefix { get; set; }
        public string? VendorName { get; set; }
    }

    public class DeviceInfo
    {
        public string? MacAddress { get; set; }
        public string? IpAddress { get; set; }
        public string? Hostname { get; set; }
        public string? FriendlyName { get; set; }
        public string? Vendor { get; set; }
        public string? DeviceType { get; set; }
        public string? OsType { get; set; }
        public bool IsLikelyPhone { get; set; }
        public bool IsLikelyDesktop { get; set; }
    }
}