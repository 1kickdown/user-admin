using Microsoft.Extensions.Options;

namespace UserAdmin.Services;

public record EmailMessage(string To, string Subject, string Html);

public class BrevoOptions
{
    public string ApiKey {get; set; } = "";
    public string SenderEmail {get; set; } = "";
}

public class BrevoClient(HttpClient http, IOptions<BrevoOptions> options, ILogger<BrevoClient> logger)
{
    private const string SendUrl = "https://api.brevo.com/v3/smtp/email";
    private const string SenderName = "UserAdmin";

    public async Task SendAsync(EmailMessage message)
    {
        var settings = options.Value;
        
        if (settings.ApiKey.Length == 0)
        {
            logger.LogWarning("Brevo key is not set. Email to {To} : {Html}", message.To, message.Html);
            return;
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, SendUrl)
        {
            Content = JsonContent.Create(
                new
                {
                    sender = new {name = SenderName, email = settings.SenderEmail},
                    to = new[] {new { email = message.To}},
                    subject = message.Subject,
                    htmlContent = message.Html
                }
            )
        };
        request.Headers.Add("api-key", settings.ApiKey);

        using var response = await http.SendAsync(request);
        response.EnsureSuccessStatusCode();
    }
}