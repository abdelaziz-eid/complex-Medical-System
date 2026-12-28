using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MedicalComplexMvc.Models;

// CLR types follow the SQL types exactly (tinyint=byte, smallint=short, bigint=long, date -> [Column(TypeName="date")]).
// Navigation properties are read-only helpers for LINQ; writes always use the scalar foreign keys.

public class MedicalComplex
{
    [Key] public int ComplexId { get; set; }
    [Required, StringLength(50), Display(Name = "Code")] public string Code { get; set; } = "";
    [Required, StringLength(200), Display(Name = "Name")] public string Name { get; set; } = "";
    [Required, StringLength(500), Display(Name = "Address")] public string Address { get; set; } = "";
    [StringLength(2000), Display(Name = "Description")] public string? Description { get; set; }
    [StringLength(300), Display(Name = "Website")] public string? Website { get; set; }
    [StringLength(500)] public string? Logo { get; set; }
    [StringLength(100), Display(Name = "Medical license number")] public string? MedicalLicenseNumber { get; set; }
    [Column(TypeName = "date"), DataType(DataType.Date), Display(Name = "Opening date")] public DateTime? OpeningDate { get; set; }
    [Required, StringLength(64), Display(Name = "Time zone id")] public string TimeZoneId { get; set; } = "UTC";
    [Required, Display(Name = "Status")] public string Status { get; set; } = "Active";
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}

public class ComplexContact
{
    [Key] public int ContactId { get; set; }
    public int ComplexId { get; set; }
    [Required, Display(Name = "Type")] public string ContactType { get; set; } = "Phone";
    [Required, StringLength(256), Display(Name = "Value")] public string ContactValue { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public class LocalAdmin
{
    [Key, DatabaseGenerated(DatabaseGeneratedOption.None)] public int ComplexId { get; set; }
    [Required, StringLength(100), Display(Name = "Username")] public string Username { get; set; } = "";
    [Required, StringLength(500)] public string PasswordHash { get; set; } = "";
    public int FailedLoginCount { get; set; }
    public DateTime? LockoutEnd { get; set; }
    [Required, Display(Name = "Status")] public string Status { get; set; } = "Active";
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
}

[PrimaryKey(nameof(ComplexId), nameof(SequenceName))]
public class ComplexSequence
{
    public int ComplexId { get; set; }
    [StringLength(30)] public string SequenceName { get; set; } = "";
    public long NextValue { get; set; } = 1;
}

public class Clinic
{
    [Key] public int ClinicId { get; set; }
    public int ComplexId { get; set; }
    [Required, StringLength(200), Display(Name = "Name")] public string Name { get; set; } = "";
    [Required, StringLength(50), Display(Name = "Code")] public string Code { get; set; } = "";
    [StringLength(2000), Display(Name = "Description")] public string? Description { get; set; }
    [Required, StringLength(100), Display(Name = "Specialty")] public string Specialty { get; set; } = "";
    [Range(1, 50), Display(Name = "Max doctors")] public byte MaxDoctors { get; set; } = 6;
    [Range(1, 6), Display(Name = "Max shifts per day")] public byte MaxShiftsPerDay { get; set; } = 6;
    [Column(TypeName = "date"), DataType(DataType.Date), Display(Name = "Opening date")] public DateTime? OpeningDate { get; set; }
    [Column(TypeName = "date"), DataType(DataType.Date), Display(Name = "Closing date")] public DateTime? ClosingDate { get; set; }
    [Required, Display(Name = "Status")] public string Status { get; set; } = "Active";
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}

public class Doctor
{
    [Key] public int DoctorId { get; set; }
    public int ComplexId { get; set; }
    [Required, StringLength(200), Display(Name = "Full name")] public string FullName { get; set; } = "";
    [Required, StringLength(30), Display(Name = "Phone")] public string Phone { get; set; } = "";
    [EmailAddress, StringLength(256), Display(Name = "Email")] public string? Email { get; set; }
    [StringLength(100), Display(Name = "License number")] public string? LicenseNumber { get; set; }
    [Column(TypeName = "date"), DataType(DataType.Date), Display(Name = "License issued")] public DateTime? LicenseIssueDate { get; set; }
    [Column(TypeName = "date"), DataType(DataType.Date), Display(Name = "License expires")] public DateTime? LicenseExpiryDate { get; set; }
    [Range(1, 70), Display(Name = "Years of experience")] public short YearsOfExperience { get; set; } = 1;
    [Required, StringLength(100), Display(Name = "Specialty")] public string Specialty { get; set; } = "";
    [StringLength(1000), Display(Name = "Specialty description")] public string? SpecialtyDescription { get; set; }
    [StringLength(500), Display(Name = "Education")] public string? Education { get; set; }
    [Column(TypeName = "date"), DataType(DataType.Date), Display(Name = "Date of birth")] public DateTime? DateOfBirth { get; set; }
    [StringLength(500), Display(Name = "Address")] public string? Address { get; set; }
    [Column(TypeName = "date"), DataType(DataType.Date), Display(Name = "Employment start")] public DateTime EmploymentStartDate { get; set; } = DateTime.Today;
    [Column(TypeName = "date"), DataType(DataType.Date), Display(Name = "Employment end")] public DateTime? EmploymentEndDate { get; set; }
    [Required, Display(Name = "Status")] public string Status { get; set; } = "Active";
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}

public class DoctorAccount
{
    [Key] public int DoctorAccountId { get; set; }
    public int ComplexId { get; set; }
    public int DoctorId { get; set; }
    [Required, StringLength(100), Display(Name = "Username")] public string Username { get; set; } = "";
    [Required, StringLength(500)] public string PasswordHash { get; set; } = "";
    [Required, Display(Name = "Status")] public string Status { get; set; } = "Active";
    public int FailedLoginCount { get; set; }
    public DateTime? LockoutEnd { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Doctor? Doctor { get; set; }
}

public class DoctorClinicAssignment
{
    [Key] public int AssignmentId { get; set; }
    public int ComplexId { get; set; }
    [Display(Name = "Doctor")] public int DoctorId { get; set; }
    [Display(Name = "Clinic")] public int ClinicId { get; set; }
    [Column(TypeName = "date"), DataType(DataType.Date), Display(Name = "Start date")] public DateTime StartDate { get; set; } = DateTime.Today;
    [Column(TypeName = "date"), DataType(DataType.Date), Display(Name = "End date")] public DateTime? EndDate { get; set; }
    [Range(5, 240), Display(Name = "Consultation minutes")] public short ConsultationDurationMinutes { get; set; } = 15;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Doctor? Doctor { get; set; }
    public Clinic? Clinic { get; set; }
}

public class DoctorAvailability
{
    [Key] public int AvailabilityId { get; set; }
    public int ComplexId { get; set; }
    public int DoctorId { get; set; }
    [Column(TypeName = "date"), DataType(DataType.Date), Display(Name = "Available date")] public DateTime AvailableDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public Doctor? Doctor { get; set; }
}

public class Patient
{
    [Key] public int PatientId { get; set; }
    public int ComplexId { get; set; }
    [StringLength(30), Display(Name = "Patient number")] public string PatientNumber { get; set; } = "";
    [Required, StringLength(200), Display(Name = "Full name")] public string FullName { get; set; } = "";
    [Required, StringLength(30), Display(Name = "Phone")] public string Phone { get; set; } = "";
    [Column(TypeName = "date"), DataType(DataType.Date), Display(Name = "Date of birth")] public DateTime DateOfBirth { get; set; } = DateTime.Today.AddYears(-30);
    [Required, RegularExpression("^(Male|Female)$"), Display(Name = "Gender")] public string Gender { get; set; } = "Male";
    [StringLength(500), Display(Name = "Address")] public string? Address { get; set; }
    [EmailAddress, StringLength(256), Display(Name = "Email")] public string? Email { get; set; }
    [Display(Name = "Medical history")] public string? MedicalHistory { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}

public class RelatedPerson
{
    [Key] public int RelatedPersonId { get; set; }
    public int ComplexId { get; set; }
    public int PatientId { get; set; }
    [Required, StringLength(200), Display(Name = "Full name")] public string FullName { get; set; } = "";
    [Required, StringLength(30), Display(Name = "Phone")] public string Phone { get; set; } = "";
    [Required, StringLength(50), Display(Name = "Relationship")] public string Relationship { get; set; } = "";
    [Required, Display(Name = "Type")] public string RelationType { get; set; } = "Guardian";
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class ShiftTemplate
{
    [Key] public int ShiftTemplateId { get; set; }
    public int ComplexId { get; set; }
    [Display(Name = "Clinic")] public int ClinicId { get; set; }
    [Range(0, 6), Display(Name = "Day of week (0=Sunday)")] public byte DayOfWeek { get; set; }
    [Column(TypeName = "time(0)"), DataType(DataType.Time), Display(Name = "Start")] public TimeSpan StartTime { get; set; } = new(9, 0, 0);
    [Column(TypeName = "time(0)"), DataType(DataType.Time), Display(Name = "End")] public TimeSpan EndTime { get; set; } = new(13, 0, 0);
    [Column(TypeName = "date"), DataType(DataType.Date), Display(Name = "Effective from")] public DateTime EffectiveFrom { get; set; } = DateTime.Today;
    [Column(TypeName = "date"), DataType(DataType.Date), Display(Name = "Effective to")] public DateTime? EffectiveTo { get; set; }
    [Display(Name = "Active")] public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Clinic? Clinic { get; set; }
}

public class Shift
{
    [Key] public long ShiftId { get; set; }
    public int ComplexId { get; set; }
    public int ClinicId { get; set; }
    public int? ShiftTemplateId { get; set; }
    public int? AssignmentId { get; set; }
    [Column(TypeName = "date"), Display(Name = "Shift date")] public DateTime ShiftDate { get; set; }
    public byte ShiftNumber { get; set; }
    [Display(Name = "Start date time")] public DateTime StartDateTime { get; set; }
    [Display(Name = "End date time")] public DateTime EndDateTime { get; set; }
    [Display(Name = "Consultation duration minutes")] public short? ConsultationDurationMinutes { get; set; }
    public DateTime? BookedAt { get; set; }
    [Required, Display(Name = "Status")] public string Status { get; set; } = "Available";
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
    [Timestamp] public byte[]? RowVersion { get; set; }
    public Clinic? Clinic { get; set; }
    public ShiftTemplate? Template { get; set; }
    public DoctorClinicAssignment? Assignment { get; set; }
}

public class AppointmentSlot
{
    [Key] public long SlotId { get; set; }
    public int ComplexId { get; set; }
    public long ShiftId { get; set; }
    public short SlotIndex { get; set; }
    [Display(Name = "Start date time")] public DateTime StartDateTime { get; set; }
    [Display(Name = "End date time")] public DateTime EndDateTime { get; set; }
    [Display(Name = "Is blocked")] public bool IsBlocked { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    [Timestamp] public byte[]? RowVersion { get; set; }
    public Shift? Shift { get; set; }
}

public class Appointment
{
    [Key] public long AppointmentId { get; set; }
    public int ComplexId { get; set; }
    public int PatientId { get; set; }
    public long SlotId { get; set; }
    [StringLength(30), Display(Name = "Appointment number")] public string AppointmentNumber { get; set; } = "";
    [Required, Display(Name = "Status")] public string Status { get; set; } = "Booked";
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    [Timestamp] public byte[]? RowVersion { get; set; }
    public Patient? Patient { get; set; }
    public AppointmentSlot? Slot { get; set; }
}

public class MedicalVisit
{
    [Key] public long VisitId { get; set; }
    public int ComplexId { get; set; }
    public long AppointmentId { get; set; }
    public int PatientId { get; set; }
    public int DoctorId { get; set; }
    [Required, Display(Name = "Diagnosis")] public string Diagnosis { get; set; } = "";
    [Required, Display(Name = "Treatment")] public string Treatment { get; set; } = "";
    [Display(Name = "Visit date time")] public DateTime VisitDateTime { get; set; }
    public DateTime CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    [Timestamp] public byte[]? RowVersion { get; set; }
    public Patient? Patient { get; set; }
    public Doctor? Doctor { get; set; }
    public Appointment? Appointment { get; set; }
}

public class MedicalAttachment
{
    [Key] public long AttachmentId { get; set; }
    public int ComplexId { get; set; }
    public int PatientId { get; set; }
    [Display(Name = "Visit")] public long? VisitId { get; set; }
    [Required, StringLength(260), Display(Name = "File name")] public string FileName { get; set; } = "";
    [Required, StringLength(500)] public string FilePath { get; set; } = "";
    [Required, Display(Name = "Category")] public string FileType { get; set; } = "MedicalReport";
    [Required, StringLength(100)] public string ContentType { get; set; } = "";
    public long SizeBytes { get; set; }
    public DateTime UploadedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Patient? Patient { get; set; }
    public MedicalVisit? Visit { get; set; }
}
