using Aqar.API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aqar.API.Configurations;

public class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        builder.HasKey(r => r.ReviewId);

        builder.Property(r => r.Rating)
            .IsRequired();

        builder.ToTable(table =>
            table.HasCheckConstraint(
                "CK_Reviews_Rating",
                "\"Rating\" >= 1 AND \"Rating\" <= 5"
            )
        );

        builder.Property(r => r.Comment);

        builder.Property(r => r.CreatedAt)
            .IsRequired();

        builder.HasOne(r => r.Client)
            .WithMany(u => u.Reviews)
            .HasForeignKey(r => r.ClientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Property)
            .WithMany(p => p.Reviews)
            .HasForeignKey(r => r.PropertyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => new { r.ClientId, r.PropertyId })
            .IsUnique();
    }
}