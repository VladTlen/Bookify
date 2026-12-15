using Bookify.Api.FunctionalTests.Users;
using Bookify.Application.Abstractions.Data;
using Bookify.Infrastructure;
using Bookify.Infrastructure.Authentication;
using Bookify.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net.Http.Json;
using Testcontainers.Keycloak;
using Testcontainers.PostgreSql;
using Testcontainers.Redis;

namespace Bookify.Api.FunctionalTests.Infrastructure;

public class FunctionalTestWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
	private readonly PostgreSqlContainer _dbContainer = new PostgreSqlBuilder("postgres:17")
	.WithDatabase("bookify")
	.WithUsername("postgres")
	.WithPassword("postgres")
	.Build();

	private readonly RedisContainer _redisContainer = new RedisBuilder("redis:latest")
		.Build();

	private readonly KeycloakContainer _keycloakContainer = new KeycloakBuilder("quay.io/keycloak/keycloak:26.8.1")
		.WithRealm(".files/bookify-realm-export.json")
		.Build();

	protected override void ConfigureWebHost(IWebHostBuilder builder)
	{
		builder.UseEnvironment("Development");

		builder.ConfigureAppConfiguration((_, configuration) =>
		{
			configuration.AddInMemoryCollection(new Dictionary<string, string?>
			{
				["ConnectionStrings:Database"] = "Host=localhost;Database=bookify;Username=postgres;Password=postgres",
				["ConnectionStrings:Cache"] = "localhost:6379"
			});
		});

		builder.ConfigureTestServices(services =>
		{
			services.RemoveAll(typeof(DbContextOptions<ApplicationDbContext>));

			services.AddDbContext<ApplicationDbContext>(options =>
				options
					.UseNpgsql(_dbContainer.GetConnectionString())
					.UseSnakeCaseNamingConvention());

			services.RemoveAll(typeof(ISqlConnectionFactory));

			services.AddSingleton<ISqlConnectionFactory>(_ =>
				new SqlConnectionFactory(_dbContainer.GetConnectionString()));

			services.Configure<RedisCacheOptions>(redisCacheOptions =>
				redisCacheOptions.Configuration = _redisContainer.GetConnectionString());

			var keycloakAddress = _keycloakContainer.GetBaseAddress();

			services.Configure<KeycloakOptions>(o =>
			{
				o.AdminUrl = $"{keycloakAddress}admin/realms/bookify/";
				o.TokenUrl = $"{keycloakAddress}realms/bookify/protocol/openid-connect/token";

				o.AdminClientSecret = "UZDmbNxWmV4TlpaCRcju6pMRsyuV3er1";
				o.AuthClientSecret = "3E3yvXaYppoYBF3Ir6DgtEzADKKzSurZ";
			});

			services.Configure<AuthenticationOptions>(o =>
			{
				o.Issuer = $"{keycloakAddress}realms/bookify/";
				o.MetadataUrl = $"{keycloakAddress}realms/bookify/.well-known/openid-configuration";
			});
		});
	}

	public async Task InitializeAsync()
	{
		await _dbContainer.StartAsync();
		await _redisContainer.StartAsync();
		await _keycloakContainer.StartAsync();

		await InitializeTestUserAsync();
	}

	async Task IAsyncLifetime.DisposeAsync()
	{
		await base.DisposeAsync();

		await _dbContainer.DisposeAsync();
		await _redisContainer.DisposeAsync();
		await _keycloakContainer.DisposeAsync();
	}

	private async Task InitializeTestUserAsync()
	{
		var httpClient = CreateClient();

		await httpClient.PostAsJsonAsync("api/v1/users/register", UserData.RegisterTestUserRequest);
	}
}
