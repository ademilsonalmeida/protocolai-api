using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Protocolai.Domain.Complaints;
using Protocolai.Domain.Users;

namespace Protocolai.Infrastructure.Persistence.Configurations;

internal sealed class ComplaintConfiguration : IEntityTypeConfiguration<Complaint>
{
    private const int EnumLength = 30;

    public void Configure(EntityTypeBuilder<Complaint> builder)
    {
        builder.ToTable("complaints");
        builder.Property(complaint => complaint.Id).ValueGeneratedNever();
        builder.Property(complaint => complaint.CompanyName).HasMaxLength(160);
        builder.Property(complaint => complaint.Subject).HasMaxLength(160);
        builder.Property(complaint => complaint.Description).HasMaxLength(8000);
        builder.Property(complaint => complaint.AnswerSummary).HasMaxLength(4000);
        builder.Property(complaint => complaint.Sector).HasConversion<string>().HasMaxLength(EnumLength);
        builder.Property(complaint => complaint.Category).HasConversion<string>().HasMaxLength(EnumLength);
        builder.Property(complaint => complaint.Status).HasConversion<string>().HasMaxLength(EnumLength);
        builder.Property<uint>("Version").HasColumnName("xmin").IsRowVersion();
        builder.HasIndex(complaint => new { complaint.OwnerId, complaint.RegisteredAt });
        builder.HasOne<User>().WithMany().HasForeignKey(complaint => complaint.OwnerId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(complaint => complaint.Contacts).WithOne().HasForeignKey(contact => contact.ComplaintId);
        builder.HasMany(complaint => complaint.Evidences).WithOne().HasForeignKey(evidence => evidence.ComplaintId);
    }
}

internal sealed class ContactConfiguration : IEntityTypeConfiguration<Contact>
{
    public void Configure(EntityTypeBuilder<Contact> builder)
    {
        builder.ToTable("contacts");
        builder.Property(contact => contact.Id).ValueGeneratedNever();
        builder.Property(contact => contact.Channel).HasConversion<string>().HasMaxLength(30);
        builder.Property(contact => contact.ProtocolNumber).HasMaxLength(60);
        builder.Property(contact => contact.AttendantName).HasMaxLength(120);
        builder.Property(contact => contact.Notes).HasMaxLength(4000);
    }
}

internal sealed class EvidenceConfiguration : IEntityTypeConfiguration<Evidence>
{
    public void Configure(EntityTypeBuilder<Evidence> builder)
    {
        builder.ToTable("evidences");
        builder.Property(evidence => evidence.Id).ValueGeneratedNever();
        builder.Property(evidence => evidence.FileName).HasMaxLength(200);
        builder.Property(evidence => evidence.ContentType).HasMaxLength(60);
        builder.Property(evidence => evidence.Sha256).HasMaxLength(64);
        builder.Property(evidence => evidence.Description).HasMaxLength(500);
    }
}