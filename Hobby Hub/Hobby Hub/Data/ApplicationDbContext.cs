using Hobby_Hub.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
    {
        public DbSet<UserProfile> UserProfiles { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Hobby> Hobbies { get; set; }

        public DbSet<Organizer> Organizers { get; set; }
        public DbSet<Activity> Activities { get; set; }
        public DbSet<ActivitySession> ActivitySessions { get; set; }
        public DbSet<ActivityRequest> ActivityRequests { get; set; }
        public DbSet<ActivityOffer> ActivityOffers { get; set; }

        public DbSet<Enrollment> Enrollments { get; set; }
        public DbSet<Invoice> Invoices { get; set; }
        public DbSet<OrganizerPayout> OrganizerPayouts { get; set; }
        public DbSet<OrganizerPayoutEnrollment> OrganizerPayoutEnrollments { get; set; }
        public DbSet<PaymentTransaction> PaymentTransactions { get; set; }

        public DbSet<Community> Communities { get; set; }
        public DbSet<CommunityMembership> CommunityMemberships { get; set; }
        public DbSet<CommunityPost> CommunityPosts { get; set; }
        public DbSet<CommunityPostReply> CommunityPostReplies { get; set; }
        public DbSet<PostReaction> PostReactions { get; set; }
        public DbSet<CommunityReplyReaction> CommunityReplyReactions { get; set; }
        public DbSet<Goal> Goals { get; set; }
        public DbSet<GoalMilestone> GoalMilestones { get; set; }
        public DbSet<GoalNote> GoalNotes { get; set; }
        public DbSet<PracticeSession> PracticeSessions { get; set; }

        public DbSet<SavedHobby> SavedHobbies { get; set; }
        public DbSet<DiscoveryQuestion> DiscoveryQuestions { get; set; }
        public DbSet<DiscoveryOption> DiscoveryOptions { get; set; }
        public DbSet<DiscoveryOptionHobby> DiscoveryOptionHobbies { get; set; }
        public DbSet<PlatformSettings> PlatformSettings { get; set; }
        public DbSet<ContentBlock> ContentBlocks { get; set; }
        public DbSet<ContactMessage> ContactMessages { get; set; }
        public DbSet<OrganizerUpdate> OrganizerUpdates { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            var profile = builder.Entity<UserProfile>();

            profile.HasKey(p => p.UserId);
            profile.Property(p => p.FullName).HasMaxLength(120).IsRequired();
            profile.Property(p => p.ProfileImage).HasMaxLength(512);
            profile.Property(p => p.CreatedAt).HasColumnType("datetime2(0)")
                .HasDefaultValueSql("SYSUTCDATETIME()");

            profile.HasOne(p => p.IdentityUser)
                .WithOne()
                .HasForeignKey<UserProfile>(p => p.IdentityUserId)
                .OnDelete(DeleteBehavior.NoAction);

            var category = builder.Entity<Category>();

            category.ToTable("Categories", table =>
                table.HasCheckConstraint("CK_Categories_SortOrder", "SortOrder >= 0"));

            category.Property(c => c.Slug).HasMaxLength(80).IsRequired();
            category.Property(c => c.Name).HasMaxLength(100).IsRequired();
            category.Property(c => c.IconKey).HasMaxLength(100);
            category.Property(c => c.TintColor).HasColumnType("char(7)").IsRequired();

            category.HasIndex(c => c.Slug).IsUnique();
            category.HasIndex(c => c.Name).IsUnique();

            var hobby = builder.Entity<Hobby>();

            hobby.ToTable("Hobbies", table =>
                table.HasCheckConstraint("CK_Hobbies_Name", "Name <> ''"));

            hobby.Property(h => h.Slug).HasMaxLength(80).IsRequired();
            hobby.Property(h => h.Name).HasMaxLength(100).IsRequired();
            hobby.Property(h => h.Definition).HasMaxLength(2000).IsRequired();
            hobby.Property(h => h.StarterStep).HasMaxLength(2000).IsRequired();
            hobby.Property(h => h.StartingRequirements).HasMaxLength(2000).IsRequired();

            hobby.Property(h => h.IconKey).HasMaxLength(100);
            hobby.Property(h => h.HomeImagePath).HasMaxLength(512);

            hobby.HasIndex(h => h.Slug).IsUnique();
            hobby.HasIndex(h => h.Name).IsUnique();

            hobby.HasOne(h => h.Category)
                .WithMany()
                .HasForeignKey(h => h.CategoryId)
                .OnDelete(DeleteBehavior.NoAction);

            ConfigureOrganizers(builder);
            ConfigureActivities(builder);
            ConfigureActivitySessions(builder);
            ConfigureActivityRequests(builder);
            ConfigureActivityOffers(builder);
            ConfigureEnrollments(builder);
            ConfigureInvoices(builder);
            ConfigureOrganizerPayouts(builder);
            ConfigureOrganizerPayoutEnrollments(builder);
            ConfigurePaymentTransactions(builder);
            ConfigureCommunities(builder);
            ConfigureCommunityMemberships(builder);
            ConfigureCommunityPosts(builder);
            ConfigureCommunityPostReplies(builder);
            ConfigurePostReactions(builder);
            ConfigureReplyReactions(builder);
            ConfigureGoals(builder);
            ConfigureGoalMilestones(builder);
            ConfigureGoalNotes(builder);
            ConfigurePracticeSessions(builder);
            ConfigureSavedHobbies(builder);
            ConfigureDiscoveryQuestions(builder);
            ConfigureDiscoveryOptions(builder);
            ConfigureDiscoveryOptionHobbies(builder);
            ConfigurePlatformSettings(builder);
            ConfigureContentBlocks(builder);
            ConfigureContactMessages(builder);
        }

        private static void ConfigureOrganizers(ModelBuilder builder)
        {
            var organizer = builder.Entity<Organizer>();

            organizer.ToTable("Organizers", table =>
            {
                table.HasCheckConstraint("CK_Organizers_PreferredContact",
                    "PreferredContact IN ('Email','WhatsApp','Phone')");
                table.HasCheckConstraint("CK_Organizers_PayoutMethod",
                    "PayoutMethod IS NULL OR PayoutMethod IN ('Bank','Wallet','CliQ')");
            });

            organizer.HasKey(x => x.OrganizerId);
            organizer.Property(x => x.BusinessName).HasMaxLength(150);
            organizer.Property(x => x.ContactName).HasMaxLength(120);
            organizer.Property(x => x.Email).HasMaxLength(256);
            organizer.Property(x => x.Phone).HasMaxLength(20).IsUnicode(false);
            organizer.Property(x => x.PreferredContact).HasMaxLength(12).IsUnicode(false);
            organizer.Property(x => x.Notes).HasMaxLength(2000);
            organizer.Property(x => x.CreatedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSUTCDATETIME()");
            organizer.Property(x => x.PayoutAccountName).HasMaxLength(120);
            organizer.Property(x => x.PayoutMethod).HasMaxLength(10).IsUnicode(false);
            organizer.Property(x => x.PayoutProvider).HasMaxLength(100);
            organizer.Property(x => x.PayoutAccountNumber).HasMaxLength(120);
            organizer.HasIndex(x => x.Email).IsUnique();
            organizer.HasOne<ApplicationUser>().WithOne()
                .HasForeignKey<Organizer>(x => x.IdentityUserId)
                .OnDelete(DeleteBehavior.NoAction);
        }

        private static void ConfigureActivities(ModelBuilder builder)
        {
            var activity = builder.Entity<Activity>();

            activity.ToTable("Activities", table =>
            {
                table.HasCheckConstraint("CK_Activities_Level",
                    "Level IN ('Beginner','Intermediate','Advanced','AllLevels')");
                table.HasCheckConstraint("CK_Activities_ActivityType",
                    "ActivityType IN ('Class','Event','Training')");
                table.HasCheckConstraint("CK_Activities_Delivery",
                    "Delivery IN ('InPerson','Online')");
                table.HasCheckConstraint("CK_Activities_Status",
                    "Status IN ('Draft','Published','Archived')");
                table.HasCheckConstraint("CK_Activities_TicketPrice",
                    "TicketPriceFils >= 0");
                table.HasCheckConstraint("CK_Activities_PublicationWindow",
                    "PublishAt < BookingClosesAt");
                table.HasCheckConstraint("CK_Activities_Capacity",
                    "Capacity > 0");
                table.HasCheckConstraint("CK_Activities_Commission",
                    "CommissionPercent BETWEEN 0 AND 100");
                table.HasCheckConstraint("CK_Activities_PublishedOrganizer",
                    "Status <> 'Published' OR OrganizerId IS NOT NULL");
                table.HasCheckConstraint("CK_Activities_PublishedVenue",
                    "Status <> 'Published' OR Delivery <> 'InPerson' OR (VenueAddress IS NOT NULL AND LEN(VenueAddress) > 0)");
                table.HasCheckConstraint("CK_Activities_VenuePin",
                    "(VenueLatitude IS NULL AND VenueLongitude IS NULL) OR " +
                    "(VenueLatitude BETWEEN -90 AND 90 AND VenueLongitude BETWEEN -180 AND 180 AND " +
                    "VenueLatitude IS NOT NULL AND VenueLongitude IS NOT NULL)");
                table.HasCheckConstraint("CK_Activities_PublishedZoom",
                    "Status <> 'Published' OR Delivery <> 'Online' OR (ZoomLink IS NOT NULL AND LEN(ZoomLink) > 0)");
            });

            activity.HasKey(x => x.ActivityId);
            activity.HasOne<Organizer>()
                .WithMany()
                .HasForeignKey(x => x.OrganizerId)
                .OnDelete(DeleteBehavior.NoAction);
            activity.HasOne<Hobby>()
                .WithMany()
                .HasForeignKey(x => x.HobbyId)
                .OnDelete(DeleteBehavior.NoAction);
            activity.Property(x => x.Title).HasMaxLength(150);
            activity.Property(x => x.Description).HasMaxLength(4000);
            activity.Property(x => x.LearningOutcomes).HasMaxLength(4000);
            activity.Property(x => x.Level).HasMaxLength(20).IsUnicode(false);
            activity.Property(x => x.ActivityType).HasMaxLength(10).IsUnicode(false);
            activity.Property(x => x.CommissionPercent).HasPrecision(5, 2);
            activity.Property(x => x.Delivery).HasMaxLength(10).IsUnicode(false);
            activity.Property(x => x.VenueAddress).HasMaxLength(1000);
            activity.Property(x => x.VenueLatitude).HasPrecision(9, 6);
            activity.Property(x => x.VenueLongitude).HasPrecision(9, 6);
            activity.Property(x => x.ZoomLink).HasMaxLength(500);
            activity.Property(x => x.ZoomMeetingId).HasMaxLength(11).IsUnicode(false);
            activity.Property(x => x.ZoomPasscode).HasMaxLength(120);
            activity.Property(x => x.CoverImage).HasMaxLength(512);
            activity.Property(x => x.PublishAt).HasColumnType("datetime2(0)");
            activity.Property(x => x.BookingClosesAt).HasColumnType("datetime2(0)");
            activity.Property(x => x.Status).HasMaxLength(10).IsUnicode(false);
            activity.HasOne<UserProfile>()
                .WithMany()
                .HasForeignKey(x => x.CreatedByUserId)
                .OnDelete(DeleteBehavior.NoAction);
            activity.Property(x => x.CreatedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSUTCDATETIME()");
            activity.Property(x => x.PublishedAt).HasColumnType("datetime2(0)");
            activity.HasOne<Category>()
                .WithMany()
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.NoAction);
        }

        private static void ConfigureActivitySessions(ModelBuilder builder)
        {
            var activitySession = builder.Entity<ActivitySession>();

            activitySession.ToTable("ActivitySessions", table =>
            {
                table.HasCheckConstraint("CK_ActivitySessions_TimeWindow",
                    "StartsAt < EndsAt");
            });

            activitySession.HasKey(x => x.ActivitySessionId);
            activitySession.HasOne<Activity>()
                .WithMany()
                .HasForeignKey(x => x.ActivityId)
                .OnDelete(DeleteBehavior.NoAction);
            activitySession.Property(x => x.StartsAt).HasColumnType("datetime2(0)");
            activitySession.Property(x => x.EndsAt).HasColumnType("datetime2(0)");
            activitySession.HasIndex(x => new { x.ActivityId, x.StartsAt }).IsUnique();
        }

        private static void ConfigureActivityRequests(ModelBuilder builder)
        {
            var activityRequest = builder.Entity<ActivityRequest>();

            activityRequest.ToTable("ActivityRequests", table =>
            {
                table.HasCheckConstraint("CK_ActivityRequests_PreferredContact",
                    "PreferredContact IN ('Email','WhatsApp','Phone')");
                table.HasCheckConstraint("CK_ActivityRequests_ReviewStatus",
                    "ReviewStatus IN ('Review','AwaitingReply','ChangesRequested','Declined','AwaitingFees','ReadyToPublish','Published')");
                table.HasCheckConstraint("CK_ActivityRequests_PayoutMethod",
                    "PayoutMethod IS NULL OR PayoutMethod IN ('Bank','Wallet','CliQ')");
            });

            activityRequest.HasKey(x => x.RequestId);
            activityRequest.HasOne<Activity>()
                .WithOne()
                .HasForeignKey<ActivityRequest>(x => x.ActivityId)
                .OnDelete(DeleteBehavior.NoAction);
            activityRequest.Property(x => x.SubmitterName).HasMaxLength(120);
            activityRequest.Property(x => x.SubmitterEmail).HasMaxLength(256);
            activityRequest.Property(x => x.SubmitterPhone).HasMaxLength(20).IsUnicode(false);
            activityRequest.Property(x => x.SubmittedBusinessName).HasMaxLength(150);
            activityRequest.Property(x => x.PreferredContact).HasMaxLength(12).IsUnicode(false);
            activityRequest.Property(x => x.Message).HasMaxLength(2000);
            activityRequest.Property(x => x.PayoutAccountName).HasMaxLength(120);
            activityRequest.Property(x => x.PayoutMethod).HasMaxLength(10).IsUnicode(false);
            activityRequest.Property(x => x.PayoutProvider).HasMaxLength(100);
            activityRequest.Property(x => x.PayoutAccountNumber).HasMaxLength(120);
            activityRequest.Property(x => x.AcceptedTermsAt).HasColumnType("datetime2(0)");
            activityRequest.Property(x => x.ReviewStatus).HasMaxLength(24).IsUnicode(false);
            activityRequest.Property(x => x.SubmittedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSUTCDATETIME()");
        }

        private static void ConfigureActivityOffers(ModelBuilder builder)
        {
            var activityOffer = builder.Entity<ActivityOffer>();

            activityOffer.ToTable("ActivityOffers", table =>
            {
                table.HasCheckConstraint("CK_ActivityOffers_Version",
                    "VersionNumber > 0");
                table.HasCheckConstraint("CK_ActivityOffers_PublicationWindow",
                    "PublishAt < BookingClosesAt");
                table.HasCheckConstraint("CK_ActivityOffers_Fees",
                    "TicketPriceFils >= 0 AND ListingFeeFils >= 0 AND HomepageFeeFils >= 0");
                table.HasCheckConstraint("CK_ActivityOffers_Commission",
                    "CommissionPercent BETWEEN 0 AND 100");
                table.HasCheckConstraint("CK_ActivityOffers_HomepageFee",
                    "IsHomepageFeatured = 1 OR HomepageFeeFils = 0");
                table.HasCheckConstraint("CK_ActivityOffers_ReceivingMethod",
                    "ReceivingMethod IS NULL OR ReceivingMethod IN ('Bank','Wallet','CliQ')");
                table.HasCheckConstraint("CK_ActivityOffers_Reply",
                    "(ReplyDecision IS NULL AND ReplyChannel IS NULL AND ReplyReference IS NULL AND RepliedAt IS NULL) OR (ReplyDecision IS NOT NULL AND ReplyDecision IN ('Accepted','ChangesRequested','Declined') AND ReplyChannel IS NOT NULL AND ReplyChannel IN ('Email','WhatsApp','Phone','Portal') AND ReplyReference IS NOT NULL AND SentAt IS NOT NULL AND RepliedAt IS NOT NULL AND RepliedAt >= SentAt)");
            });

            activityOffer.HasKey(x => x.OfferId);
            activityOffer.HasOne<ActivityRequest>()
                .WithMany()
                .HasForeignKey(x => x.RequestId)
                .OnDelete(DeleteBehavior.NoAction);
            activityOffer.HasOne<UserProfile>()
                .WithMany()
                .HasForeignKey(x => x.PreparedByUserId)
                .OnDelete(DeleteBehavior.NoAction);
            activityOffer.Property(x => x.PreparedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSUTCDATETIME()");
            activityOffer.Property(x => x.SentAt).HasColumnType("datetime2(0)");
            activityOffer.Property(x => x.PublishAt).HasColumnType("datetime2(0)");
            activityOffer.Property(x => x.BookingClosesAt).HasColumnType("datetime2(0)");
            activityOffer.Property(x => x.CommissionPercent).HasPrecision(5, 2);
            activityOffer.Property(x => x.ReceivingAccountName).HasMaxLength(120);
            activityOffer.Property(x => x.ReceivingMethod).HasMaxLength(10).IsUnicode(false);
            activityOffer.Property(x => x.ReceivingProvider).HasMaxLength(100);
            activityOffer.Property(x => x.ReceivingAccountNumber).HasMaxLength(120);
            activityOffer.Property(x => x.ReplyDecision).HasMaxLength(20).IsUnicode(false);
            activityOffer.Property(x => x.ReplyChannel).HasMaxLength(12).IsUnicode(false);
            activityOffer.Property(x => x.ReplyReference).HasMaxLength(300);
            activityOffer.Property(x => x.RepliedAt).HasColumnType("datetime2(0)");
            activityOffer.HasIndex(x => new { x.RequestId, x.VersionNumber }).IsUnique();
        }

        private static void ConfigureEnrollments(ModelBuilder builder)
        {
            var enrollment = builder.Entity<Enrollment>();

            enrollment.ToTable("Enrollments", table =>
            {
                table.HasCheckConstraint("CK_Enrollments_Status",
                    "Status IN ('PendingPayment','Confirmed','Expired','PaymentFailed')");
                table.HasCheckConstraint("CK_Enrollments_Price",
                    "BookedPriceFils >= 0");
                table.HasCheckConstraint("CK_Enrollments_Commission",
                    "BookedCommissionPercent BETWEEN 0 AND 100");
                table.HasCheckConstraint("CK_Enrollments_PaymentHold",
                    "Status <> 'PendingPayment' OR HoldExpiresAt IS NOT NULL");
            });

            enrollment.HasKey(x => x.EnrollmentId);
            enrollment.HasOne<UserProfile>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.NoAction);
            enrollment.HasOne<Activity>()
                .WithMany()
                .HasForeignKey(x => x.ActivityId)
                .OnDelete(DeleteBehavior.NoAction);
            enrollment.Property(x => x.Status).HasMaxLength(16).IsUnicode(false);
            enrollment.Property(x => x.BookedCommissionPercent).HasPrecision(5, 2);
            enrollment.Property(x => x.CreatedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSUTCDATETIME()");
            enrollment.Property(x => x.HoldExpiresAt).HasColumnType("datetime2(0)");
            enrollment.Property(x => x.ConfirmedAt).HasColumnType("datetime2(0)");
            enrollment.HasIndex(x => new { x.UserId, x.ActivityId }).IsUnique();
        }

        private static void ConfigureInvoices(ModelBuilder builder)
        {
            var invoice = builder.Entity<Invoice>();

            invoice.ToTable("Invoices", table =>
            {
                table.HasCheckConstraint("CK_Invoices_Status",
                    "Status IN ('Draft','Issued','Paid','Void')");
                table.HasCheckConstraint("CK_Invoices_ListingCharge",
                    "ListingChargeFils >= 0");
                table.HasCheckConstraint("CK_Invoices_HomepageCharge",
                    "HomepageChargeFils >= 0");
            });

            invoice.HasKey(x => x.InvoiceId);
            invoice.Property(x => x.InvoiceNumber).HasMaxLength(60);
            invoice.Property(x => x.Status).HasMaxLength(10).IsUnicode(false);
            invoice.Property(x => x.IssuedAt).HasColumnType("datetime2(0)");
            invoice.Property(x => x.DueAt).HasColumnType("datetime2(0)");
            invoice.HasOne<UserProfile>()
                .WithMany()
                .HasForeignKey(x => x.CreatedByUserId)
                .OnDelete(DeleteBehavior.NoAction);
            invoice.HasOne<ActivityOffer>()
                .WithOne()
                .HasForeignKey<Invoice>(x => x.OfferId)
                .OnDelete(DeleteBehavior.NoAction);
            invoice.HasIndex(x => x.InvoiceNumber).IsUnique();
        }

        private static void ConfigureOrganizerPayouts(ModelBuilder builder)
        {
            var organizerPayout = builder.Entity<OrganizerPayout>();

            organizerPayout.ToTable("OrganizerPayouts", table =>
            {
                table.HasCheckConstraint("CK_OrganizerPayouts_TransferMethod",
                    "TransferMethod IN ('Bank','Wallet','CliQ','PayPal')");
                table.HasCheckConstraint("CK_OrganizerPayouts_Status",
                    "Status IN ('Draft','Ready','Processing','Paid','Failed')");
                table.HasCheckConstraint("CK_OrganizerPayouts_Amount",
                    "AmountFils > 0");
            });

            organizerPayout.HasKey(x => x.PayoutId);
            organizerPayout.HasOne<Activity>()
                .WithOne()
                .HasForeignKey<OrganizerPayout>(x => x.ActivityId)
                .OnDelete(DeleteBehavior.NoAction);
            organizerPayout.Property(x => x.RecipientName).HasMaxLength(120);
            organizerPayout.Property(x => x.TransferMethod).HasMaxLength(10).IsUnicode(false);
            organizerPayout.Property(x => x.ReceivingProvider).HasMaxLength(100);
            organizerPayout.Property(x => x.RecipientAccountNumber).HasMaxLength(120);
            organizerPayout.Property(x => x.Status).HasMaxLength(12).IsUnicode(false);
            organizerPayout.HasOne<UserProfile>()
                .WithMany()
                .HasForeignKey(x => x.CreatedByUserId)
                .OnDelete(DeleteBehavior.NoAction);
            organizerPayout.Property(x => x.CreatedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSUTCDATETIME()");
            organizerPayout.Property(x => x.PaidAt).HasColumnType("datetime2(0)");
            organizerPayout.Property(x => x.Notes).HasMaxLength(2000);
        }

        private static void ConfigureOrganizerPayoutEnrollments(ModelBuilder builder)
        {
            var organizerPayoutEnrollment = builder.Entity<OrganizerPayoutEnrollment>();

            organizerPayoutEnrollment.ToTable("OrganizerPayoutEnrollments");

            organizerPayoutEnrollment.HasOne<OrganizerPayout>()
                .WithMany()
                .HasForeignKey(x => x.PayoutId)
                .OnDelete(DeleteBehavior.NoAction);
            organizerPayoutEnrollment.HasOne<Enrollment>()
                .WithOne()
                .HasForeignKey<OrganizerPayoutEnrollment>(x => x.EnrollmentId)
                .OnDelete(DeleteBehavior.NoAction);
            organizerPayoutEnrollment.HasKey(x => new { x.PayoutId, x.EnrollmentId });
        }

        private static void ConfigurePaymentTransactions(ModelBuilder builder)
        {
            var paymentTransaction = builder.Entity<PaymentTransaction>();

            paymentTransaction.ToTable("PaymentTransactions", table =>
            {
                table.HasCheckConstraint("CK_PaymentTransactions_Purpose",
                    "Purpose IN ('EnrollmentPayment','PublicationPayment','OrganizerPayout')");
                table.HasCheckConstraint("CK_PaymentTransactions_Status",
                    "Status IN ('Created','Pending','Succeeded','Failed','Expired','Unknown')");
                table.HasCheckConstraint("CK_PaymentTransactions_Amount",
                    "AmountFils > 0");
                table.HasCheckConstraint("CK_PaymentTransactions_PaymentOwner",
                    "(Purpose = 'EnrollmentPayment' AND EnrollmentId IS NOT NULL AND InvoiceId IS NULL AND PayoutId IS NULL) OR (Purpose = 'PublicationPayment' AND EnrollmentId IS NULL AND InvoiceId IS NOT NULL AND PayoutId IS NULL) OR (Purpose = 'OrganizerPayout' AND EnrollmentId IS NULL AND InvoiceId IS NULL AND PayoutId IS NOT NULL)");
                table.HasCheckConstraint("CK_PaymentTransactions_ExecutionMode",
                    "ExecutionMode IN ('Sandbox','Demo','External')");
                table.HasCheckConstraint("CK_PaymentTransactions_EnrollmentMethod",
                    "Purpose <> 'EnrollmentPayment' OR (Method IN ('CliQ','PayPal') AND ExecutionMode IN ('Sandbox','Demo'))");
            });

            paymentTransaction.HasKey(x => x.TransactionId);
            paymentTransaction.Property(x => x.Purpose).HasMaxLength(20).IsUnicode(false);
            paymentTransaction.HasOne<Enrollment>()
                .WithMany()
                .HasForeignKey(x => x.EnrollmentId)
                .OnDelete(DeleteBehavior.NoAction);
            paymentTransaction.HasOne<Invoice>()
                .WithMany()
                .HasForeignKey(x => x.InvoiceId)
                .OnDelete(DeleteBehavior.NoAction);
            paymentTransaction.HasOne<OrganizerPayout>()
                .WithMany()
                .HasForeignKey(x => x.PayoutId)
                .OnDelete(DeleteBehavior.NoAction);
            paymentTransaction.Property(x => x.Method).HasMaxLength(20).IsUnicode(false);
            paymentTransaction.Property(x => x.Status).HasMaxLength(12).IsUnicode(false);
            paymentTransaction.Property(x => x.PaymentRequestKey).HasMaxLength(100).IsUnicode(false);
            paymentTransaction.Property(x => x.StartedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSUTCDATETIME()");
            paymentTransaction.Property(x => x.ConfirmedAt).HasColumnType("datetime2(0)");
            paymentTransaction.Property(x => x.TransferReference).HasMaxLength(100);
            paymentTransaction.Property(x => x.PaymentProvider).HasMaxLength(100);
            paymentTransaction.Property(x => x.FailureReason).HasMaxLength(300);
            paymentTransaction.Property(x => x.ExecutionMode).HasMaxLength(12).IsUnicode(false);
            paymentTransaction.Property(x => x.ProviderMessageId).HasMaxLength(160);
            paymentTransaction.Property(x => x.ProviderInstructionId).HasMaxLength(160);
            paymentTransaction.HasIndex(x => x.PaymentRequestKey).IsUnique();

            paymentTransaction.HasIndex(x => x.EnrollmentId, "IX_PaymentTransactions_EnrollmentId_Filtered")
                .IsUnique()
                .HasFilter("Status = 'Succeeded' AND EnrollmentId IS NOT NULL");

            paymentTransaction.HasIndex(x => x.InvoiceId, "IX_PaymentTransactions_InvoiceId_Filtered")
                .IsUnique()
                .HasFilter("Status = 'Succeeded' AND InvoiceId IS NOT NULL");

            paymentTransaction.HasIndex(x => x.PayoutId, "IX_PaymentTransactions_PayoutId_Filtered")
                .IsUnique()
                .HasFilter("Status = 'Succeeded' AND PayoutId IS NOT NULL");
        }

        private static void ConfigureCommunities(ModelBuilder builder)
        {
            var community = builder.Entity<Community>();

            community.ToTable("Communities", table =>
            {
                table.HasCheckConstraint("CK_Communities_Status",
                    "Status IN ('Active','Archived')");
            });

            community.HasKey(x => x.CommunityId);
            community.HasOne(x => x.Hobby)
                .WithOne()
                .HasForeignKey<Community>(x => x.HobbyId)
                .OnDelete(DeleteBehavior.NoAction);
            community.Property(x => x.Name).HasMaxLength(150);
            community.Property(x => x.Description).HasMaxLength(2000);
            community.Property(x => x.Status).HasMaxLength(10).IsUnicode(false);
        }

        private static void ConfigureCommunityMemberships(ModelBuilder builder)
        {
            var communityMembership = builder.Entity<CommunityMembership>();

            communityMembership.ToTable("CommunityMemberships");

            communityMembership.HasOne<UserProfile>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.NoAction);
            communityMembership.HasOne<Community>()
                .WithMany()
                .HasForeignKey(x => x.CommunityId)
                .OnDelete(DeleteBehavior.NoAction);
            communityMembership.Property(x => x.JoinedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSUTCDATETIME()");
            communityMembership.HasKey(x => new { x.UserId, x.CommunityId });
        }

        private static void ConfigureCommunityPosts(ModelBuilder builder)
        {
            var communityPost = builder.Entity<CommunityPost>();

            communityPost.ToTable("CommunityPosts", table =>
            {
                table.HasCheckConstraint("CK_CommunityPosts_Status",
                    "Status IN ('Visible','Hidden','Removed')");
                table.HasCheckConstraint("CK_CommunityPosts_BodyLength",
                    "LEN(LTRIM(RTRIM(Body))) BETWEEN 1 AND 500");
            });

            communityPost.HasKey(x => x.PostId);
            communityPost.HasOne<Community>()
                .WithMany()
                .HasForeignKey(x => x.CommunityId)
                .OnDelete(DeleteBehavior.NoAction);
            communityPost.HasOne<UserProfile>()
                .WithMany()
                .HasForeignKey(x => x.AuthorUserId)
                .OnDelete(DeleteBehavior.NoAction);
            communityPost.Property(x => x.Body).HasMaxLength(4000);
            communityPost.Property(x => x.ImageFile).HasMaxLength(40).IsUnicode(false);
            communityPost.Property(x => x.Status).HasMaxLength(10).IsUnicode(false);
            communityPost.Property(x => x.CreatedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSUTCDATETIME()");
            communityPost.Property(x => x.UpdatedAt).HasColumnType("datetime2(0)");
        }

        private static void ConfigureCommunityPostReplies(ModelBuilder builder)
        {
            var communityPostReply = builder.Entity<CommunityPostReply>();

            communityPostReply.ToTable("CommunityPostReplies", table =>
            {
                table.HasCheckConstraint("CK_CommunityPostReplies_Status",
                    "Status IN ('Visible','Hidden','Removed')");
                table.HasCheckConstraint("CK_CommunityPostReplies_BodyLength",
                    "LEN(LTRIM(RTRIM(Body))) BETWEEN 1 AND 500");
            });

            communityPostReply.HasKey(x => x.ReplyId);
            communityPostReply.HasOne<CommunityPost>()
                .WithMany()
                .HasForeignKey(x => x.PostId)
                .OnDelete(DeleteBehavior.NoAction);
            communityPostReply.HasOne<UserProfile>()
                .WithMany()
                .HasForeignKey(x => x.AuthorUserId)
                .OnDelete(DeleteBehavior.NoAction);
            communityPostReply.Property(x => x.Body).HasMaxLength(4000);
            communityPostReply.Property(x => x.ImageFile).HasMaxLength(40).IsUnicode(false);
            communityPostReply.Property(x => x.Status).HasMaxLength(10).IsUnicode(false);
            communityPostReply.Property(x => x.CreatedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSUTCDATETIME()");
        }

        private static void ConfigurePostReactions(ModelBuilder builder)
        {
            var postReaction = builder.Entity<PostReaction>();

            postReaction.ToTable("PostReactions", table =>
                table.HasCheckConstraint("CK_PostReactions_Kind", "Kind IN ('Love','Clap','Laugh','Helpful','Fire')"));
            // Reactions from before the other kinds existed stay Helpful.
            postReaction.Property(x => x.Kind).HasMaxLength(10).IsUnicode(false).HasDefaultValue("Helpful");

            postReaction.HasOne<CommunityPost>()
                .WithMany()
                .HasForeignKey(x => x.PostId)
                .OnDelete(DeleteBehavior.NoAction);
            postReaction.HasOne<UserProfile>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.NoAction);
            postReaction.Property(x => x.CreatedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSUTCDATETIME()");
            postReaction.HasKey(x => new { x.PostId, x.UserId });
        }

        private static void ConfigureReplyReactions(ModelBuilder builder)
        {
            var reaction = builder.Entity<CommunityReplyReaction>();
            reaction.ToTable("CommunityReplyReactions", table =>
                table.HasCheckConstraint("CK_CommunityReplyReactions_Kind", "Kind IN ('Love','Clap','Laugh','Helpful','Fire')"));
            reaction.Property(item => item.Kind).HasMaxLength(10).IsUnicode(false).HasDefaultValue("Helpful");
            reaction.HasKey(item => new { item.ReplyId, item.UserId });
            reaction.HasOne<CommunityPostReply>().WithMany().HasForeignKey(item => item.ReplyId)
                .OnDelete(DeleteBehavior.NoAction);
            reaction.HasOne<UserProfile>().WithMany().HasForeignKey(item => item.UserId)
                .OnDelete(DeleteBehavior.NoAction);
            reaction.Property(item => item.CreatedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSUTCDATETIME()");
        }

        private static void ConfigureGoals(ModelBuilder builder)
        {
            var goal = builder.Entity<Goal>();

            goal.ToTable("Goals", table =>
            {
                table.HasCheckConstraint("CK_Goals_Source",
                    "Source IN ('Manual','Generator')");
                table.HasCheckConstraint("CK_Goals_PlannedMinutes",
                    "PlannedSessionMinutes BETWEEN 5 AND 480");
            });

            goal.HasKey(x => x.GoalId);
            goal.HasOne<UserProfile>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.NoAction);
            goal.HasOne<Hobby>()
                .WithMany()
                .HasForeignKey(x => x.HobbyId)
                .OnDelete(DeleteBehavior.NoAction);
            goal.Property(x => x.Title).HasMaxLength(200);
            goal.Property(x => x.Description).HasMaxLength(2000);
            goal.Property(x => x.Source).HasMaxLength(10).IsUnicode(false);
            goal.Property(x => x.CreatedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSUTCDATETIME()");
        }

        private static void ConfigureGoalMilestones(ModelBuilder builder)
        {
            var goalMilestone = builder.Entity<GoalMilestone>();

            goalMilestone.ToTable("GoalMilestones", table =>
            {
                table.HasCheckConstraint("CK_GoalMilestones_SortOrder",
                    "SortOrder >= 0");
            });

            goalMilestone.HasKey(x => x.MilestoneId);
            goalMilestone.HasOne<Goal>()
                .WithMany()
                .HasForeignKey(x => x.GoalId)
                .OnDelete(DeleteBehavior.NoAction);
            goalMilestone.Property(x => x.Title).HasMaxLength(250);
            goalMilestone.Property(x => x.Description).HasMaxLength(2000);
            goalMilestone.Property(x => x.CompletedAt).HasColumnType("datetime2(0)");
            goalMilestone.HasIndex(x => new { x.GoalId, x.SortOrder }).IsUnique();
        }

        private static void ConfigureGoalNotes(ModelBuilder builder)
        {
            var goalNote = builder.Entity<GoalNote>();

            goalNote.ToTable("GoalNotes");

            goalNote.HasKey(x => x.NoteId);
            goalNote.HasOne<Goal>()
                .WithMany()
                .HasForeignKey(x => x.GoalId)
                .OnDelete(DeleteBehavior.NoAction);
            goalNote.Property(x => x.Body).HasMaxLength(4000);
            goalNote.Property(x => x.CreatedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSUTCDATETIME()");
        }

        private static void ConfigurePracticeSessions(ModelBuilder builder)
        {
            var practiceSession = builder.Entity<PracticeSession>();

            practiceSession.ToTable("PracticeSessions", table =>
            {
                table.HasCheckConstraint("CK_PracticeSessions_Status",
                    "Status IN ('Running','Paused','Expired','Ended')");
                table.HasCheckConstraint("CK_PracticeSessions_PlannedMinutes",
                    "PlannedMinutes BETWEEN 5 AND 480");
                table.HasCheckConstraint("CK_PracticeSessions_PracticedSeconds",
                    "PracticedSeconds >= 0");
            });

            practiceSession.HasKey(x => x.SessionId);
            practiceSession.HasOne<Goal>()
                .WithMany()
                .HasForeignKey(x => x.GoalId)
                .OnDelete(DeleteBehavior.NoAction);
            practiceSession.Property(x => x.Status).HasMaxLength(10).IsUnicode(false);
            practiceSession.Property(x => x.StartedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSUTCDATETIME()");
            practiceSession.Property(x => x.LastResumedAt).HasColumnType("datetime2(0)");
            practiceSession.Property(x => x.EndedAt).HasColumnType("datetime2(0)");
        }

        private static void ConfigureSavedHobbies(ModelBuilder builder)
        {
            var savedHobby = builder.Entity<SavedHobby>();

            savedHobby.ToTable("SavedHobbies");

            savedHobby.HasOne<UserProfile>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.NoAction);
            savedHobby.HasOne<Hobby>()
                .WithMany()
                .HasForeignKey(x => x.HobbyId)
                .OnDelete(DeleteBehavior.NoAction);
            savedHobby.Property(x => x.SavedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSUTCDATETIME()");
            savedHobby.HasKey(x => new { x.UserId, x.HobbyId });
        }

        private static void ConfigureDiscoveryQuestions(ModelBuilder builder)
        {
            var discoveryQuestion = builder.Entity<DiscoveryQuestion>();

            discoveryQuestion.ToTable("DiscoveryQuestions", table =>
            {
                table.HasCheckConstraint("CK_DiscoveryQuestions_Type",
                    "QuestionType IN ('Rating','Single','Multi')");
                table.HasCheckConstraint("CK_DiscoveryQuestions_Role",
                    "QuestionRole IN ('Interest','Context')");
                table.HasCheckConstraint("CK_DiscoveryQuestions_SortOrder",
                    "SortOrder >= 0");
            });

            discoveryQuestion.HasKey(x => x.QuestionId);
            discoveryQuestion.Property(x => x.QuestionCode).HasMaxLength(40).IsUnicode(false);
            discoveryQuestion.Property(x => x.Prompt).HasMaxLength(1000);
            discoveryQuestion.Property(x => x.QuestionType).HasMaxLength(10).IsUnicode(false);
            discoveryQuestion.Property(x => x.QuestionRole).HasMaxLength(10).IsUnicode(false);
            discoveryQuestion.HasIndex(x => x.QuestionCode).IsUnique();
        }

        private static void ConfigureDiscoveryOptions(ModelBuilder builder)
        {
            var discoveryOption = builder.Entity<DiscoveryOption>();

            discoveryOption.ToTable("DiscoveryOptions", table =>
            {
                table.HasCheckConstraint("CK_DiscoveryOptions_SortOrder",
                    "SortOrder >= 0");
                table.HasCheckConstraint("CK_DiscoveryOptions_Meaning",
                    "Meaning IN ('Positive','Negative','Unknown','Preference')");
            });

            discoveryOption.HasKey(x => x.OptionId);
            discoveryOption.HasOne<DiscoveryQuestion>()
                .WithMany()
                .HasForeignKey(x => x.QuestionId)
                .OnDelete(DeleteBehavior.NoAction);
            discoveryOption.Property(x => x.OptionCode).HasMaxLength(40).IsUnicode(false);
            discoveryOption.Property(x => x.Label).HasMaxLength(300);
            discoveryOption.Property(x => x.Meaning).HasMaxLength(12).IsUnicode(false);
            discoveryOption.HasIndex(x => new { x.QuestionId, x.OptionCode }).IsUnique();
        }

        private static void ConfigureDiscoveryOptionHobbies(ModelBuilder builder)
        {
            var discoveryOptionHobby = builder.Entity<DiscoveryOptionHobby>();

            discoveryOptionHobby.ToTable("DiscoveryOptionHobbies");

            discoveryOptionHobby.HasOne<DiscoveryOption>()
                .WithMany()
                .HasForeignKey(x => x.OptionId)
                .OnDelete(DeleteBehavior.NoAction);
            discoveryOptionHobby.HasOne<Hobby>()
                .WithMany()
                .HasForeignKey(x => x.HobbyId)
                .OnDelete(DeleteBehavior.NoAction);
            discoveryOptionHobby.HasKey(x => new { x.OptionId, x.HobbyId });
        }

        private static void ConfigurePlatformSettings(ModelBuilder builder)
        {
            var platformSettings = builder.Entity<PlatformSettings>();

            platformSettings.ToTable("PlatformSettings", table =>
            {
                table.HasCheckConstraint("CK_PlatformSettings_Singleton",
                    "SettingsId = 1");
                table.HasCheckConstraint("CK_PlatformSettings_Commission",
                    "DefaultCommissionPercent BETWEEN 0 AND 100");
                table.HasCheckConstraint("CK_PlatformSettings_ListingFee",
                    "FreeListingDailyFils >= 0");
                table.HasCheckConstraint("CK_PlatformSettings_HomepageFee",
                    "HomepageDailyFils >= 0");
                table.HasCheckConstraint("CK_PlatformSettings_DiscoveryRevision",
                    "DiscoveryRevision > 0");
                table.HasCheckConstraint("CK_PlatformSettings_ReceivingMethod",
                    "ReceivingMethod IS NULL OR ReceivingMethod IN ('Bank','Wallet','CliQ')");
            });

            platformSettings.HasKey(x => x.SettingsId);
            platformSettings.Property(x => x.SettingsId).ValueGeneratedNever();
            platformSettings.Property(x => x.SiteName).HasMaxLength(100);
            platformSettings.Property(x => x.Tagline).HasMaxLength(200);
            platformSettings.Property(x => x.ContactEmail).HasMaxLength(256);
            platformSettings.Property(x => x.ContactPhone).HasMaxLength(20).IsUnicode(false);
            platformSettings.Property(x => x.WhatsAppNumber).HasMaxLength(20).IsUnicode(false);
            platformSettings.Property(x => x.PrimaryColor).HasColumnType("char(7)");
            platformSettings.Property(x => x.SecondaryColor).HasColumnType("char(7)");
            platformSettings.Property(x => x.BackgroundColor).HasColumnType("char(7)");
            platformSettings.Property(x => x.TextColor).HasColumnType("char(7)");
            platformSettings.Property(x => x.SuccessColor).HasColumnType("char(7)");
            platformSettings.Property(x => x.WarningColor).HasColumnType("char(7)");
            platformSettings.Property(x => x.ErrorColor).HasColumnType("char(7)");
            platformSettings.Property(x => x.InfoColor).HasColumnType("char(7)");
            platformSettings.Property(x => x.DefaultCommissionPercent).HasPrecision(5, 2);
            platformSettings.HasOne<UserProfile>()
                .WithMany()
                .HasForeignKey(x => x.UpdatedByUserId)
                .OnDelete(DeleteBehavior.NoAction);
            platformSettings.Property(x => x.UpdatedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSUTCDATETIME()");
            platformSettings.Property(x => x.ReceivingAccountName).HasMaxLength(120);
            platformSettings.Property(x => x.ReceivingMethod).HasMaxLength(10).IsUnicode(false);
            platformSettings.Property(x => x.ReceivingProvider).HasMaxLength(100);
            platformSettings.Property(x => x.ReceivingAccountNumber).HasMaxLength(120);
        }

        private static void ConfigureContentBlocks(ModelBuilder builder)
        {
            var contentBlock = builder.Entity<ContentBlock>();

            contentBlock.ToTable("ContentBlocks", table =>
            {
                table.HasCheckConstraint("CK_ContentBlocks_Type",
                    "BlockType IN ('Text','Image','FAQ')");
            });

            contentBlock.HasKey(x => x.ContentBlockId);
            contentBlock.Property(x => x.BlockKey).HasMaxLength(100);
            contentBlock.Property(x => x.PageKey).HasMaxLength(60);
            contentBlock.Property(x => x.BlockType).HasMaxLength(10).IsUnicode(false);
            contentBlock.Property(x => x.Title).HasMaxLength(500);
            contentBlock.Property(x => x.ImagePath).HasMaxLength(512);
            contentBlock.Property(x => x.UpdatedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSUTCDATETIME()");
            contentBlock.HasOne<UserProfile>()
                .WithMany()
                .HasForeignKey(x => x.UpdatedByUserId)
                .OnDelete(DeleteBehavior.NoAction);
            contentBlock.HasIndex(x => x.BlockKey).IsUnique();
        }

        private static void ConfigureContactMessages(ModelBuilder builder)
        {
            var contactMessage = builder.Entity<ContactMessage>();

            contactMessage.ToTable("ContactMessages", table =>
            {
                table.HasCheckConstraint("CK_ContactMessages_Status",
                    "Status IN ('New','Read','Archived')");
            });

            contactMessage.HasKey(x => x.MessageId);
            contactMessage.HasOne<UserProfile>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.NoAction);
            contactMessage.Property(x => x.SenderName).HasMaxLength(120);
            contactMessage.Property(x => x.SenderEmail).HasMaxLength(256);
            contactMessage.Property(x => x.SubjectOrTopic).HasMaxLength(150);
            contactMessage.Property(x => x.Body).HasMaxLength(4000);
            contactMessage.Property(x => x.Status).HasMaxLength(10).IsUnicode(false);
            contactMessage.Property(x => x.SubmittedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSUTCDATETIME()");

            var update = builder.Entity<OrganizerUpdate>();

            // An answer belongs to a contact message. A message or a closing belongs to an activity request.
            update.ToTable("OrganizerUpdates", table => table.HasCheckConstraint("CK_OrganizerUpdates_Kind",
                "(Kind = 'Answer' AND ContactMessageId IS NOT NULL AND RequestId IS NULL) OR " +
                "(Kind IN ('Message','Closed') AND RequestId IS NOT NULL AND ContactMessageId IS NULL)"));

            update.HasKey(x => x.UpdateId);
            update.HasOne<Organizer>().WithMany().HasForeignKey(x => x.OrganizerId).OnDelete(DeleteBehavior.NoAction);
            update.HasOne<ActivityRequest>().WithMany().HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.NoAction);
            update.HasOne<ContactMessage>().WithMany().HasForeignKey(x => x.ContactMessageId).OnDelete(DeleteBehavior.NoAction);
            update.Property(x => x.Kind).HasMaxLength(10).IsUnicode(false);
            update.Property(x => x.Text).HasMaxLength(2000);
            // Milliseconds matter: an update saved just after "Mark all as read" must still show as new.
            update.Property(x => x.CreatedAt).HasColumnType("datetime2(3)");
            update.HasIndex(x => x.SubmissionId).IsUnique();
            update.HasIndex(x => new { x.OrganizerId, x.CreatedAt }).IsDescending(false, true);
        }
    }
}
