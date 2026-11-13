using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Quartz;

namespace Bookify.Infrastructure.Outbox;

internal static class ProcessOutboxMessagesJobSetup
{
	public static IServiceCollection AddProcessOutboxMessagesJob(
		this IServiceCollection services)
	{
		services.AddQuartz(q =>
		{
			var jobKey = new JobKey(
				nameof(ProcessOutboxMessagesJob));

			q.AddJob<ProcessOutboxMessagesJob>(job =>
				job.WithIdentity(jobKey));

			q.AddTrigger((serviceProvider, trigger) =>
				trigger
					.WithIdentity($"{jobKey.Name}-trigger")
					.ForJob(jobKey)
					.WithSimpleSchedule(schedule =>
						schedule
							.WithInterval(TimeSpan.FromSeconds(
								serviceProvider
									.GetRequiredService<IOptions<OutboxOptions>>()
									.Value.IntervalInSeconds))
							.RepeatForever()));
		});

		return services;
	}
}
