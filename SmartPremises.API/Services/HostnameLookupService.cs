using System.Net;
using System.Net.Sockets;

namespace SmartPremises.API.Services
{
    public class HostnameLookupService
    {
        private readonly ILogger<HostnameLookupService> _logger;

        // Cache results to avoid repeated DNS lookups
        private readonly Dictionary<string, HostnameInfo> _cache = new();

        public HostnameLookupService(ILogger<HostnameLookupService> logger)
        {
            _logger = logger;
        }

        public async Task<HostnameInfo> GetHostnameInfoAsync(string ipAddress)
        {
            // Return cached result if available
            if (_cache.TryGetValue(ipAddress, out var cached))
                return cached;

            var info = new HostnameInfo { IpAddress = ipAddress };

            try
            {
                // DNS reverse lookup
                var hostEntry = await Dns.GetHostEntryAsync(ipAddress);
                info.Hostname = hostEntry.HostName;
                info.Aliases = hostEntry.Aliases.ToList();

                // Guess OS from hostname pattern
                info.OsType = GuessOsFromHostname(info.Hostname);
                info.FriendlyName = ExtractFriendlyName(info.Hostname);
            }
            catch (SocketException)
            {
                // Device doesn't have a hostname registered
                info.Hostname = "Unknown";
                info.OsType = "Unknown";
                info.FriendlyName = ipAddress;
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Hostname lookup failed for {ipAddress}: {ex.Message}");
                info.Hostname = "Unknown";
            }

            // Cache for 5 minutes
            _cache[ipAddress] = info;

            return info;
        }

        private static string GuessOsFromHostname(string hostname)
        {
            if (string.IsNullOrEmpty(hostname)) return "Unknown";

            hostname = hostname.ToLower();

            // Windows patterns
            if (hostname.StartsWith("desktop-")) return "Windows Desktop";
            if (hostname.StartsWith("laptop-")) return "Windows Laptop";
            if (hostname.Contains("msedge")) return "Windows";
            if (hostname.Contains("windows")) return "Windows";

            // Apple patterns
            if (hostname.EndsWith(".local") &&
                hostname.Contains("macbook")) return "MacBook";
            if (hostname.EndsWith(".local") &&
                hostname.Contains("iphone")) return "iPhone";
            if (hostname.EndsWith(".local") &&
                hostname.Contains("ipad")) return "iPad";
            if (hostname.EndsWith(".local")) return "Apple Device";

            // Android patterns
            if (hostname.Contains("android")) return "Android Phone";
            if (hostname.Contains("samsung")) return "Samsung Phone";
            if (hostname.Contains("xiaomi")) return "Xiaomi Phone";
            if (hostname.Contains("huawei")) return "Huawei Phone";

            // Linux patterns
            if (hostname.Contains("ubuntu")) return "Ubuntu Linux";
            if (hostname.Contains("raspberry")) return "Raspberry Pi";
            if (hostname.Contains("linux")) return "Linux";

            // Network equipment
            if (hostname.Contains("router")) return "Router";
            if (hostname.Contains("switch")) return "Network Switch";
            if (hostname.Contains("printer")) return "Printer";

            return "Unknown";
        }

        private static string ExtractFriendlyName(string hostname)
        {
            if (string.IsNullOrEmpty(hostname)) return "Unknown";

            // Remove .local suffix
            hostname = hostname.Replace(".local", "")
                               .Replace(".home", "")
                               .Replace(".lan", "");

            // Capitalize nicely
            return hostname.Split('.')[0].ToUpper();
        }

        public void ClearCache() => _cache.Clear();
    }

    public class HostnameInfo
    {
        public string? IpAddress { get; set; }
        public string? Hostname { get; set; }
        public string? FriendlyName { get; set; }
        public string? OsType { get; set; }
        public List<string> Aliases { get; set; } = new();
    }
}