using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Isdlc.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveProcessFlow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Faz 8 · B8 (docs/work-items.md → 10): the flow goes. Before its tables do, each record gets its kind and its
            // new status from the flow it was on. There is no real data, but local and test databases keep their samples.
            migrationBuilder.AddColumn<string>(
                name: "Kind",
                table: "Projects",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "Request");

            // A process improvement proposal was a record on an improvement flow; every other record is a request.
            migrationBuilder.Sql("""
                UPDATE p SET p.[Kind] = 'Improvement'
                FROM [Projects] p
                JOIN [ProcessFlows] f ON f.[Id] = p.[ProcessFlowId]
                WHERE f.[Kind] = 'Improvement';
                """);

            // An active request still before its flow's project stage was on the Talepler list: it is under review now.
            // Active records past that stage, and active proposals, stay Active (Devam Ediyor).
            migrationBuilder.Sql("""
                UPDATE p SET p.[Status] = 'UnderReview'
                FROM [Projects] p
                JOIN [ProcessFlows] f ON f.[Id] = p.[ProcessFlowId]
                JOIN [ProcessSteps] s ON s.[Id] = p.[CurrentStepId]
                JOIN [ProcessStages] st ON st.[Id] = s.[ProcessStageId]
                WHERE p.[Status] = 'Active' AND f.[Kind] = 'Request'
                  AND (f.[ProjectStageOrder] IS NULL OR st.[Order] < f.[ProjectStageOrder]);
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_Projects_ProcessFlows_ProcessFlowId",
                table: "Projects");

            migrationBuilder.DropForeignKey(
                name: "FK_Projects_ProcessSteps_CurrentStepId",
                table: "Projects");

            migrationBuilder.DropForeignKey(
                name: "FK_RequestDecisions_StepRecords_StepRecordId",
                table: "RequestDecisions");

            migrationBuilder.DropTable(
                name: "ProcessStepJumps");

            migrationBuilder.DropTable(
                name: "ProjectDocuments");

            migrationBuilder.DropTable(
                name: "StepRecords");

            migrationBuilder.DropTable(
                name: "DocumentTypes");

            migrationBuilder.DropTable(
                name: "ProcessSteps");

            migrationBuilder.DropTable(
                name: "ProcessStages");

            migrationBuilder.DropTable(
                name: "ProcessFlows");

            migrationBuilder.DropIndex(
                name: "IX_RequestDecisions_StepRecordId",
                table: "RequestDecisions");

            migrationBuilder.DropIndex(
                name: "IX_Projects_CurrentStepId",
                table: "Projects");

            migrationBuilder.DropIndex(
                name: "IX_Projects_ProcessFlowId",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "StepRecordId",
                table: "RequestDecisions");

            migrationBuilder.DropColumn(
                name: "CurrentStepId",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "ProcessFlowId",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "RequiresOffer",
                table: "Projects");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Kind",
                table: "Projects");

            migrationBuilder.AddColumn<int>(
                name: "StepRecordId",
                table: "RequestDecisions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CurrentStepId",
                table: "Projects",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProcessFlowId",
                table: "Projects",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "RequiresOffer",
                table: "Projects",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "ProcessFlows",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsCustomized = table.Column<bool>(type: "bit", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false),
                    ProjectStageOrder = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    TemplateCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    UsedFor = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProcessFlows", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProcessFlows_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProcessStages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProcessFlowId = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false),
                    ShortTitle = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProcessStages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProcessStages_ProcessFlows_ProcessFlowId",
                        column: x => x.ProcessFlowId,
                        principalTable: "ProcessFlows",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProcessStages_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DocumentTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProcessStageId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IsCustomized = table.Column<bool>(type: "bit", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false),
                    TemplateCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    TenantId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentTypes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DocumentTypes_ProcessStages_ProcessStageId",
                        column: x => x.ProcessStageId,
                        principalTable: "ProcessStages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DocumentTypes_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProcessSteps",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProcessFlowId = table.Column<int>(type: "int", nullable: false),
                    ProcessStageId = table.Column<int>(type: "int", nullable: false),
                    ApproverPermission = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Code = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Conditions = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDecision = table.Column<bool>(type: "bit", nullable: false),
                    NoBranchText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    NoOutcome = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Order = table.Column<int>(type: "int", nullable: false),
                    Prerequisites = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    ResponsiblePermission = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProcessSteps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProcessSteps_ProcessFlows_ProcessFlowId",
                        column: x => x.ProcessFlowId,
                        principalTable: "ProcessFlows",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProcessSteps_ProcessStages_ProcessStageId",
                        column: x => x.ProcessStageId,
                        principalTable: "ProcessStages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProcessSteps_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProjectDocuments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DocumentTypeId = table.Column<int>(type: "int", nullable: false),
                    ProjectId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedById = table.Column<int>(type: "int", nullable: false),
                    Link = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedById = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectDocuments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectDocuments_DocumentTypes_DocumentTypeId",
                        column: x => x.DocumentTypeId,
                        principalTable: "DocumentTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectDocuments_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectDocuments_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectDocuments_Users_CreatedById",
                        column: x => x.CreatedById,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectDocuments_Users_UpdatedById",
                        column: x => x.UpdatedById,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProcessStepJumps",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProcessStepId = table.Column<int>(type: "int", nullable: false),
                    TargetStepId = table.Column<int>(type: "int", nullable: false),
                    Label = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProcessStepJumps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProcessStepJumps_ProcessSteps_ProcessStepId",
                        column: x => x.ProcessStepId,
                        principalTable: "ProcessSteps",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProcessStepJumps_ProcessSteps_TargetStepId",
                        column: x => x.TargetStepId,
                        principalTable: "ProcessSteps",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProcessStepJumps_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StepRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    JumpedToStepId = table.Column<int>(type: "int", nullable: true),
                    PerformedById = table.Column<int>(type: "int", nullable: false),
                    ProcessStepId = table.Column<int>(type: "int", nullable: false),
                    ProjectId = table.Column<int>(type: "int", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedById = table.Column<int>(type: "int", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    PerformedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedById = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StepRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StepRecords_ProcessSteps_JumpedToStepId",
                        column: x => x.JumpedToStepId,
                        principalTable: "ProcessSteps",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StepRecords_ProcessSteps_ProcessStepId",
                        column: x => x.ProcessStepId,
                        principalTable: "ProcessSteps",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StepRecords_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StepRecords_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StepRecords_Users_CreatedById",
                        column: x => x.CreatedById,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StepRecords_Users_PerformedById",
                        column: x => x.PerformedById,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StepRecords_Users_UpdatedById",
                        column: x => x.UpdatedById,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RequestDecisions_StepRecordId",
                table: "RequestDecisions",
                column: "StepRecordId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Projects_CurrentStepId",
                table: "Projects",
                column: "CurrentStepId");

            migrationBuilder.CreateIndex(
                name: "IX_Projects_ProcessFlowId",
                table: "Projects",
                column: "ProcessFlowId");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentTypes_ProcessStageId",
                table: "DocumentTypes",
                column: "ProcessStageId");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentTypes_TenantId_Code",
                table: "DocumentTypes",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProcessFlows_TenantId_Code",
                table: "ProcessFlows",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProcessFlows_TenantId_UsedFor",
                table: "ProcessFlows",
                columns: new[] { "TenantId", "UsedFor" },
                unique: true,
                filter: "[UsedFor] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ProcessStages_ProcessFlowId_Order",
                table: "ProcessStages",
                columns: new[] { "ProcessFlowId", "Order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProcessStages_TenantId",
                table: "ProcessStages",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ProcessStepJumps_ProcessStepId_TargetStepId",
                table: "ProcessStepJumps",
                columns: new[] { "ProcessStepId", "TargetStepId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProcessStepJumps_TargetStepId",
                table: "ProcessStepJumps",
                column: "TargetStepId");

            migrationBuilder.CreateIndex(
                name: "IX_ProcessStepJumps_TenantId",
                table: "ProcessStepJumps",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ProcessSteps_ProcessFlowId_Code",
                table: "ProcessSteps",
                columns: new[] { "ProcessFlowId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProcessSteps_ProcessFlowId_Order",
                table: "ProcessSteps",
                columns: new[] { "ProcessFlowId", "Order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProcessSteps_ProcessStageId",
                table: "ProcessSteps",
                column: "ProcessStageId");

            migrationBuilder.CreateIndex(
                name: "IX_ProcessSteps_TenantId",
                table: "ProcessSteps",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectDocuments_CreatedById",
                table: "ProjectDocuments",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectDocuments_DocumentTypeId",
                table: "ProjectDocuments",
                column: "DocumentTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectDocuments_ProjectId_DocumentTypeId",
                table: "ProjectDocuments",
                columns: new[] { "ProjectId", "DocumentTypeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjectDocuments_TenantId",
                table: "ProjectDocuments",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectDocuments_UpdatedById",
                table: "ProjectDocuments",
                column: "UpdatedById");

            migrationBuilder.CreateIndex(
                name: "IX_StepRecords_CreatedById",
                table: "StepRecords",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_StepRecords_JumpedToStepId",
                table: "StepRecords",
                column: "JumpedToStepId");

            migrationBuilder.CreateIndex(
                name: "IX_StepRecords_PerformedById",
                table: "StepRecords",
                column: "PerformedById");

            migrationBuilder.CreateIndex(
                name: "IX_StepRecords_ProcessStepId",
                table: "StepRecords",
                column: "ProcessStepId");

            migrationBuilder.CreateIndex(
                name: "IX_StepRecords_ProjectId_PerformedAt",
                table: "StepRecords",
                columns: new[] { "ProjectId", "PerformedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_StepRecords_TenantId",
                table: "StepRecords",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_StepRecords_UpdatedById",
                table: "StepRecords",
                column: "UpdatedById");

            migrationBuilder.AddForeignKey(
                name: "FK_Projects_ProcessFlows_ProcessFlowId",
                table: "Projects",
                column: "ProcessFlowId",
                principalTable: "ProcessFlows",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Projects_ProcessSteps_CurrentStepId",
                table: "Projects",
                column: "CurrentStepId",
                principalTable: "ProcessSteps",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RequestDecisions_StepRecords_StepRecordId",
                table: "RequestDecisions",
                column: "StepRecordId",
                principalTable: "StepRecords",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
