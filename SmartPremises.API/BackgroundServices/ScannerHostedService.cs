using SmartPremises.API.Services;

namespace SmartPremises.API.BackgroundServices
{
    public class ScannerHostedService : BackgroundService
    {
        private readonly NetworkScannerService _scanner;
        private readonly ILogger<ScannerHostedService> _logger;
        private readonly int _intervalSeconds;

        public ScannerHostedService(
            NetworkScannerService scanner,
            ILogger<ScannerHostedService> logger,
            IConfiguration config)
        {
            _scanner = scanner;
            _logger = logger;
            _intervalSeconds = config.GetValue<int>("Scanner:IntervalSeconds", 30);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Scanner background service started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                await _scanner.ScanAndRegisterDevicesAsync();
                await Task.Delay(TimeSpan.FromSeconds(_intervalSeconds), stoppingToken);
            }
        }
    }
}