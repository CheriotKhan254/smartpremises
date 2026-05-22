namespace SmartPremises.API.Models
{
    public class PresenceEvent
    {
        public int Id { get; set; }

        public string DeviceHash { get; set; } = string.Empty;

        public PresenceStatus Status { get; set; }

        public string Zone { get; set; } = string.Empty;

        public DateTime Timestamp { get; set; }
    }
}