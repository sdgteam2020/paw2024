
using ASPNetCoreIdentityCustomFields.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using swas.BAL.DTO;
using swas.DAL.Logger;
using swas.DAL.Mapper;
using swas.DAL.Models;


namespace swas.DAL
{
    [AllowAnonymous]
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {

        }

        public DbSet<tbl_LoginLog> tbl_LoginLog { get; set; }
    public DbSet<Types> tbl_Type { get; set; }
        public DbSet<UnitDtl> tbl_mUnitBranch { get; set; }
        public DbSet<tbl_AttHistory> AttHistory { get; set; }
        public DbSet<tbl_mStatus> mStatus { get; set; }
        public DbSet<tbl_Projects> Projects { get; set; }
        public DbSet<tbl_mStakeHolder> mStakeHolder { get; set; }
        public DbSet<tbl_mStages> mStages { get; set; }
        public DbSet<tbl_mActions> mActions { get; set; }
        public DbSet<tbl_Comment> Comment { get; set; }
        public DbSet<tbl_ProjStakeHolderMov> ProjStakeHolderMov { get; set; }
        public DbSet<tbl_ProjStakeHolderCcMov> ProjStakeHolderCcMov { get; set; }
        public DbSet<mCommand> mCommand { get; set; }
        public DbSet<mCorps> mCorps { get; set; }
       
        public DbSet<mAppType> mAppType { get; set; }
        public DbSet<mHostType> mHostType { get; set; }
        public DbSet<tbl_mUnitBranch> mUnitBranch { get; set; } 

        public DbSet<mRank> mRank { get; set; }
       
        public DbSet<ChartModel> ChartModel { get; set; }
        public DbSet<ChartModelS> ChartModelS { get; set; }
        public DbSet<StkComment> StkComment { get; set; }
        public DbSet<Notification> Notification { get; set; }
        public DbSet<StkStatus> StkStatus { get; set; }
     
        public DbSet<trnWhiteListed> trnWhiteListed { get; set; }
        public DbSet<TrnUnitStatusMapping> TrnUnitStatusMapping { get; set; }
        public DbSet<TrnStatusActionsMapping> TrnStatusActionsMapping { get; set; }
       
        public DbSet<mUserMapChat> mUserMapChat { get; set; }
        public DbSet<TrnChatMsg> TrnChatMsg { get; set; }
        public DbSet<mCalendar> mCalendar { get; set; }

        public DbSet<LogEntry> Errors { get; set; }
        public DbSet<AddNewProject> AddNewProjects   { get; set; }
        public DbSet<DTOForeClose> dTOForeCloses   { get; set; }

       
        public DbSet<DToWhiteListeds> WhiteListedProjects { get; set; }
        public DbSet<DateApproval> DateApproval { get; set; }
        public DbSet<LegacyHistory> LegacyHistory { get; set; }
        public virtual DbSet<trnRemainder> TrnRemainders { get; set; } = null!;
        public DbSet<tbl_mCertificate> tbl_mCertificate { get; set; }
        public DbSet<tbl_mCertificateContent>tbl_mCertificateContent { get; set; }
        public DbSet<DocumentType> DocumentTypes { get; set; }
        public DbSet<PermissionMaster> PermissionMaster { get; set; }

        public DbSet<UnitClaims> UnitClaims { get; set; }
        public DbSet<ProjectForeclose> ProjectForecloses { get; set; }
        public DbSet<AuditLog> AuditLog { get; set; }
        public DbSet<MstProjectSearchType> MstProjectSearchTypes { get; set; }
        public DbSet<mProposal> mProposals { get; set; }
        public DbSet<MAppointment> MAppointments { get; set; }
        public DbSet<MSusNo> MSusNo { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
           
            base.OnModelCreating(modelBuilder);


            modelBuilder.Entity<ApplicationUser>()
                .Property(e => e.RoleName)
                .HasColumnType("nvarchar(max)");

            modelBuilder.Entity<ApplicationUser>()
              .Property(e => e.RoleName_IAM)
              .HasColumnType("nvarchar(max)");

            modelBuilder.Entity<ApplicationUser>()
                .Property(e => e.description_iam)
                .HasColumnType("nvarchar(max)");


            modelBuilder.Entity<ApplicationUser>()
                .Property(e => e.domain_iam)
                .HasColumnType("nvarchar(max)");


            modelBuilder.Entity<ApplicationUser>()
              .Property(e => e.unitid)
              .HasColumnType("int");

            modelBuilder.Entity<ApplicationUser>()
       .Property(e => e.appointment)
       .HasColumnType("int")
       .IsRequired(false);
            modelBuilder.Entity<trnWhiteListed>()
    .Property(x => x.ContactNo)
    .HasColumnType("nvarchar(50)")
   .HasMaxLength(50);


            modelBuilder.Entity<DateApproval>().ToTable("DateApproval");
            modelBuilder.Entity<LegacyHistory>().ToTable("LegacyHistory");
            modelBuilder.Entity<trnRemainder>().ToTable("trnRemainder");
            modelBuilder.Entity<MstProjectSearchType>().ToTable("MstProjectSearchType");
            modelBuilder.Entity<mProposal>().ToTable("mProposal");
            modelBuilder.Entity<tbl_mCertificateContent>().ToTable("tbl_mCertificateContent");
            modelBuilder.Entity<MAppointment>().ToTable("MAppointment");
            modelBuilder.Entity<MSusNo>().ToTable("MSusNo");

            modelBuilder.Entity<AddNewProject>().HasNoKey(); // Mark as keyless entity
            modelBuilder.Entity<DTOForeClose>().HasNoKey(); // Mark as keyless entity

            modelBuilder.Entity<UnitClaims>()
      .HasOne(x => x.PermissionMaster)
      .WithMany(x => x.UnitClaims)
      .HasForeignKey(x => x.PermissionId)
      .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<DateApproval>()
    .Property(x => x.User)
    .HasColumnType("varchar(50)")
    .HasMaxLength(50)
    .IsUnicode(false);
        }

    }


}
