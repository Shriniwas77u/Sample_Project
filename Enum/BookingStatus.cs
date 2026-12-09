using System.Net.NetworkInformation;
using System.Collections.Concurrent;

namespace Sample_Project.Enum
{
    public enum BookingStatus
    {
        Confirmed,
        Cancelled
    }
    public sealed record MeetingRoom(
        int Id,
        string Name,
        string Location,
        int Capacity,
        IReadOnlySet<string>Equipment
       
    );

    public sealed class Booking
    {
        public int Id { get; init; }
        public int RoomId { get; init; }
        public string OrganizerId { get; init; }

        public string Title { get; init; }
        public DateTime StartTime { get; init; }

        public DateTime EndTime { get; init; }

        public BookingStatus Status { get; private set; } = BookingStatus.Confirmed;


        public void Cancel()
        {
            if (Status == BookingStatus.Cancelled)

                throw new InvalidOperationException("The booking is already cancelled.");

            Status = BookingStatus.Cancelled;

        }
        public sealed class BookingService
        {
            private readonly Dictionary<int, MeetingRoom> _meetingRooms = new();
            private readonly Dictionary<int, Booking> _bookings = new();

            private readonly Dictionary<int, object> _roomLocks = new();

            private int _nextBookingId;

            private int _nextRoomId;


            public MeetingRoom AddRoom(
                string name,
                string location,
                int capacity,
                IReadOnlySet<string> equipment)
            {
                var room = new MeetingRoom(
                    Id: _nextRoomId++,
                    Name: name,
                    Location: location,
                    Capacity: capacity,
                    Equipment: equipment
                );
                _meetingRooms.Add(room.Id, room);
                _roomLocks.Add(room.Id, new object());
                return room;
            }


            public Booking CreateBooking(
                int roomId,
                string organizerId,
                string title,
                DateTime startTime,
                DateTime endTime)
            {
                if (!_meetingRooms.ContainsKey(roomId))
                {
                    throw new ArgumentException($"Room with ID {roomId} does not exist.");
                }
                var roomLock = _roomLocks[roomId];
                lock (roomLock)
                {
                    var overlappingBooking = _bookings.Values
                        .Where(b => b.RoomId == roomId && b.Status == BookingStatus.Confirmed)
                        .FirstOrDefault(b => !(endTime <= b.StartTime || startTime >= b.EndTime));
                    if (overlappingBooking != null)
                    {
                        throw new InvalidOperationException("The room is already booked for the specified time range.");
                    }
                    var booking = new Booking
                    {
                        Id = _nextBookingId++,
                        RoomId = roomId,
                        OrganizerId = organizerId,
                        Title = title,
                        StartTime = startTime,
                        EndTime = endTime,
                        Status = BookingStatus.Confirmed
                    };
                    _bookings.Add(booking.Id, booking);
                    return booking;
                }
            }


            public void CancelBooking(int bookingId)
            {
                if (!_bookings.ContainsKey(bookingId))
                {
                    throw new ArgumentException($"Booking with ID {bookingId} does not exist.");
                }
                var booking = _bookings[bookingId];
                if (booking.Status == BookingStatus.Cancelled)
                {
                    throw new InvalidOperationException("The booking is already cancelled.");
                }
                booking.Status = BookingStatus.Cancelled;
            }

            public IReadOnlyList<Booking> GetBookingsForRoom(int roomId)
            {
                if (!_meetingRooms.ContainsKey(roomId))
                {
                    throw new ArgumentException($"Room with ID {roomId} does not exist.");
                }
                return _bookings.Values
                    .Where(b => b.RoomId == roomId)
                    .OrderBy(b => b.StartTime)
                    .ToList();
            }

            public IReadOnlyList<Booking> GetBookingsOrganizer(string organizerId)
            {
                return _bookings.Values
                    .Where(b => b.OrganizerId == organizerId)
                    .OrderBy(b => b.StartTime)
                    .ToList();
            }

        }

    }

}
