using Microsoft.EntityFrameworkCore;
using NailsByLeah.Api.Domain;
using NailsByLeah.Api.Errors;

namespace NailsByLeah.Api.Data;

// Repository abstractions (Dependency Inversion Principle, Ref 5.5). Services depend on these
// interfaces, never on AppDbContext. All queries go through EF Core, which always sends
// values as SQL parameters (SQL injection protection, Ref 1.1).
// Repositories only stage changes; IUnitOfWork commits them.

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<User?> FindByUsernameOrEmailAsync(string usernameOrEmail, CancellationToken ct = default);
    Task<User?> FindByEmailAsync(string email, CancellationToken ct = default);
    Task<bool> UsernameExistsAsync(string username, CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);
    Task<bool> PhoneNumberExistsAsync(string phoneNumber, CancellationToken ct = default);

    /// <summary>Another account (deleted ones included, as the unique index does) already uses this number.</summary>
    Task<bool> PhoneNumberUsedByOtherAsync(string phoneNumber, int userId, CancellationToken ct = default);

    /// <summary>Client accounts A to Z by username, filtered by username, name, email or phone.</summary>
    Task<(List<User> Items, int Total)> SearchClientsAsync(string? search, int page, int pageSize, CancellationToken ct = default);
    void Add(User user);
}

public interface IUserTokenRepository
{
    Task<UserToken?> FindByHashAsync(UserTokenPurpose purpose, string tokenHash, CancellationToken ct = default);
    Task<UserToken?> GetLatestUnconsumedAsync(int userId, UserTokenPurpose purpose, CancellationToken ct = default);
    Task<List<UserToken>> GetUnconsumedAsync(int userId, UserTokenPurpose purpose, CancellationToken ct = default);
    /// <summary>Every code of this kind made for the account since the time given, used or not.</summary>
    Task<List<UserToken>> GetCreatedSinceAsync(int userId, UserTokenPurpose purpose, DateTime sinceUtc, CancellationToken ct = default);
    void Add(UserToken token);
}

public interface IServiceCatalogRepository
{
    Task<List<CatalogService>> GetServicesAsync(bool includeInactive, CancellationToken ct = default);
    Task<List<StoneAddOn>> GetAddOnsAsync(bool includeInactive, CancellationToken ct = default);
    Task<CatalogService?> FindServiceAsync(int id, CancellationToken ct = default);
    Task<StoneAddOn?> FindAddOnAsync(int id, CancellationToken ct = default);
    Task<List<StoneAddOn>> FindAddOnsAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);
    Task<bool> ServiceNameExistsAsync(string category, string name, int? exceptId, CancellationToken ct = default);
    Task<bool> AddOnNameExistsAsync(string name, int? exceptId, CancellationToken ct = default);
    void AddService(CatalogService service);
    void AddAddOn(StoneAddOn addOn);
}

/// <summary>The part of a booking the schedule needs.</summary>
public sealed record ScheduledAppointment(int BookingId, DateOnly Date, TimeOnly StartTime, int DurationMinutes);

/// <summary>A balance paid at the salon and when Leyah recorded it (UTC).</summary>
public sealed record BalanceReceipt(DateTime ReceivedAt, decimal Amount);

/// <summary>A refund that actually went back to a client, and when (UTC).</summary>
public sealed record RefundSent(DateTime SentAt, decimal Amount);

public sealed record BookingSearchCriteria(DateOnly? Date, BookingStatus? Status, string? ClientName, int Page, int PageSize, int? ServiceId = null,
    bool OpenOnly = false);

public interface IBookingRepository
{
    void Add(Booking booking);
    void AddCancellation(Cancellation cancellation);
    Task<Booking?> GetDetailsAsync(int id, CancellationToken ct = default);

    /// <summary>The booking held (or since paid) for this Pay click, with details; null if none.</summary>
    Task<Booking?> FindByPaymentIdempotencyKeyAsync(Guid key, CancellationToken ct = default);

    /// <summary>Saves the provider's session on a booking without touching anything else (the webhook may already have run).</summary>
    Task SetCheckoutAsync(int bookingId, string sessionId, string checkoutUrl, CancellationToken ct = default);

    /// <summary>Holds whose time ran out before they were paid.</summary>
    Task<List<Booking>> GetExpiredHoldsAsync(DateTime utcNow, CancellationToken ct = default);
    /// <summary>Every booking waiting for Leyah to confirm it.</summary>
    Task<List<Booking>> GetPendingAsync(CancellationToken ct = default);
    /// <summary>The client's times still held while they pay (their hold hasn't run out).</summary>
    Task<int> CountOpenHoldsAsync(int clientId, DateTime utcNow, CancellationToken ct = default);

    Task<int?> FindIdByCheckoutSessionAsync(string sessionId, CancellationToken ct = default);
    void RemoveCancellation(Cancellation cancellation);
    Task<List<Booking>> GetForClientAsync(int clientId, CancellationToken ct = default);
    Task<(List<Booking> Items, int TotalCount)> SearchAsync(BookingSearchCriteria criteria, CancellationToken ct = default);
    Task<List<Booking>> GetForDateAsync(DateOnly date, CancellationToken ct = default);
    Task<List<Booking>> GetInDateRangeAsync(DateOnly from, DateOnly to, CancellationToken ct = default);

    /// <summary>Per day between the dates: (date, all bookings, Pending or Confirmed ones). Counts only, no details.</summary>
    Task<List<(DateOnly Date, int Count, int ActiveCount)>> CountByDayAsync(DateOnly from, DateOnly to, CancellationToken ct = default);
    /// <summary>Start and length of every Pending or Confirmed booking on the date.</summary>
    Task<List<ScheduledAppointment>> GetActiveOnDateAsync(DateOnly date, CancellationToken ct = default);

    /// <summary>Pending or Confirmed bookings on or after the date.</summary>
    Task<List<ScheduledAppointment>> GetActiveFromDateAsync(DateOnly from, CancellationToken ct = default);
    Task<int> CountByStatusAsync(BookingStatus status, CancellationToken ct = default);
    Task<int> CountCreatedBetweenAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);
    Task<List<Booking>> GetCancelledBetweenAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);
    Task<decimal> SumBalancesReceivedAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);
    /// <summary>When each booking in the range was made (UTC), for reports that sort them into days in one query.</summary>
    Task<List<DateTime>> GetCreatedTimesBetweenAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);
    /// <summary>Each balance received in the range, with when it was recorded (UTC), for reports that sort them into days.</summary>
    Task<List<BalanceReceipt>> GetBalancesReceivedBetweenAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);
    /// <summary>Each refund sent in the range (by hand, or online once it arrived), for reports that sort them into days.</summary>
    Task<List<RefundSent>> GetRefundsSentBetweenAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);

    /// <summary>Pending or Confirmed bookings between the dates, soonest first, with their details.</summary>
    Task<List<Booking>> GetUpcomingAsync(DateOnly from, DateOnly to, CancellationToken ct = default);
    /// <summary>Pending bookings, Confirmed ones up to today and Completed ones since balanceSince, oldest first.</summary>
    Task<List<Booking>> GetAttentionCandidatesAsync(DateOnly today, DateOnly balanceSince, CancellationToken ct = default);
    Task<List<Booking>> GetDueForReminderAsync(DateOnly fromDate, DateOnly toDate, CancellationToken ct = default);

    /// <summary>
    /// Takes an exclusive lock on the whole date until the current transaction ends. Appointments of different
    /// lengths can clash without sharing a start time, so everything that adds or moves an appointment, or blocks
    /// time, on that date queues here and then checks for overlaps with what is committed (Isolation, Ref 6.3).
    /// Must be called inside a transaction.
    /// </summary>
    Task LockDayAsync(DateOnly date, CancellationToken ct = default);
}

public interface IPaymentRepository
{
    void Add(Payment payment);
    Task<Payment?> FindByIdempotencyKeyAsync(Guid key, CancellationToken ct = default);
    Task<Payment?> GetSucceededForBookingAsync(int bookingId, CancellationToken ct = default);
    Task<decimal> SumSucceededAsync(DateTime? fromUtc, DateTime? toUtc, CancellationToken ct = default);
    Task<List<Payment>> GetSucceededBetweenAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);
}

public interface IBlockedSlotRepository
{
    void Add(BlockedSlot slot);
    Task<BlockedSlot?> FindAsync(int id, CancellationToken ct = default);
    Task<List<BlockedSlot>> GetForDateAsync(DateOnly date, CancellationToken ct = default);
    Task<List<BlockedSlot>> GetInRangeAsync(DateOnly from, DateOnly to, CancellationToken ct = default);
}

/// <summary>The single salon_settings row (closing time).</summary>
public interface ISalonSettingsRepository
{
    Task<SalonSettings> GetAsync(CancellationToken ct = default);
    Task<List<string>> GetOutOfStockColorsAsync(CancellationToken ct = default);
    Task SetOutOfStockAsync(string color, bool outOfStock, CancellationToken ct = default);
}

public interface IBookingDraftRepository
{
    Task<BookingDraft?> GetForClientAsync(int clientId, CancellationToken ct = default);
    void Add(BookingDraft draft);
    void Remove(BookingDraft draft);

    /// <summary>Deletes the client's draft straight away, inside the caller's transaction if there is one.</summary>
    Task DeleteForClientAsync(int clientId, CancellationToken ct = default);
}

public interface IFeedbackRepository
{
    void Add(Feedback feedback);
    Task<Feedback?> FindBySubmissionKeyAsync(Guid key, CancellationToken ct = default);
    Task<List<Feedback>> GetForClientAsync(int clientId, CancellationToken ct = default);
    Task<Feedback?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<(List<Feedback> Items, int TotalCount)> GetPageAsync(int page, int pageSize, CancellationToken ct = default);

    /// <summary>Number of ratings per star value (1-5).</summary>
    Task<Dictionary<int, int>> CountByRatingAsync(CancellationToken ct = default);

    /// <summary>The comments Leyah chose for the home page, newest first, leaving out deleted clients.</summary>
    Task<List<Feedback>> GetShownOnHomeAsync(CancellationToken ct = default);
}

public sealed record AuditLogCriteria(int? UserId, string? Action, DateTime? FromUtc, DateTime? ToUtc, int Page, int PageSize);

public interface IAuditLogRepository
{
    void Add(AuditLog entry);
    Task<(List<AuditLog> Items, int TotalCount)> SearchAsync(AuditLogCriteria criteria, CancellationToken ct = default);

    /// <summary>Whether an entry with this action, about this record, whose details start with this text, was already written.</summary>
    Task<bool> ExistsAsync(string action, string entityType, string entityId, string detailsStart, CancellationToken ct = default);

    /// <summary>Every entry with one of these actions, oldest first (the deletion requests and what became of them).</summary>
    Task<List<AuditLog>> GetByActionsAsync(IReadOnlyCollection<string> actions, string entityType, string? entityId = null, CancellationToken ct = default);
}

internal sealed class UserRepository(AppDbContext db) : IUserRepository
{
    private IQueryable<User> Live => db.Users.Where(u => !u.IsDeleted);

    public Task<User?> GetByIdAsync(int id, CancellationToken ct) => Live.FirstOrDefaultAsync(u => u.Id == id, ct);

    // Postgres compares text case by case: usernames are matched on their lower-case copy, emails are stored in lower case.
    public Task<User?> FindByUsernameOrEmailAsync(string usernameOrEmail, CancellationToken ct)
    {
        var key = usernameOrEmail.ToLowerInvariant();
        return Live.FirstOrDefaultAsync(u => u.UsernameKey == key || u.Email == key, ct);
    }

    public Task<User?> FindByEmailAsync(string email, CancellationToken ct)
    {
        var key = email.ToLowerInvariant();
        return Live.FirstOrDefaultAsync(u => u.Email == key, ct);
    }

    // Uniqueness checks include soft-deleted rows because the UNIQUE indexes do too.
    public Task<bool> UsernameExistsAsync(string username, CancellationToken ct)
    {
        var key = username.ToLowerInvariant();
        return db.Users.AnyAsync(u => u.UsernameKey == key, ct);
    }

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct)
    {
        var key = email.ToLowerInvariant();
        return db.Users.AnyAsync(u => u.Email == key, ct);
    }
    public Task<bool> PhoneNumberExistsAsync(string phoneNumber, CancellationToken ct) => db.Users.AnyAsync(u => u.PhoneNumber == phoneNumber, ct);
    public Task<bool> PhoneNumberUsedByOtherAsync(string phoneNumber, int userId, CancellationToken ct) =>
        db.Users.AnyAsync(u => u.PhoneNumber == phoneNumber && u.Id != userId, ct);

    public async Task<(List<User> Items, int Total)> SearchClientsAsync(string? search, int page, int pageSize, CancellationToken ct)
    {
        var query = Live.Where(u => u.Role == UserRole.Client);
        if (!string.IsNullOrWhiteSpace(search))
        {
            // Case doesn't matter in a search: "kyla" finds "Kyla".
            var text = search.Trim().ToLowerInvariant();
            query = query.Where(u => u.UsernameKey.Contains(text) || u.Email.Contains(text) || u.PhoneNumber.Contains(text)
                                     || (u.FirstName + " " + u.LastName).ToLower().Contains(text));
        }
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(u => u.Username).Skip((page - 1) * pageSize).Take(pageSize).AsNoTracking().ToListAsync(ct);
        return (items, total);
    }

    public void Add(User user) => db.Users.Add(user);
}

internal sealed class UserTokenRepository(AppDbContext db) : IUserTokenRepository
{
    public Task<UserToken?> FindByHashAsync(UserTokenPurpose purpose, string tokenHash, CancellationToken ct) =>
        db.UserTokens.FirstOrDefaultAsync(t => t.Purpose == purpose && t.TokenHash == tokenHash, ct);

    public Task<UserToken?> GetLatestUnconsumedAsync(int userId, UserTokenPurpose purpose, CancellationToken ct) =>
        db.UserTokens
            .Where(t => t.UserId == userId && t.Purpose == purpose && t.ConsumedAt == null)
            .OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id)
            .FirstOrDefaultAsync(ct);

    public Task<List<UserToken>> GetUnconsumedAsync(int userId, UserTokenPurpose purpose, CancellationToken ct) =>
        db.UserTokens.Where(t => t.UserId == userId && t.Purpose == purpose && t.ConsumedAt == null).ToListAsync(ct);

    public Task<List<UserToken>> GetCreatedSinceAsync(int userId, UserTokenPurpose purpose, DateTime sinceUtc, CancellationToken ct) =>
        db.UserTokens.Where(t => t.UserId == userId && t.Purpose == purpose && t.CreatedAt >= sinceUtc).ToListAsync(ct);

    public void Add(UserToken token) => db.UserTokens.Add(token);
}

internal sealed class ServiceCatalogRepository(AppDbContext db) : IServiceCatalogRepository
{
    public Task<List<CatalogService>> GetServicesAsync(bool includeInactive, CancellationToken ct) =>
        db.Services.Where(s => !s.IsDeleted && (includeInactive || s.IsActive)).OrderBy(s => s.Id).ToListAsync(ct);

    public Task<List<StoneAddOn>> GetAddOnsAsync(bool includeInactive, CancellationToken ct) =>
        db.AddOns.Where(a => !a.IsDeleted && (includeInactive || a.IsActive)).OrderBy(a => a.Id).ToListAsync(ct);

    public Task<CatalogService?> FindServiceAsync(int id, CancellationToken ct) =>
        db.Services.FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted, ct);

    public Task<StoneAddOn?> FindAddOnAsync(int id, CancellationToken ct) =>
        db.AddOns.FirstOrDefaultAsync(a => a.Id == id && !a.IsDeleted, ct);

    public Task<List<StoneAddOn>> FindAddOnsAsync(IReadOnlyCollection<int> ids, CancellationToken ct) =>
        db.AddOns.Where(a => ids.Contains(a.Id) && !a.IsDeleted).ToListAsync(ct);

    public Task<bool> ServiceNameExistsAsync(string category, string name, int? exceptId, CancellationToken ct) =>
        db.Services.AnyAsync(s => EF.Property<string>(s, "category") == category && s.Name == name && s.Id != exceptId, ct);

    public Task<bool> AddOnNameExistsAsync(string name, int? exceptId, CancellationToken ct) =>
        db.AddOns.AnyAsync(a => a.Name == name && a.Id != exceptId, ct);

    public void AddService(CatalogService service) => db.Services.Add(service);
    public void AddAddOn(StoneAddOn addOn) => db.AddOns.Add(addOn);
}

internal sealed class BookingRepository(AppDbContext db) : IBookingRepository
{
    private IQueryable<Booking> Live => db.Bookings.Where(b => !b.IsDeleted);

    /// <summary>
    /// Bookings as Leyah sees them: without holds that were never paid (still open on Xendit's page, or expired).
    /// Same rule as <see cref="Booking.IsUnpaidHold"/>.
    /// </summary>
    private IQueryable<Booking> ForLeyah => Live.Where(b => !(b.AmountPaid == 0 && b.PaymentIdempotencyKey != null &&
        (b.Status == BookingStatus.AwaitingPayment || b.Status == BookingStatus.Cancelled)));

    private IQueryable<Booking> WithDetails => Details(Live);
    private IQueryable<Booking> WithDetailsForLeyah => Details(ForLeyah);

    private static IQueryable<Booking> Details(IQueryable<Booking> bookings) => bookings
        .Include(b => b.Client)
        .Include(b => b.Service)
        .Include(b => b.RemovalService)
        .Include(b => b.AddOns).ThenInclude(a => a.AddOn)
        .Include(b => b.NailColors)
        .Include(b => b.Cancellation).ThenInclude(c => c!.CancelledBy)
        .Include(b => b.ConfirmedBy)
        .Include(b => b.Payments)
        .Include(b => b.ReferenceImages.Where(r => !r.IsDeleted).OrderBy(r => r.Id))
        .AsSplitQuery();

    /// <summary>Bookings that take their time slot: paid ones, and holds while the client pays on Xendit's page.</summary>
    private IQueryable<Booking> HoldsSlot => Live.Where(b =>
        b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.AwaitingPayment);

    public void Add(Booking booking) => db.Bookings.Add(booking);
    public void AddCancellation(Cancellation cancellation) => db.Cancellations.Add(cancellation);

    public Task<Booking?> GetDetailsAsync(int id, CancellationToken ct) => WithDetails.FirstOrDefaultAsync(b => b.Id == id, ct);

    public Task<Booking?> FindByPaymentIdempotencyKeyAsync(Guid key, CancellationToken ct) =>
        WithDetails.FirstOrDefaultAsync(b => b.PaymentIdempotencyKey == key, ct);

    public Task SetCheckoutAsync(int bookingId, string sessionId, string checkoutUrl, CancellationToken ct) =>
        db.Bookings.Where(b => b.Id == bookingId)
            .ExecuteUpdateAsync(s => s.SetProperty(b => b.CheckoutSessionId, sessionId).SetProperty(b => b.CheckoutUrl, checkoutUrl), ct);

    public async Task<int?> FindIdByCheckoutSessionAsync(string sessionId, CancellationToken ct) =>
        await Live.Where(b => b.CheckoutSessionId == sessionId).Select(b => (int?)b.Id).FirstOrDefaultAsync(ct);

    public void RemoveCancellation(Cancellation cancellation) => db.Cancellations.Remove(cancellation);

    public Task<int> CountOpenHoldsAsync(int clientId, DateTime utcNow, CancellationToken ct) =>
        Live.CountAsync(b => b.ClientId == clientId && b.Status == BookingStatus.AwaitingPayment && b.PaymentHoldUntil > utcNow, ct);

    public Task<List<Booking>> GetPendingAsync(CancellationToken ct) =>
        WithDetails.Where(b => b.Status == BookingStatus.Pending).ToListAsync(ct);

    public Task<List<Booking>> GetExpiredHoldsAsync(DateTime utcNow, CancellationToken ct) =>
        Live.Where(b => b.Status == BookingStatus.AwaitingPayment && b.PaymentHoldUntil <= utcNow).ToListAsync(ct);

    public Task<List<Booking>> GetForClientAsync(int clientId, CancellationToken ct) =>
        WithDetails.Where(b => b.ClientId == clientId)
            .OrderByDescending(b => b.BookingDate).ThenByDescending(b => b.StartTime)
            .ToListAsync(ct);

    public async Task<(List<Booking> Items, int TotalCount)> SearchAsync(BookingSearchCriteria c, CancellationToken ct)
    {
        // Unpaid holds are listed only when asked for by their status ("Awaiting payment").
        var query = c.Status == BookingStatus.AwaitingPayment ? WithDetails : WithDetailsForLeyah;
        if (c.Date is { } date)
            query = query.Where(b => b.BookingDate == date);
        if (c.Status is { } status)
            query = query.Where(b => b.Status == status);
        else if (c.OpenOnly)
            query = query.Where(b => b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed);
        if (c.ServiceId is { } serviceId)
            query = query.Where(b => b.ServiceId == serviceId || b.RemovalServiceId == serviceId);
        if (!string.IsNullOrWhiteSpace(c.ClientName))
        {
            // Case doesn't matter in a search ("gc-2026" finds "GC-2026…", "kyla" finds "Kyla").
            var name = c.ClientName.Trim().ToLowerInvariant();
            query = query.Where(b =>
                (b.GuestName != null && b.GuestName.ToLower().Contains(name)) ||
                (b.Client.FirstName + " " + b.Client.LastName).ToLower().Contains(name) || b.Client.UsernameKey.Contains(name) ||
                b.Service.Name.ToLower().Contains(name) || b.Payments.Any(p => p.ReferenceNumber.ToLower().Contains(name)));
        }

        var total = await query.CountAsync(ct);
        // Open bookings are work still to do, so the soonest comes first; any other list starts with the latest.
        var ordered = c.OpenOnly && c.Status is null
            ? query.OrderBy(b => b.BookingDate).ThenBy(b => b.StartTime)
            : query.OrderByDescending(b => b.BookingDate).ThenBy(b => b.StartTime);
        var items = await ordered
            .Skip((c.Page - 1) * c.PageSize).Take(c.PageSize)
            .ToListAsync(ct);
        return (items, total);
    }

    public Task<List<Booking>> GetForDateAsync(DateOnly date, CancellationToken ct) =>
        WithDetailsForLeyah.Where(b => b.BookingDate == date).OrderBy(b => b.StartTime).ToListAsync(ct);

    public Task<List<Booking>> GetInDateRangeAsync(DateOnly from, DateOnly to, CancellationToken ct) =>
        WithDetailsForLeyah.Where(b => b.BookingDate >= from && b.BookingDate <= to).ToListAsync(ct);

    public async Task<List<(DateOnly Date, int Count, int ActiveCount)>> CountByDayAsync(DateOnly from, DateOnly to, CancellationToken ct)
    {
        var rows = await ForLeyah.Where(b => b.BookingDate >= from && b.BookingDate <= to)
            .GroupBy(b => b.BookingDate)
            .Select(g => new { Date = g.Key, Count = g.Count(), Active = g.Count(b => b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed) })
            .OrderBy(x => x.Date)
            .ToListAsync(ct);
        return rows.Select(r => (r.Date, r.Count, r.Active)).ToList();
    }

    public Task<List<ScheduledAppointment>> GetActiveOnDateAsync(DateOnly date, CancellationToken ct) =>
        HoldsSlot.Where(b => b.BookingDate == date)
            .Select(b => new ScheduledAppointment(b.Id, b.BookingDate, b.StartTime, b.DurationMinutes)).ToListAsync(ct);

    public Task<List<ScheduledAppointment>> GetActiveFromDateAsync(DateOnly from, CancellationToken ct) =>
        HoldsSlot.Where(b => b.BookingDate >= from)
            .Select(b => new ScheduledAppointment(b.Id, b.BookingDate, b.StartTime, b.DurationMinutes)).ToListAsync(ct);

    public Task<int> CountByStatusAsync(BookingStatus status, CancellationToken ct) => ForLeyah.CountAsync(b => b.Status == status, ct);

    public Task<int> CountCreatedBetweenAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct) =>
        ForLeyah.CountAsync(b => b.CreatedAt >= fromUtc && b.CreatedAt < toUtc, ct);

    public Task<List<Booking>> GetCancelledBetweenAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct) =>
        ForLeyah.Include(b => b.Cancellation)
            .Where(b => b.Cancellation != null && b.Cancellation.CancelledAt >= fromUtc && b.Cancellation.CancelledAt < toUtc)
            .ToListAsync(ct);

    public async Task<decimal> SumBalancesReceivedAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct) =>
        await Live.Where(b => b.BalanceReceivedAt >= fromUtc && b.BalanceReceivedAt < toUtc).SumAsync(b => (decimal?)b.BalanceReceived, ct) ?? 0;

    public Task<List<DateTime>> GetCreatedTimesBetweenAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct) =>
        ForLeyah.Where(b => b.CreatedAt >= fromUtc && b.CreatedAt < toUtc).Select(b => b.CreatedAt).ToListAsync(ct);

    public Task<List<BalanceReceipt>> GetBalancesReceivedBetweenAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct) =>
        Live.Where(b => b.BalanceReceivedAt >= fromUtc && b.BalanceReceivedAt < toUtc)
            .Select(b => new BalanceReceipt(b.BalanceReceivedAt!.Value, b.BalanceReceived))
            .ToListAsync(ct);

    public Task<List<RefundSent>> GetRefundsSentBetweenAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct) =>
        Live.Where(b => b.RefundSentAt >= fromUtc && b.RefundSentAt < toUtc)
            .Select(b => new RefundSent(b.RefundSentAt!.Value, b.RefundDue))
            .ToListAsync(ct);

    public Task<List<Booking>> GetUpcomingAsync(DateOnly from, DateOnly to, CancellationToken ct) =>
        WithDetails.Where(b => (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed) && b.BookingDate >= from && b.BookingDate <= to)
            .OrderBy(b => b.BookingDate).ThenBy(b => b.StartTime)
            .ToListAsync(ct);

    public Task<List<Booking>> GetAttentionCandidatesAsync(DateOnly today, DateOnly balanceSince, CancellationToken ct) =>
        WithDetailsForLeyah.Where(b => b.Status == BookingStatus.Pending ||
                               (b.Status == BookingStatus.Confirmed && b.BookingDate <= today) ||
                               (b.Status == BookingStatus.Completed && b.BookingDate >= balanceSince) ||
                               (b.RefundDue > 0 && b.RefundSentAt == null) ||
                               (b.ColorRequestStatus == ColorRequestStatus.Pending && b.Status == BookingStatus.Confirmed))
            .OrderBy(b => b.BookingDate).ThenBy(b => b.StartTime)
            .ToListAsync(ct);

    public Task<List<Booking>> GetDueForReminderAsync(DateOnly fromDate, DateOnly toDate, CancellationToken ct) =>
        WithDetails.Where(b => b.Status == BookingStatus.Confirmed && b.ReminderSentAt == null &&
                               b.BookingDate >= fromDate && b.BookingDate <= toDate)
            .ToListAsync(ct);

    /// <summary>Keeps the booking-day locks apart from any other advisory locks in the database.</summary>
    private const int BookingDayLockSpace = 4201;

    public async Task LockDayAsync(DateOnly date, CancellationToken ct)
    {
        // A Postgres advisory lock keyed on the date, held until the transaction commits or rolls back. A request that
        // waits more than 15 seconds gives up (lock_timeout covers advisory locks too) and the client is asked to retry.
        // The day number is a plain integer parameter, not text pasted into the SQL.
        var day = date.DayNumber;
        try
        {
            await db.Database.ExecuteSqlRawAsync("SET LOCAL lock_timeout = '15s'", ct);
            await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({BookingDayLockSpace}, {day})", ct);
        }
        catch (Npgsql.PostgresException pg) when (pg.SqlState is Npgsql.PostgresErrorCodes.LockNotAvailable or Npgsql.PostgresErrorCodes.DeadlockDetected)
        {
            throw new ConflictException("The system is busy with another request for the same day. Please try again.", "concurrency_conflict");
        }
    }
}

internal sealed class PaymentRepository(AppDbContext db) : IPaymentRepository
{
    public void Add(Payment payment) => db.Payments.Add(payment);

    public Task<Payment?> FindByIdempotencyKeyAsync(Guid key, CancellationToken ct) =>
        db.Payments.Include(p => p.Booking).FirstOrDefaultAsync(p => p.IdempotencyKey == key, ct);

    public Task<Payment?> GetSucceededForBookingAsync(int bookingId, CancellationToken ct) =>
        db.Payments.Where(p => p.BookingId == bookingId && p.Status == PaymentStatus.Succeeded)
            .OrderBy(p => p.PaidAt).FirstOrDefaultAsync(ct);

    public async Task<decimal> SumSucceededAsync(DateTime? fromUtc, DateTime? toUtc, CancellationToken ct) =>
        await db.Payments
            .Where(p => p.Status == PaymentStatus.Succeeded && (fromUtc == null || p.PaidAt >= fromUtc) && (toUtc == null || p.PaidAt < toUtc))
            .SumAsync(p => (decimal?)p.Amount, ct) ?? 0m;

    public Task<List<Payment>> GetSucceededBetweenAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct) =>
        db.Payments.Where(p => p.Status == PaymentStatus.Succeeded && p.PaidAt >= fromUtc && p.PaidAt < toUtc).ToListAsync(ct);
}

internal sealed class BlockedSlotRepository(AppDbContext db) : IBlockedSlotRepository
{
    private IQueryable<BlockedSlot> Live => db.BlockedSlots.Where(s => !s.IsDeleted);

    public void Add(BlockedSlot slot) => db.BlockedSlots.Add(slot);
    public Task<BlockedSlot?> FindAsync(int id, CancellationToken ct) => Live.FirstOrDefaultAsync(s => s.Id == id, ct);
    public Task<List<BlockedSlot>> GetForDateAsync(DateOnly date, CancellationToken ct) => Live.Where(s => s.Date == date).ToListAsync(ct);

    public Task<List<BlockedSlot>> GetInRangeAsync(DateOnly from, DateOnly to, CancellationToken ct) =>
        Live.Where(s => s.Date >= from && s.Date <= to).OrderBy(s => s.Date).ThenBy(s => s.StartTime).ToListAsync(ct);
}

internal sealed class AuditLogRepository(AppDbContext db) : IAuditLogRepository
{
    public void Add(AuditLog entry) => db.AuditLogs.Add(entry);

    public Task<List<AuditLog>> GetByActionsAsync(IReadOnlyCollection<string> actions, string entityType, string? entityId, CancellationToken ct) =>
        db.AuditLogs.Where(a => actions.Contains(a.Action) && a.EntityType == entityType && (entityId == null || a.EntityId == entityId))
            .OrderBy(a => a.CreatedAt).ThenBy(a => a.Id).ToListAsync(ct);

    public Task<bool> ExistsAsync(string action, string entityType, string entityId, string detailsStart, CancellationToken ct) =>
        db.AuditLogs.AnyAsync(a => a.Action == action && a.EntityType == entityType && a.EntityId == entityId
                                   && a.Details != null && a.Details.StartsWith(detailsStart), ct);

    public async Task<(List<AuditLog> Items, int TotalCount)> SearchAsync(AuditLogCriteria c, CancellationToken ct)
    {
        var query = db.AuditLogs.Include(a => a.User).AsQueryable();
        if (c.UserId is { } userId)
            query = query.Where(a => a.UserId == userId);
        if (!string.IsNullOrWhiteSpace(c.Action))
            query = query.Where(a => a.Action == c.Action);
        if (c.FromUtc is { } from)
            query = query.Where(a => a.CreatedAt >= from);
        if (c.ToUtc is { } to)
            query = query.Where(a => a.CreatedAt < to);

        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
            .Skip((c.Page - 1) * c.PageSize).Take(c.PageSize).ToListAsync(ct);
        return (items, total);
    }
}

internal sealed class BookingDraftRepository(AppDbContext db) : IBookingDraftRepository
{
    public Task<BookingDraft?> GetForClientAsync(int clientId, CancellationToken ct) =>
        db.BookingDrafts.FirstOrDefaultAsync(d => d.ClientId == clientId, ct);

    public void Add(BookingDraft draft) => db.BookingDrafts.Add(draft);
    public void Remove(BookingDraft draft) => db.BookingDrafts.Remove(draft);

    public Task DeleteForClientAsync(int clientId, CancellationToken ct) =>
        db.BookingDrafts.Where(d => d.ClientId == clientId).ExecuteDeleteAsync(ct);
}

internal sealed class FeedbackRepository(AppDbContext db) : IFeedbackRepository
{
    public void Add(Feedback feedback) => db.Feedback.Add(feedback);

    public Task<Feedback?> FindBySubmissionKeyAsync(Guid key, CancellationToken ct) =>
        db.Feedback.FirstOrDefaultAsync(f => f.SubmissionKey == key, ct);

    public Task<List<Feedback>> GetForClientAsync(int clientId, CancellationToken ct) =>
        db.Feedback.Where(f => f.ClientId == clientId).OrderByDescending(f => f.CreatedAt).ThenByDescending(f => f.Id).ToListAsync(ct);

    public Task<Feedback?> GetByIdAsync(int id, CancellationToken ct) => db.Feedback.Include(f => f.Client).FirstOrDefaultAsync(f => f.Id == id, ct);

    public async Task<(List<Feedback> Items, int TotalCount)> GetPageAsync(int page, int pageSize, CancellationToken ct)
    {
        var total = await db.Feedback.CountAsync(ct);
        var items = await db.Feedback.Include(f => f.Client).OrderByDescending(f => f.CreatedAt).ThenByDescending(f => f.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (items, total);
    }

    public Task<Dictionary<int, int>> CountByRatingAsync(CancellationToken ct) =>
        db.Feedback.GroupBy(f => f.Rating).Select(g => new { Rating = g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Rating, g => g.Count, ct);

    public Task<List<Feedback>> GetShownOnHomeAsync(CancellationToken ct) =>
        db.Feedback.Include(f => f.Client)
            .Where(f => f.ShowOnHome && f.Comment != null && !f.Client.IsDeleted)
            .OrderByDescending(f => f.CreatedAt).ThenByDescending(f => f.Id)
            .ToListAsync(ct);
}

public interface IGalleryPhotoRepository
{
    Task<List<GalleryPhoto>> GetAllAsync(CancellationToken ct = default);
    Task<GalleryPhoto?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<int> CountAsync(CancellationToken ct = default);
    void Add(GalleryPhoto photo);
    void Remove(GalleryPhoto photo);
}

internal sealed class GalleryPhotoRepository(AppDbContext db) : IGalleryPhotoRepository
{
    // Newest first, as Leyah adds them.
    public Task<List<GalleryPhoto>> GetAllAsync(CancellationToken ct) => db.GalleryPhotos.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id).ToListAsync(ct);
    public Task<GalleryPhoto?> GetByIdAsync(int id, CancellationToken ct) => db.GalleryPhotos.FirstOrDefaultAsync(p => p.Id == id, ct);
    public Task<int> CountAsync(CancellationToken ct) => db.GalleryPhotos.CountAsync(ct);
    public void Add(GalleryPhoto photo) => db.GalleryPhotos.Add(photo);
    public void Remove(GalleryPhoto photo) => db.GalleryPhotos.Remove(photo);
}

internal sealed class SalonSettingsRepository(AppDbContext db) : ISalonSettingsRepository
{
    public async Task<SalonSettings> GetAsync(CancellationToken ct) =>
        await db.SalonSettings.FirstOrDefaultAsync(s => s.Id == SalonSettings.SingletonId, ct)
        ?? throw new InvalidOperationException("The salon_settings row is missing. Apply the database migrations.");

    public Task<List<string>> GetOutOfStockColorsAsync(CancellationToken ct) =>
        db.OutOfStockColors.AsNoTracking().Select(c => c.Color).ToListAsync(ct);

    public async Task SetOutOfStockAsync(string color, bool outOfStock, CancellationToken ct)
    {
        var existing = await db.OutOfStockColors.FirstOrDefaultAsync(c => c.Color == color, ct);
        if (outOfStock && existing is null)
            db.OutOfStockColors.Add(new OutOfStockColor { Color = color });
        else if (!outOfStock && existing is not null)
            db.OutOfStockColors.Remove(existing);
    }
}
