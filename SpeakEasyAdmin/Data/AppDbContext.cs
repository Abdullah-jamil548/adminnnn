using Microsoft.EntityFrameworkCore;
using SpeakEasyAdmin.Models;

namespace SpeakEasyAdmin.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<AdminUser> Admins => Set<AdminUser>();
    public DbSet<Therapist> Therapists => Set<Therapist>();
    public DbSet<Parent> Parents => Set<Parent>();
    public DbSet<Child> Children => Set<Child>();
    public DbSet<TherapistLink> TherapistLinks => Set<TherapistLink>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<TherapistRating> TherapistRatings => Set<TherapistRating>();
    public DbSet<Sound> Sounds => Set<Sound>();
    public DbSet<ContentItem> ContentItems => Set<ContentItem>();
    public DbSet<ContentReview> ContentReviews => Set<ContentReview>();
    public DbSet<PracticeAttempt> PracticeAttempts => Set<PracticeAttempt>();
    public DbSet<DailyTip> DailyTips => Set<DailyTip>();
    public DbSet<Announcement> Announcements => Set<Announcement>();
    public DbSet<SupportMessage> SupportMessages => Set<SupportMessage>();
    public DbSet<DeletionRequest> DeletionRequests => Set<DeletionRequest>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<AppSetting> AppSettings => Set<AppSetting>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<AdminUser>(e =>
        {
            e.ToTable("admins");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Email).HasColumnName("email").IsRequired();
            e.Property(x => x.FullName).HasColumnName("full_name").IsRequired();
            e.Property(x => x.PasswordHash).HasColumnName("password_hash").IsRequired();
            e.Property(x => x.Role).HasColumnName("role").IsRequired();
            e.Property(x => x.IsActive).HasColumnName("is_active");
            e.Property(x => x.FailedLoginCount).HasColumnName("failed_login_count");
            e.Property(x => x.LockedUntil).HasColumnName("locked_until");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        MapTherapist(mb);
        MapParentChild(mb);
        MapOversight(mb);
        MapContent(mb);
        MapCommunication(mb);
    }

    private static void MapTherapist(ModelBuilder mb)
    {
        mb.Entity<Therapist>(e =>
        {
            e.ToTable("therapists");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.FullName).HasColumnName("full_name").IsRequired();
            e.Property(x => x.Email).HasColumnName("email").IsRequired();
            e.Property(x => x.Phone).HasColumnName("phone");
            e.Property(x => x.City).HasColumnName("city");
            e.Property(x => x.Qualification).HasColumnName("qualification");
            e.Property(x => x.Specialization).HasColumnName("specialization");
            e.Property(x => x.LicenseNumber).HasColumnName("license_number");
            e.Property(x => x.Languages).HasColumnName("languages");
            e.Property(x => x.FeeAmount).HasColumnName("fee_amount").HasColumnType("numeric(10,2)");
            e.Property(x => x.Status).HasColumnName("status").IsRequired();
            e.Property(x => x.RejectionReason).HasColumnName("rejection_reason");
            e.Property(x => x.InfoRequest).HasColumnName("info_request");
            e.Property(x => x.DoctorCode).HasColumnName("doctor_code").IsRequired();
            e.Property(x => x.EmailVerified).HasColumnName("email_verified");
            e.Property(x => x.Rating).HasColumnName("rating").HasColumnType("numeric(3,2)");
            e.Property(x => x.AppliedAt).HasColumnName("applied_at");
            e.Property(x => x.ReviewedAt).HasColumnName("reviewed_at");
            e.Property(x => x.ReviewedBy).HasColumnName("reviewed_by");
        });
    }

    private static void MapParentChild(ModelBuilder mb)
    {
        mb.Entity<Parent>(e =>
        {
            e.ToTable("parents");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.FullName).HasColumnName("full_name").IsRequired();
            e.Property(x => x.Email).HasColumnName("email").IsRequired();
            e.Property(x => x.Phone).HasColumnName("phone");
            e.Property(x => x.City).HasColumnName("city");
            e.Property(x => x.AuthProvider).HasColumnName("auth_provider").IsRequired();
            e.Property(x => x.IsVerified).HasColumnName("is_verified");
            e.Property(x => x.Status).HasColumnName("status").IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        mb.Entity<Child>(e =>
        {
            e.ToTable("children");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ParentId).HasColumnName("parent_id");
            e.Property(x => x.Name).HasColumnName("name").IsRequired();
            e.Property(x => x.Gender).HasColumnName("gender");
            e.Property(x => x.AgeYears).HasColumnName("age_years");
            e.Property(x => x.StreakDays).HasColumnName("streak_days");
            e.Property(x => x.Status).HasColumnName("status").IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasOne(x => x.Parent).WithMany().HasForeignKey(x => x.ParentId);
        });
    }

    private static void MapOversight(ModelBuilder mb)
    {
        mb.Entity<TherapistLink>(e =>
        {
            e.ToTable("therapist_links");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TherapistId).HasColumnName("therapist_id");
            e.Property(x => x.ChildId).HasColumnName("child_id");
            e.Property(x => x.Status).HasColumnName("status").IsRequired();
            e.Property(x => x.RequestedAt).HasColumnName("requested_at");
            e.Property(x => x.Note).HasColumnName("note");
            e.HasOne(x => x.Therapist).WithMany().HasForeignKey(x => x.TherapistId);
            e.HasOne(x => x.Child).WithMany().HasForeignKey(x => x.ChildId);
        });

        mb.Entity<Appointment>(e =>
        {
            e.ToTable("appointments");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TherapistId).HasColumnName("therapist_id");
            e.Property(x => x.ChildId).HasColumnName("child_id");
            e.Property(x => x.ScheduledAt).HasColumnName("scheduled_at");
            e.Property(x => x.Status).HasColumnName("status").IsRequired();
            e.Property(x => x.Mode).HasColumnName("mode").IsRequired();
            e.Property(x => x.FeeAmount).HasColumnName("fee_amount").HasColumnType("numeric(10,2)");
            e.HasOne(x => x.Therapist).WithMany().HasForeignKey(x => x.TherapistId);
            e.HasOne(x => x.Child).WithMany().HasForeignKey(x => x.ChildId);
        });

        mb.Entity<TherapistRating>(e =>
        {
            e.ToTable("therapist_ratings");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TherapistId).HasColumnName("therapist_id");
            e.Property(x => x.ParentId).HasColumnName("parent_id");
            e.Property(x => x.Rating).HasColumnName("rating");
            e.Property(x => x.Review).HasColumnName("review");
            e.Property(x => x.IsHidden).HasColumnName("is_hidden");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasOne(x => x.Therapist).WithMany().HasForeignKey(x => x.TherapistId);
            e.HasOne(x => x.Parent).WithMany().HasForeignKey(x => x.ParentId);
        });

        mb.Entity<DeletionRequest>(e =>
        {
            e.ToTable("deletion_requests");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ParentId).HasColumnName("parent_id");
            e.Property(x => x.Reason).HasColumnName("reason");
            e.Property(x => x.Status).HasColumnName("status").IsRequired();
            e.Property(x => x.RequestedAt).HasColumnName("requested_at");
            e.Property(x => x.ProcessedBy).HasColumnName("processed_by");
            e.Property(x => x.ProcessedAt).HasColumnName("processed_at");
            e.HasOne(x => x.Parent).WithMany().HasForeignKey(x => x.ParentId);
        });
    }

    private static void MapContent(ModelBuilder mb)
    {
        mb.Entity<Sound>(e =>
        {
            e.ToTable("sounds");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Letter).HasColumnName("letter").IsRequired();
            e.Property(x => x.NameEn).HasColumnName("name_en").IsRequired();
            e.Property(x => x.NameUr).HasColumnName("name_ur").IsRequired();
            e.Property(x => x.Ipa).HasColumnName("ipa");
            e.Property(x => x.Description).HasColumnName("description");
            e.Property(x => x.SortOrder).HasColumnName("sort_order");
        });

        mb.Entity<ContentItem>(e =>
        {
            e.ToTable("content_items");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.SoundId).HasColumnName("sound_id");
            e.Property(x => x.Level).HasColumnName("level");
            e.Property(x => x.TextUr).HasColumnName("text_ur").IsRequired();
            e.Property(x => x.Transliteration).HasColumnName("transliteration");
            e.Property(x => x.PositionInWord).HasColumnName("position_in_word");
            e.Property(x => x.AudioUrl).HasColumnName("audio_url");
            e.Property(x => x.ExpectedText).HasColumnName("expected_text");
            e.Property(x => x.ValidatedByTherapist).HasColumnName("validated_by_therapist");
            e.Property(x => x.Status).HasColumnName("status").IsRequired();
            e.Property(x => x.Version).HasColumnName("version");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasOne(x => x.Sound).WithMany().HasForeignKey(x => x.SoundId);
        });

        mb.Entity<ContentReview>(e =>
        {
            e.ToTable("content_reviews");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ContentItemId).HasColumnName("content_item_id");
            e.Property(x => x.Reviewer).HasColumnName("reviewer").IsRequired();
            e.Property(x => x.Action).HasColumnName("action").IsRequired();
            e.Property(x => x.Comment).HasColumnName("comment");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasOne(x => x.ContentItem).WithMany().HasForeignKey(x => x.ContentItemId);
        });

        mb.Entity<PracticeAttempt>(e =>
        {
            e.ToTable("practice_attempts");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ChildId).HasColumnName("child_id");
            e.Property(x => x.SoundId).HasColumnName("sound_id");
            e.Property(x => x.ContentItemId).HasColumnName("content_item_id");
            e.Property(x => x.Level).HasColumnName("level");
            e.Property(x => x.Accuracy).HasColumnName("accuracy").HasColumnType("numeric(5,2)");
            e.Property(x => x.Passed).HasColumnName("passed");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasOne(x => x.Child).WithMany().HasForeignKey(x => x.ChildId);
            e.HasOne(x => x.Sound).WithMany().HasForeignKey(x => x.SoundId);
        });
    }

    private static void MapCommunication(ModelBuilder mb)
    {
        mb.Entity<DailyTip>(e =>
        {
            e.ToTable("daily_tips");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TitleUr).HasColumnName("title_ur").IsRequired();
            e.Property(x => x.BodyUr).HasColumnName("body_ur").IsRequired();
            e.Property(x => x.TipDate).HasColumnName("tip_date").HasColumnType("date");
            e.Property(x => x.IsActive).HasColumnName("is_active");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        mb.Entity<Announcement>(e =>
        {
            e.ToTable("announcements");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Title).HasColumnName("title").IsRequired();
            e.Property(x => x.Body).HasColumnName("body").IsRequired();
            e.Property(x => x.Audience).HasColumnName("audience").IsRequired();
            e.Property(x => x.RecipientCount).HasColumnName("recipient_count");
            e.Property(x => x.SentBy).HasColumnName("sent_by");
            e.Property(x => x.SentAt).HasColumnName("sent_at");
        });

        mb.Entity<SupportMessage>(e =>
        {
            e.ToTable("support_messages");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ParentName).HasColumnName("parent_name").IsRequired();
            e.Property(x => x.ParentEmail).HasColumnName("parent_email").IsRequired();
            e.Property(x => x.Subject).HasColumnName("subject").IsRequired();
            e.Property(x => x.Message).HasColumnName("message").IsRequired();
            e.Property(x => x.Status).HasColumnName("status").IsRequired();
            e.Property(x => x.AssignedTo).HasColumnName("assigned_to");
            e.Property(x => x.Reply).HasColumnName("reply");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.ResolvedAt).HasColumnName("resolved_at");
        });

        mb.Entity<AuditLog>(e =>
        {
            e.ToTable("audit_logs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.AdminEmail).HasColumnName("admin_email").IsRequired();
            e.Property(x => x.Action).HasColumnName("action").IsRequired();
            e.Property(x => x.Entity).HasColumnName("entity").IsRequired();
            e.Property(x => x.EntityId).HasColumnName("entity_id");
            e.Property(x => x.Details).HasColumnName("details");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        mb.Entity<AppSetting>(e =>
        {
            e.ToTable("app_settings");
            e.HasKey(x => x.Key);
            e.Property(x => x.Key).HasColumnName("key").IsRequired();
            e.Property(x => x.Value).HasColumnName("value").IsRequired();
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        });
    }
}
