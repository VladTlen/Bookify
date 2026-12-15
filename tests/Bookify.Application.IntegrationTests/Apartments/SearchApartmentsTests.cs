using Bookify.Application.Apartments.SearchApartments;
using Bookify.Application.IntegrationTests.Infrastructure;
using Bookify.Domain.Apartments;
using Bookify.Domain.Shared;
using FluentAssertions;

namespace Bookify.Application.IntegrationTests.Apartments;

public class SearchApartmentsTests : BaseIntegrationTest
{
	public SearchApartmentsTests(IntegrationTestWebAppFactory factory)
		: base(factory)
	{
	}

	[Fact]
	public async Task SearchApartments_ShouldReturnEmptyList_WhenDateRangeIsInvalid()
	{
		//Arrange
		var query = new SearchApartmentsQuery(new DateOnly(2024, 1, 10), new DateOnly(2024, 1, 1));

		//Act
		var result = await Sender.Send(query);

		//Assert
		result.IsSuccess.Should().BeTrue();
		result.Value.Should().BeEmpty();
	}

	[Fact]
	public async Task SearchApartments_ShouldReturnApartments_WhenDateRangeIsValid()
	{
		//Arrange
		var apartment = new Apartment(
			Guid.NewGuid(),
			new Name("Test apartment"),
			new Description("Test description"),
			new Address("Country", "State", "ZipCode", "City", "Street"),
			new Money(100.0m, Currency.Usd),
			Money.Zero(Currency.Usd),
			[]);

		DbContext.Set<Apartment>().Add(apartment);
		await DbContext.SaveChangesAsync();

		var query = new SearchApartmentsQuery(new DateOnly(2024, 1, 1), new DateOnly(2024, 1, 10));

		//Act
		var result = await Sender.Send(query);

		//Assert
		result.IsSuccess.Should().BeTrue();
		result.Value.Should().NotBeEmpty();
	}
}
