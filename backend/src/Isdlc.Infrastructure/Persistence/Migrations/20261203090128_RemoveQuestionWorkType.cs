using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Isdlc.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveQuestionWorkType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Questions_QuestionSetId_WorkType_Subcategory_Order",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "WorkType",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "WorkType",
                table: "Questionnaires");

            migrationBuilder.CreateIndex(
                name: "IX_Questions_QuestionSetId_Subcategory_Order",
                table: "Questions",
                columns: new[] { "QuestionSetId", "Subcategory", "Order" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Questions_QuestionSetId_Subcategory_Order",
                table: "Questions");

            migrationBuilder.AddColumn<string>(
                name: "WorkType",
                table: "Questions",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "new-software-project"); // the only work type questions and forms had

            migrationBuilder.AddColumn<string>(
                name: "WorkType",
                table: "Questionnaires",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "new-software-project"); // the only work type questions and forms had

            migrationBuilder.CreateIndex(
                name: "IX_Questions_QuestionSetId_WorkType_Subcategory_Order",
                table: "Questions",
                columns: new[] { "QuestionSetId", "WorkType", "Subcategory", "Order" });
        }
    }
}
