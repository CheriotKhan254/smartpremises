namespace SmartPremises.Web.Models
{
    public class DeviceViewModel
    {
        public int Id { get; set; }
        public string DeviceHash { get; set; } = string.Empty;
        public string DeviceType { get; set; } = string.Empty;
        public string Zone { get; set; } = string.Empty;
        public string Vendor  { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public DateTime FirstSeen { get; set; }
        public DateTime LastSeen { get; set; }
    }
} 