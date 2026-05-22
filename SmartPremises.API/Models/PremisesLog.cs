namespace SmartPremises.API.Models
{
    public class PremisesLog
    {
        public int Id { get; set; }

        public string DeviceHash { get; set; } = string.Empty;

        public int RSSI { get; set; }

        public string Zone { get; set; } = string.Empty;

        public DateTime Timestamp { get; set; }

        public int DeviceId { get; set; }

        public Device Device { get; set; } = null!;
    }
}