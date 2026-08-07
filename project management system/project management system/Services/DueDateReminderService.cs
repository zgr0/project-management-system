namespace project_management_system.Services
{
    public class DueDateReminderService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<DueDateReminderService> _logger;

        public DueDateReminderService(IServiceScopeFactory scopeFactory, ILogger<DueDateReminderService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger       = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var now     = DateTime.UtcNow;
                var nextRun = now.Date.AddHours(8); // 08:00 UTC daily
                if (nextRun <= now) nextRun = nextRun.AddDays(1);
                var delay = nextRun - now;

                _logger.LogInformation("Due-date reminder scheduled for {NextRun:u}", nextRun);

                await Task.Delay(delay, stoppingToken);
                if (stoppingToken.IsCancellationRequested) break;

                try
                {
                    using var scope  = _scopeFactory.CreateScope();
                    var emailService = scope.ServiceProvider.GetRequiredService<IEmailNotificationService>();
                    await emailService.SendDueDateRemindersAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Due-date reminder run failed");
                }
            }
        }
    }
}
