using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sirloin.Migrations
{
    /// <inheritdoc />
    public partial class AddArrangements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SirloinArrangements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    SirloinUserId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    StaffAccount = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    StaffName = table.Column<string>(type: "varchar(10)", maxLength: 10, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    StoreId = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    StoreName = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Brand = table.Column<string>(type: "varchar(15)", maxLength: 15, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    CreationTime = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    LastModificationTime = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    ExtraProperties = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ConcurrencyStamp = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SirloinArrangements", x => x.Id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "SirloinArrangementBaseItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    ArrangementId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    Name = table.Column<string>(type: "varchar(10)", maxLength: 10, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    From = table.Column<string>(type: "varchar(5)", maxLength: 5, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    To = table.Column<string>(type: "varchar(5)", maxLength: 5, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    IsShared = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    ExternalId = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SirloinArrangementBaseItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SirloinArrangementBaseItems_SirloinArrangements_ArrangementId",
                        column: x => x.ArrangementId,
                        principalTable: "SirloinArrangements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "SirloinArrangementOffItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    Name = table.Column<string>(type: "varchar(10)", maxLength: 10, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ArrangementId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SirloinArrangementOffItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SirloinArrangementOffItems_SirloinArrangements_ArrangementId",
                        column: x => x.ArrangementId,
                        principalTable: "SirloinArrangements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "SirloinArrangementMapItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    ArrangementId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    Name = table.Column<string>(type: "varchar(10)", maxLength: 10, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    BaseItemId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    PreOt = table.Column<float>(type: "float", nullable: true),
                    PostOt = table.Column<float>(type: "float", nullable: true),
                    SupportAutoAdd = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    IsAutoAddByPost = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SirloinArrangementMapItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SirloinArrangementMapItems_SirloinArrangementBaseItems_BaseI~",
                        column: x => x.BaseItemId,
                        principalTable: "SirloinArrangementBaseItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SirloinArrangementMapItems_SirloinArrangements_ArrangementId",
                        column: x => x.ArrangementId,
                        principalTable: "SirloinArrangements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_SirloinArrangementBaseItems_ArrangementId",
                table: "SirloinArrangementBaseItems",
                column: "ArrangementId");

            migrationBuilder.CreateIndex(
                name: "IX_SirloinArrangementMapItems_ArrangementId_Name",
                table: "SirloinArrangementMapItems",
                columns: new[] { "ArrangementId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SirloinArrangementMapItems_BaseItemId",
                table: "SirloinArrangementMapItems",
                column: "BaseItemId");

            migrationBuilder.CreateIndex(
                name: "IX_SirloinArrangementOffItems_ArrangementId_Name",
                table: "SirloinArrangementOffItems",
                columns: new[] { "ArrangementId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SirloinArrangements_CreationTime",
                table: "SirloinArrangements",
                column: "CreationTime",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "IX_SirloinArrangements_SirloinUserId_Brand_StoreId",
                table: "SirloinArrangements",
                columns: new[] { "SirloinUserId", "Brand", "StoreId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SirloinArrangementMapItems");

            migrationBuilder.DropTable(
                name: "SirloinArrangementOffItems");

            migrationBuilder.DropTable(
                name: "SirloinArrangementBaseItems");

            migrationBuilder.DropTable(
                name: "SirloinArrangements");
        }
    }
}
