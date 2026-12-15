using Bookify.Api.FunctionalTests.Infrastructure;
using Bookify.Application.Users.GetLoggedInUser;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using System.Net.Http.Json;

namespace Bookify.Api.FunctionalTests.Users;

public class GetLoggedInUserTests : BaseFunctionalTest
{
	public GetLoggedInUserTests(FunctionalTestWebAppFactory factory) : base(factory)
	{
	}

	[Fact]
	public async Task Get_ShouldReturnUnauthorized_WhenAccessTokenIsMissing()
	{
		//Act
		var response = await HttpClient.GetAsync("api/v1/users/me");

		//Assert
		response.StatusCode.Should().Be(System.Net.HttpStatusCode.Unauthorized);
	}

	[Fact]
	public async Task Get_ShouldReturnUser_WhenAccessTokenIsNotMissing()
	{
		//Arrange
		var accessToken = await GetAccessToken();
		HttpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(
			JwtBearerDefaults.AuthenticationScheme,
			accessToken);

		//Act
		var user = await HttpClient.GetFromJsonAsync<UserResponse>("api/v1/users/me");

		//Assert
		user.Should().NotBeNull();
	}
}
