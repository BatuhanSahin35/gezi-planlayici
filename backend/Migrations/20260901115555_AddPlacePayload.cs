using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GeziPlanlayici.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddPlacePayload : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PayloadJson",
                table: "Places",
                type: "TEXT",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PayloadJson",
                table: "Places");
        }
    }
}
