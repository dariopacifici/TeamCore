using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TeamCore.Models;

public class Club
{
    public int Id { get; set; }
    [Required]
    public string Name { get; set; } = "Polisportiva Esempio S.S.D.";
    public string? Address { get; set; } = "Palazzetto dello Sport, Viale dello Sport";
    public string? City { get; set; } = "00000 Città di esempio";
    public string? Email { get; set; } = "info@example.com";
    public string? Phone { get; set; } = "06 0000000";
    public string? Website { get; set; } = "https://www.example.com";
    public string? VatNumber { get; set; } = "00000000000";
    public string? Iban { get; set; } = "IT00 X000 0000 0000 0000 0000 000";
    public int SiblingDiscountPct { get; set; } = 10;
    public int DefaultInstallments { get; set; } = 2;
    public int ReminderDaysBefore { get; set; } = 7;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class User
{
    public int Id { get; set; }
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
    [Required]
    public string PasswordHash { get; set; } = string.Empty;
    [Required]
    public string FirstName { get; set; } = string.Empty;
    [Required]
    public string LastName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public UserRole Role { get; set; } = UserRole.Member;
    public MemberType? MemberType { get; set; }
    public bool Active { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string FullName => $"{FirstName} {LastName}";

    public ICollection<Athlete> Athletes { get; set; } = new List<Athlete>();
    public ICollection<Team> CoachedTeams { get; set; } = new List<Team>();
    public ICollection<Post> Posts { get; set; } = new List<Post>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    public ICollection<Order> Orders { get; set; } = new List<Order>();
    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
}

public class Athlete
{
    public int Id { get; set; }
    [Required]
    public string FirstName { get; set; } = string.Empty;
    [Required]
    public string LastName { get; set; } = string.Empty;
    public DateTime BirthDate { get; set; }
    public string? FiscalCode { get; set; }
    public string? Gender { get; set; }
    public bool IsSelf { get; set; } = false;

    public int AccountId { get; set; }
    public User Account { get; set; } = null!;

    public DateTime? MedicalCertExpiry { get; set; }
    public string? MedicalCertFileName { get; set; }
    public DateTime? CertReminderAt { get; set; }
    public string? DefaultSize { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string FullName => $"{FirstName} {LastName}";

    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    public ICollection<Charge> Charges { get; set; } = new List<Charge>();
    public ICollection<Order> Orders { get; set; } = new List<Order>();
    public ICollection<Attendance> Attendances { get; set; } = new List<Attendance>();
}

public class Season
{
    public int Id { get; set; }
    [Required]
    public string Name { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool Active { get; set; } = false;

    public ICollection<Team> Teams { get; set; } = new List<Team>();
}

public class Section
{
    public int Id { get; set; }
    [Required]
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public ICollection<Team> Teams { get; set; } = new List<Team>();
}

public class Team
{
    public int Id { get; set; }
    [Required]
    public string Name { get; set; } = string.Empty;
    public string? Category { get; set; }
    public string? Description { get; set; }

    public int SectionId { get; set; }
    public Section Section { get; set; } = null!;

    public int SeasonId { get; set; }
    public Season Season { get; set; } = null!;

    public int? CoachId { get; set; }
    public User? Coach { get; set; }

    public int AnnualFeeCents { get; set; } = 0;
    public int? Installments { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    public ICollection<Event> Events { get; set; } = new List<Event>();
    public ICollection<Post> Posts { get; set; } = new List<Post>();
}

public class Enrollment
{
    public int Id { get; set; }
    public int AthleteId { get; set; }
    public Athlete Athlete { get; set; } = null!;

    public int TeamId { get; set; }
    public Team Team { get; set; } = null!;

    public EnrollmentStatus Status { get; set; } = EnrollmentStatus.Pending;
    public string? BaseKitSize { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Charge> Charges { get; set; } = new List<Charge>();
}

public class Charge
{
    public int Id { get; set; }
    public int AthleteId { get; set; }
    public Athlete Athlete { get; set; } = null!;

    public int? EnrollmentId { get; set; }
    public Enrollment? Enrollment { get; set; }

    public int? OrderId { get; set; }
    public Order? Order { get; set; }

    public ChargeType Type { get; set; } = ChargeType.Membership;
    [Required]
    public string Description { get; set; } = string.Empty;
    public int AmountCents { get; set; }
    public int DiscountCents { get; set; } = 0;
    public DateTime DueDate { get; set; }
    public ChargeStatus Status { get; set; } = ChargeStatus.Pending;
    public PaymentMethod? Method { get; set; }
    public DateTime? PaidAt { get; set; }
    public string? ReceiptNumber { get; set; }
    public string? ProofFileName { get; set; }
    public string? TransactionRef { get; set; }

    public int? ValidatedById { get; set; }
    public User? ValidatedBy { get; set; }

    public DateTime? LastReminderAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Product
{
    public int Id { get; set; }
    [Required]
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Category { get; set; }
    public string? ImageUrl { get; set; }
    public int PriceCents { get; set; }
    public bool Active { get; set; } = true;
    public bool RequiredAtEnrollment { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ProductVariant> Variants { get; set; } = new List<ProductVariant>();
}

public class ProductVariant
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    [Required]
    public string Size { get; set; } = string.Empty;
    public int Stock { get; set; } = 0;
    public int LowStockThreshold { get; set; } = 3;

    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}

public class Order
{
    public int Id { get; set; }
    public int AthleteId { get; set; }
    public Athlete Athlete { get; set; } = null!;

    public int PlacedById { get; set; }
    public User PlacedBy { get; set; } = null!;

    public OrderReason Reason { get; set; } = OrderReason.Extra;
    public OrderStatus Status { get; set; } = OrderStatus.PendingPayment;
    public int TotalCents { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public Charge? Charge { get; set; }
}

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public int VariantId { get; set; }
    public ProductVariant Variant { get; set; } = null!;

    public int Quantity { get; set; } = 1;
    public int UnitPriceCents { get; set; }
}

public class Venue
{
    public int Id { get; set; }
    [Required]
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? Notes { get; set; }

    public ICollection<Event> Events { get; set; } = new List<Event>();
}

public class Event
{
    public int Id { get; set; }
    [Required]
    public string Title { get; set; } = string.Empty;
    public EventType Type { get; set; } = EventType.Training;

    public int? TeamId { get; set; }
    public Team? Team { get; set; }

    public int? VenueId { get; set; }
    public Venue? Venue { get; set; }

    public DateTime StartAt { get; set; }
    public DateTime? EndAt { get; set; }
    public string? Opponent { get; set; }
    public string? HomeAway { get; set; }
    public string? Notes { get; set; }
    public bool ConvocationsSent { get; set; } = false;

    public int? CreatedById { get; set; }
    public User? CreatedBy { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Attendance> Attendances { get; set; } = new List<Attendance>();
}

public class Attendance
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public Event Event { get; set; } = null!;

    public int AthleteId { get; set; }
    public Athlete Athlete { get; set; } = null!;

    public bool Convoked { get; set; } = false;
    public RsvpStatus Rsvp { get; set; } = RsvpStatus.Pending;
    public string? RsvpNote { get; set; }
    public DateTime? RespondedAt { get; set; }
    public bool? Present { get; set; }
}

public class Post
{
    public int Id { get; set; }
    [Required]
    public string Title { get; set; } = string.Empty;
    [Required]
    public string Body { get; set; } = string.Empty;

    public int? TeamId { get; set; }
    public Team? Team { get; set; }

    public int AuthorId { get; set; }
    public User Author { get; set; } = null!;

    public bool Pinned { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Notification
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    [Required]
    public string Title { get; set; } = string.Empty;
    [Required]
    public string Body { get; set; } = string.Empty;
    public string? Link { get; set; }
    public bool IsRead { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class AuditLog
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public User? User { get; set; }

    [Required]
    public string Action { get; set; } = string.Empty;
    [Required]
    public string Entity { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string? Details { get; set; }
    public string? IpAddress { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
