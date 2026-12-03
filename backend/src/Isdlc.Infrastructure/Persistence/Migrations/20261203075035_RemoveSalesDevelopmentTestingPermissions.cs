using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Isdlc.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveSalesDevelopmentTestingPermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Faz 8 · B9: six permissions become three. Sales, Development and Testing were only for the flow's steps, which
            // are gone (B8); that work is now done in work items, which every user can (docs/work-items.md → Kim ne yapabilir).
            // The users stay; only these permission rows go, in every company.
            migrationBuilder.Sql(
                "DELETE FROM [UserPermissions] WHERE [Permission] IN (N'Sales', N'Development', N'Testing');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The removed permissions are not given back: nothing uses them any more, and who had them is not kept.
        }
    }
}
