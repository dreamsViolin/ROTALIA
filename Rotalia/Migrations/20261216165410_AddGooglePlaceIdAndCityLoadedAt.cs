using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rotalia.Migrations
{
    /// <inheritdoc />
    public partial class AddGooglePlaceIdAndCityLoadedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "GooglePlaceId",
                table: "Places",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PlacesLoaded",
                table: "Cities",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Places_GooglePlaceId",
                table: "Places",
                column: "GooglePlaceId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Places_GooglePlaceId",
                table: "Places");

            migrationBuilder.DropColumn(
                name: "GooglePlaceId",
                table: "Places");

            migrationBuilder.DropColumn(
                name: "PlacesLoaded",
                table: "Cities");
        }
    }
}
