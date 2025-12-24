using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BedrockAG.Migrations
{
    /// <inheritdoc />
    public partial class AddContinuousMonitoring : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ConMonActivityId",
                table: "CalendarEvents",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ConMonStrategies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SiteId = table.Column<int>(type: "INTEGER", nullable: false),
                    StrategyName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Version = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    EffectiveDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ReviewDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Status = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Objective = table.Column<string>(type: "TEXT", nullable: true),
                    Scope = table.Column<string>(type: "TEXT", nullable: true),
                    Methodology = table.Column<string>(type: "TEXT", nullable: true),
                    Roles = table.Column<string>(type: "TEXT", nullable: true),
                    DefaultAssessmentFrequencyDays = table.Column<int>(type: "INTEGER", nullable: false),
                    DefaultVulnScanFrequencyDays = table.Column<int>(type: "INTEGER", nullable: false),
                    DefaultReviewFrequencyDays = table.Column<int>(type: "INTEGER", nullable: false),
                    DaysPriorToAlert = table.Column<int>(type: "INTEGER", nullable: false),
                    AutoCreateCalendarEvents = table.Column<bool>(type: "INTEGER", nullable: false),
                    ApprovedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    ApprovalDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ApprovalComments = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ModifiedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    DeletedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    DeletedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConMonStrategies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ConMonStrategies_Sites_SiteId",
                        column: x => x.SiteId,
                        principalTable: "Sites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ConMonRequirements",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ConMonStrategyId = table.Column<int>(type: "INTEGER", nullable: false),
                    ControlId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    CCINumber = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    ControlImplementationId = table.Column<int>(type: "INTEGER", nullable: true),
                    RequirementName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    RequirementDescription = table.Column<string>(type: "TEXT", nullable: true),
                    MonitoringType = table.Column<int>(type: "INTEGER", nullable: false),
                    AssessmentMethod = table.Column<int>(type: "INTEGER", nullable: false),
                    Frequency = table.Column<int>(type: "INTEGER", nullable: false),
                    FrequencyIntervalDays = table.Column<int>(type: "INTEGER", nullable: false),
                    StartDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    NextDueDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    IsContinuous = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsEventTriggered = table.Column<bool>(type: "INTEGER", nullable: false),
                    TriggerConditions = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    RequiredEvidenceTypes = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    RequiresEvidence = table.Column<bool>(type: "INTEGER", nullable: false),
                    MinimumEvidenceCount = table.Column<int>(type: "INTEGER", nullable: true),
                    AssignedTo = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    ResponsibleRole = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    AutoCreateCalendarEvent = table.Column<bool>(type: "INTEGER", nullable: false),
                    CalendarEventType = table.Column<int>(type: "INTEGER", nullable: false),
                    CalendarEventColor = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    ReminderDaysBefore = table.Column<int>(type: "INTEGER", nullable: true),
                    Priority = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    IsMandatory = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    Status = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    SuspensionReason = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    CompletionCount = table.Column<int>(type: "INTEGER", nullable: false),
                    LastCompletedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastCompletedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    OverdueCount = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ModifiedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    DeletedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    DeletedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConMonRequirements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ConMonRequirements_ConMonStrategies_ConMonStrategyId",
                        column: x => x.ConMonStrategyId,
                        principalTable: "ConMonStrategies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ConMonRequirements_ControlImplementations_ControlImplementationId",
                        column: x => x.ControlImplementationId,
                        principalTable: "ControlImplementations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "ConMonActivities",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ConMonRequirementId = table.Column<int>(type: "INTEGER", nullable: false),
                    CalendarEventId = table.Column<int>(type: "INTEGER", nullable: true),
                    ScheduledDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CompletedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Status = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    CompletedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    ReviewedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    ReviewedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Result = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Findings = table.Column<string>(type: "TEXT", nullable: true),
                    Notes = table.Column<string>(type: "TEXT", nullable: true),
                    EvidenceIds = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    EvidenceCount = table.Column<int>(type: "INTEGER", nullable: false),
                    IssuesIdentified = table.Column<bool>(type: "INTEGER", nullable: false),
                    POAMId = table.Column<int>(type: "INTEGER", nullable: true),
                    DaysOverdue = table.Column<int>(type: "INTEGER", nullable: false),
                    Duration = table.Column<TimeSpan>(type: "TEXT", nullable: true),
                    RequiresApproval = table.Column<bool>(type: "INTEGER", nullable: false),
                    ApprovedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    ApprovalDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ModifiedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    DeletedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    DeletedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConMonActivities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ConMonActivities_CalendarEvents_CalendarEventId",
                        column: x => x.CalendarEventId,
                        principalTable: "CalendarEvents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ConMonActivities_ConMonRequirements_ConMonRequirementId",
                        column: x => x.ConMonRequirementId,
                        principalTable: "ConMonRequirements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ConMonActivities_POAMs_POAMId",
                        column: x => x.POAMId,
                        principalTable: "POAMs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConMonActivities_CalendarEventId",
                table: "ConMonActivities",
                column: "CalendarEventId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ConMonActivities_CompletedDate",
                table: "ConMonActivities",
                column: "CompletedDate");

            migrationBuilder.CreateIndex(
                name: "IX_ConMonActivities_ConMonRequirementId",
                table: "ConMonActivities",
                column: "ConMonRequirementId");

            migrationBuilder.CreateIndex(
                name: "IX_ConMonActivities_ConMonRequirementId_ScheduledDate",
                table: "ConMonActivities",
                columns: new[] { "ConMonRequirementId", "ScheduledDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ConMonActivities_IsDeleted",
                table: "ConMonActivities",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_ConMonActivities_POAMId",
                table: "ConMonActivities",
                column: "POAMId");

            migrationBuilder.CreateIndex(
                name: "IX_ConMonActivities_Result",
                table: "ConMonActivities",
                column: "Result");

            migrationBuilder.CreateIndex(
                name: "IX_ConMonActivities_ScheduledDate",
                table: "ConMonActivities",
                column: "ScheduledDate");

            migrationBuilder.CreateIndex(
                name: "IX_ConMonActivities_Status",
                table: "ConMonActivities",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_ConMonActivities_Status_ScheduledDate",
                table: "ConMonActivities",
                columns: new[] { "Status", "ScheduledDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ConMonRequirements_CCINumber",
                table: "ConMonRequirements",
                column: "CCINumber");

            migrationBuilder.CreateIndex(
                name: "IX_ConMonRequirements_ConMonStrategyId",
                table: "ConMonRequirements",
                column: "ConMonStrategyId");

            migrationBuilder.CreateIndex(
                name: "IX_ConMonRequirements_ConMonStrategyId_ControlId",
                table: "ConMonRequirements",
                columns: new[] { "ConMonStrategyId", "ControlId" });

            migrationBuilder.CreateIndex(
                name: "IX_ConMonRequirements_ControlId",
                table: "ConMonRequirements",
                column: "ControlId");

            migrationBuilder.CreateIndex(
                name: "IX_ConMonRequirements_ControlImplementationId",
                table: "ConMonRequirements",
                column: "ControlImplementationId");

            migrationBuilder.CreateIndex(
                name: "IX_ConMonRequirements_Frequency",
                table: "ConMonRequirements",
                column: "Frequency");

            migrationBuilder.CreateIndex(
                name: "IX_ConMonRequirements_IsActive",
                table: "ConMonRequirements",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_ConMonRequirements_IsActive_IsDeleted_NextDueDate",
                table: "ConMonRequirements",
                columns: new[] { "IsActive", "IsDeleted", "NextDueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ConMonRequirements_IsDeleted",
                table: "ConMonRequirements",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_ConMonRequirements_MonitoringType",
                table: "ConMonRequirements",
                column: "MonitoringType");

            migrationBuilder.CreateIndex(
                name: "IX_ConMonRequirements_NextDueDate",
                table: "ConMonRequirements",
                column: "NextDueDate");

            migrationBuilder.CreateIndex(
                name: "IX_ConMonRequirements_Priority",
                table: "ConMonRequirements",
                column: "Priority");

            migrationBuilder.CreateIndex(
                name: "IX_ConMonRequirements_Status",
                table: "ConMonRequirements",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_ConMonStrategies_EffectiveDate",
                table: "ConMonStrategies",
                column: "EffectiveDate");

            migrationBuilder.CreateIndex(
                name: "IX_ConMonStrategies_IsDeleted",
                table: "ConMonStrategies",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_ConMonStrategies_ReviewDate",
                table: "ConMonStrategies",
                column: "ReviewDate");

            migrationBuilder.CreateIndex(
                name: "IX_ConMonStrategies_SiteId",
                table: "ConMonStrategies",
                column: "SiteId");

            migrationBuilder.CreateIndex(
                name: "IX_ConMonStrategies_SiteId_Status_IsDeleted",
                table: "ConMonStrategies",
                columns: new[] { "SiteId", "Status", "IsDeleted" });

            migrationBuilder.CreateIndex(
                name: "IX_ConMonStrategies_Status",
                table: "ConMonStrategies",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConMonActivities");

            migrationBuilder.DropTable(
                name: "ConMonRequirements");

            migrationBuilder.DropTable(
                name: "ConMonStrategies");

            migrationBuilder.DropColumn(
                name: "ConMonActivityId",
                table: "CalendarEvents");
        }
    }
}
