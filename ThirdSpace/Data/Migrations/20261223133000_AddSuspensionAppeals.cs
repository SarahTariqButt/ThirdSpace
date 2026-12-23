using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ThirdSpace.Data.Migrations
{
    public partial class AddSuspensionAppeals : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(name: "SuspensionReason", table: "AspNetUsers", type: "nvarchar(max)", nullable: true);
            migrationBuilder.AddColumn<DateTime>(name: "SuspendedAt", table: "AspNetUsers", type: "datetime2", nullable: true);

            migrationBuilder.CreateTable(
                name: "AccountAppeals",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AdminResponse = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewedByUserId = table.Column<string>(type: "nvarchar(450)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountAppeals", x => x.Id);
                    table.ForeignKey(name: "FK_AccountAppeals_AspNetUsers_ReviewedByUserId", column: x => x.ReviewedByUserId, principalTable: "AspNetUsers", principalColumn: "Id");
                    table.ForeignKey(name: "FK_AccountAppeals_AspNetUsers_UserId", column: x => x.UserId, principalTable: "AspNetUsers", principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(name: "IX_AccountAppeals_ReviewedByUserId", table: "AccountAppeals", column: "ReviewedByUserId");
            migrationBuilder.CreateIndex(name: "IX_AccountAppeals_UserId_Pending", table: "AccountAppeals", column: "UserId", unique: true, filter: "[Status] = N'Pending'");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "AccountAppeals");
            migrationBuilder.DropColumn(name: "SuspensionReason", table: "AspNetUsers");
            migrationBuilder.DropColumn(name: "SuspendedAt", table: "AspNetUsers");
        }
    }
}
