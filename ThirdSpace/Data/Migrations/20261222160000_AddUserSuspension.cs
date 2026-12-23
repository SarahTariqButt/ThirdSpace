using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ThirdSpace.Data.Migrations
{
    public partial class AddUserSuspension : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The column was manually added in some existing databases before
            // this migration was applied. This conditional keeps both existing
            // databases and fresh databases compatible.
            migrationBuilder.Sql(@"
IF COL_LENGTH('AspNetUsers', 'IsSuspended') IS NULL
BEGIN
    ALTER TABLE [AspNetUsers]
    ADD [IsSuspended] bit NOT NULL
        CONSTRAINT [DF_AspNetUsers_IsSuspended] DEFAULT (0);
END");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Intentionally retain the column. It may have existed before this
            // migration was recorded in a previously initialized database.
        }
    }
}
