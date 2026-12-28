
namespace UserAdmin.Services;

public class EmailSenderService(EmailQueue queue, IServiceScopeFactory scopes, ILogger<EmailSenderService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<BrevoClient>().SendAsync(message);
            }
            catch (Exception error)
            {
                logger.LogError(error, "Could not send email to {To}", message.To);
            }
        }
    }
}