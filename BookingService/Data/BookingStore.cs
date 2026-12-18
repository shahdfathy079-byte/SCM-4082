
using BookingService.Models;

namespace BookingService.Data;

public static class BookingStore
{
    public static readonly object LockObject = new();

    public static readonly Dictionary<string, Booking> Bookings = new();
}

