using Aqar.API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aqar.API.Configurations;

public class PropertyConfiguration : IEntityTypeConfiguration<Property>
{
    public void Configure(EntityTypeBuilder<Property> builder)
    {
        builder.HasKey(p => p.PropertyId);

        builder.Property(p => p.Title)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(p => p.Description)
            .IsRequired();

        builder.Property(p => p.City)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(p => p.Neighborhood)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(p => p.MonthlyPrice)
            .HasPrecision(12, 2)
            .IsRequired();

        builder.Property(p => p.Bedrooms)
            .IsRequired();

        builder.Property(p => p.AreaSqm)
            .IsRequired();

        builder.Property(p => p.ImgUrl)
            .IsRequired();

        builder.Property(p => p.GalleryImages)
            .IsRequired();

        builder.Property(p => p.TourPanoramaUrl);

        builder.Property(p => p.TourPanoramaAlt)
            .HasMaxLength(200);

        builder.Property(p => p.PropertyStatus)
            .HasConversion<string>()
            .IsRequired();

        builder.Property(p => p.CreatedAt)
            .IsRequired();

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "CK_Properties_MonthlyPrice",
                "\"MonthlyPrice\" >= 0"
            );

            table.HasCheckConstraint(
                "CK_Properties_Bedrooms",
                "\"Bedrooms\" >= 0"
            );

            table.HasCheckConstraint(
                "CK_Properties_AreaSqm",
                "\"AreaSqm\" > 0"
            );
        });
    }
}