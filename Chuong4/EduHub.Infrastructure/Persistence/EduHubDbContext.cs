using EduHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduHub.Infrastructure.Persistence;

public class EduHubDbContext(DbContextOptions<EduHubDbContext> options) : DbContext(options)
{
    public DbSet<Member> Members => Set<Member>();
    public DbSet<Club> Clubs => Set<Club>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Registration> Registrations => Set<Registration>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Member>(b =>
        {
            b.ToTable("members");
            b.HasKey(m => m.Id);
            b.Property(m => m.StudentId).HasMaxLength(20).IsRequired();
            b.HasIndex(m => m.StudentId).IsUnique();
            b.Property(m => m.FullName).HasMaxLength(150).IsRequired();
            b.Property(m => m.Email).HasMaxLength(200).IsRequired();
            b.HasIndex(m => m.Email).IsUnique();
        });

        modelBuilder.Entity<Club>(b =>
        {
            b.ToTable("clubs");
            b.HasKey(c => c.Id);
            b.Property(c => c.Name).HasMaxLength(150).IsRequired();
            b.Property(c => c.Description).HasMaxLength(1000);
        });

        modelBuilder.Entity<Event>(b =>
        {
            b.ToTable("events");
            b.HasKey(e => e.Id);
            b.Property(e => e.Name).HasMaxLength(200).IsRequired();
            b.Property(e => e.Description).HasMaxLength(2000);
            b.Property(e => e.Location).HasMaxLength(200);
            b.Property(e => e.Capacity).HasDefaultValue(100);
            b.HasOne<Club>()
                .WithMany()
                .HasForeignKey(e => e.ClubId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Registration>(b =>
        {
            b.ToTable("registrations");
            b.HasKey(r => r.Id);
            b.Property(r => r.Status).HasMaxLength(20).IsRequired();
            b.HasOne<Member>()
                .WithMany()
                .HasForeignKey(r => r.MemberId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasOne<Event>()
                .WithMany()
                .HasForeignKey(r => r.EventId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(r => new { r.MemberId, r.EventId }).IsUnique();
        });
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (await Clubs.AnyAsync(ct))
        {
            return;
        }

        var clubIt = Club.Create("CLB Công nghệ thông tin", "Nghiên cứu lập trình, AI và phát triển phần mềm.");
        var clubMedia = Club.Create("CLB Truyền thông", "Sáng tạo nội dung, nhiếp ảnh và sự kiện sinh viên.");
        var clubEnglish = Club.Create("CLB Tiếng Anh", "Giao tiếp tiếng Anh và kỹ năng thuyết trình.");

        Clubs.AddRange(clubIt, clubMedia, clubEnglish);

        var eventWorkshop = Event.Create(
            "Workshop Clean Architecture với .NET",
            clubIt.Id,
            DateTime.UtcNow.AddDays(14),
            100,
            "Hướng dẫn thực hành Clean Architecture và EF Core.",
            "Hội trường A");

        var eventLimited = Event.Create(
            "Mini Hackathon 2 người",
            clubIt.Id,
            DateTime.UtcNow.AddDays(21),
            2,
            "Sự kiện giới hạn sức chứa 2 người để minh họa trạng thái đầy.",
            "Phòng Lab B201");

        Events.AddRange(eventWorkshop, eventLimited);

        var member1 = Member.Create("0024418698", "Sơn Lê Lam", "lam.0024418698@student.dthu.edu.vn");
        var member2 = Member.Create("0024418001", "Nguyễn Minh Anh", "anh.0024418001@student.dthu.edu.vn");
        var member3 = Member.Create("0024418002", "Trần Quốc Bảo", "bao.0024418002@student.dthu.edu.vn");

        Members.AddRange(member1, member2, member3);

        await SaveChangesAsync(ct);
    }
}
