using CarInsurance.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace CarInsurance.Api.Services;

public class PolicyExpirationTask : BackgroundService
{
    private readonly IServiceProvider serviceProvider;
    private readonly ILogger<PolicyExpirationTask> logger;
    private readonly HashSet<long> loggedPolicyIds = new();

    public PolicyExpirationTask(IServiceProvider serviceProvider, ILogger<PolicyExpirationTask> logger)
    {
        this.serviceProvider = serviceProvider;
        this.logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await FindExpiredPolicies(stoppingToken);
            await Task.Delay(TimeSpan.FromMinutes(30), stoppingToken);
        }
    }

    private async Task FindExpiredPolicies(CancellationToken stoppingToken)
    {
        using var scope = serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var current_time = DateTime.UtcNow;
        
        var policies = await db.Policies
            .Where(p => p.EndDate != null)
            .ToListAsync(stoppingToken);

        foreach (var policy in policies)
        {
            if (!loggedPolicyIds.Contains(policy.Id))
            {
                var expirationTime = policy.EndDate.ToDateTime(new TimeOnly(0,0));
                var time_difference = (current_time - expirationTime).TotalHours;
                if (current_time >= expirationTime && time_difference <= 1)
                {
                    logger.LogInformation("Policy {PolicyId} for Car {CarId} has expired on {EndDate}", policy.Id, policy.CarId, policy.EndDate);
                    loggedPolicyIds.Add(policy.Id);
                }
            }
        }
    }
}