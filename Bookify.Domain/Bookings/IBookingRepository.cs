using Bookify.Domain.Apartments;

namespace Bookify.Domain.Bookings;

public interface IBookingRepository
{
	Task<Booking> GetByIdAsync(Guid id, CancellationToken cancellationToken);
	void Add(Booking booking);
	Task<bool> IsOverlappingAsync(Apartment apartments, DateRange dateRange, CancellationToken cancellationToken);
}
