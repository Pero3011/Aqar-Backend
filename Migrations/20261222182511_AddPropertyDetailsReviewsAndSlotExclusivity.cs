using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aqar.API.Migrations
{
    /// <inheritdoc />
    public partial class AddPropertyDetailsReviewsAndSlotExclusivity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Reviews_ClientId",
                table: "Reviews");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_PropertyId",
                table: "Appointments");

            migrationBuilder.AddColumn<List<string>>(
                name: "GalleryImages",
                table: "Properties",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'::text[]");

            migrationBuilder.AddColumn<string>(
                name: "TourPanoramaAlt",
                table: "Properties",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TourPanoramaUrl",
                table: "Properties",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_ClientId_PropertyId",
                table: "Reviews",
                columns: new[] { "ClientId", "PropertyId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_PropertyId_PreferredDate_TimeSlot",
                table: "Appointments",
                columns: new[] { "PropertyId", "PreferredDate", "TimeSlot" },
                unique: true,
                filter: "\"AppointmentStatus\" IN ('Pending', 'Confirmed') AND \"TimeSlot\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Reviews_ClientId_PropertyId",
                table: "Reviews");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_PropertyId_PreferredDate_TimeSlot",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "GalleryImages",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "TourPanoramaAlt",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "TourPanoramaUrl",
                table: "Properties");

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_ClientId",
                table: "Reviews",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_PropertyId",
                table: "Appointments",
                column: "PropertyId");
        }
    }
}
