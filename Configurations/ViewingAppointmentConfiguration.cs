using Aqar.API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aqar.API.Configurations;

public class ViewingAppointmentConfiguration
    : IEntityTypeConfiguration<ViewingAppointment>
{
    public void Configure(EntityTypeBuilder<ViewingAppointment> builder)
    {
        builder.HasKey(a => a.AppointmentId);

        builder.Property(a => a.PreferredDate)
            .IsRequired();

        builder.Property(a => a.TimeSlot)
            .HasMaxLength(50);

        builder.Property(a => a.Notes)
            .HasMaxLength(500);

        builder.Property(a => a.AppointmentStatus)
            .HasConversion<string>()
            .IsRequired();

        builder.Property(a => a.CreatedAt)
            .IsRequired();

        builder.HasOne(a => a.Client)
            .WithMany(u => u.ViewingAppointments)
            .HasForeignKey(a => a.ClientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Property)
            .WithMany(p => p.Appointments)
            .HasForeignKey(a => a.PropertyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => new { a.PropertyId, a.PreferredDate, a.TimeSlot })
            .IsUnique()
            .HasFilter("\"AppointmentStatus\" IN ('Pending', 'Confirmed') AND \"TimeSlot\" IS NOT NULL");
    }
}