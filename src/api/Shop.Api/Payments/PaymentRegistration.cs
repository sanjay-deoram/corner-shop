namespace Shop.Api.Payments;

public static class PaymentRegistration
{
    public static void AddPayments(this WebApplicationBuilder builder)
    {
        var provider = builder.Configuration["Payments:Provider"];
        switch (provider)
        {
            case "Sandbox" when builder.Environment.IsProduction():
                // A sandbox gateway in production would hand out goods for free. Refuse to start.
                throw new InvalidOperationException("The sandbox payment gateway cannot run in Production.");
            case "Sandbox":
                builder.Services.AddSingleton<IPaymentGateway, SandboxPaymentGateway>();
                break;
            case "Http":
                builder.Services.AddHttpClient<IPaymentGateway, HttpPaymentGateway>((services, client) =>
                {
                    var payments = services.GetRequiredService<IConfiguration>().GetRequiredSection("Payments");
                    client.BaseAddress = new Uri(payments["BaseUrl"]
                        ?? throw new InvalidOperationException("Payments:BaseUrl is not configured."));
                    client.Timeout = TimeSpan.FromSeconds(payments.GetValue<double>("TimeoutSeconds"));
                });
                break;
            default:
                throw new InvalidOperationException($"Unknown payment provider '{provider}'.");
        }
    }
}
