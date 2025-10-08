using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sirloin.Migrations
{
    /// <inheritdoc />
    public partial class AddDisabledFieldOnArrangement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SirloinArrangements_SirloinUserId_Brand_StoreId",
                table: "SirloinArrangements");

            migrationBuilder.AddColumn<bool>(
                name: "Disabled",
                table: "SirloinArrangements",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_SirloinArrangements_Disabled",
                table: "SirloinArrangements",
                column: "Disabled");

            migrationBuilder.CreateIndex(
                name: "IX_SirloinArrangements_SirloinUserId",
                table: "SirloinArrangements",
                column: "SirloinUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SirloinArrangements_SirloinUserId_StoreId",
                table: "SirloinArrangements",
                columns: new[] { "SirloinUserId", "StoreId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SirloinArrangements_Disabled",
                table: "SirloinArrangements");

            migrationBuilder.DropIndex(
                name: "IX_SirloinArrangements_SirloinUserId",
                table: "SirloinArrangements");

            migrationBuilder.DropIndex(
                name: "IX_SirloinArrangements_SirloinUserId_StoreId",
                table: "SirloinArrangements");

            migrationBuilder.DropColumn(
                name: "Disabled",
                table: "SirloinArrangements");

            migrationBuilder.CreateIndex(
                name: "IX_SirloinArrangements_SirloinUserId_Brand_StoreId",
                table: "SirloinArrangements",
                columns: new[] { "SirloinUserId", "Brand", "StoreId" });
        }
    }
}
