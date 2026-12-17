using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rotalia.Migrations
{
    /// <inheritdoc />
    public partial class AddTravelDurations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TravelDurations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CityId = table.Column<int>(type: "INTEGER", nullable: false),
                    FromPlaceId = table.Column<int>(type: "INTEGER", nullable: false),
                    ToPlaceId = table.Column<int>(type: "INTEGER", nullable: false),
                    TravelTime = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TravelDurations", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TravelDurations_CityId_FromPlaceId_ToPlaceId",
                table: "TravelDurations",
                columns: new[] { "CityId", "FromPlaceId", "ToPlaceId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TravelDurations");
        }
    }
}
