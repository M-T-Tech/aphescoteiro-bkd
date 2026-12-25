using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AphEscoteiro.Infrastructure.Persistences.Migrations
{
    /// <inheritdoc />
    public partial class Occurrences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "OccurrenceId",
                table: "access_logs",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "occurrences",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ParticipantId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActivityId = table.Column<Guid>(type: "uuid", nullable: false),
                    RegisteredById = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    OccurredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ChiefComplaint = table.Column<string>(type: "text", nullable: false),
                    InitialDescription = table.Column<string>(type: "text", nullable: false),
                    Procedures = table.Column<List<string>>(type: "text[]", nullable: false),
                    Interventions = table.Column<string>(type: "text", nullable: true),
                    ReferralType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ReferralDestination = table.Column<string>(type: "text", nullable: true),
                    ReferralNotes = table.Column<string>(type: "text", nullable: true),
                    FinalNotes = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_occurrences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_occurrences_activities_ActivityId",
                        column: x => x.ActivityId,
                        principalTable: "activities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_occurrences_participants_ParticipantId",
                        column: x => x.ParticipantId,
                        principalTable: "participants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_occurrences_users_RegisteredById",
                        column: x => x.RegisteredById,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "occurrence_vital_signs",
                columns: table => new
                {
                    OccurrenceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MeasuredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    HeartRate = table.Column<int>(type: "integer", nullable: true),
                    RespiratoryRate = table.Column<int>(type: "integer", nullable: true),
                    SystolicPressure = table.Column<int>(type: "integer", nullable: true),
                    DiastolicPressure = table.Column<int>(type: "integer", nullable: true),
                    Temperature = table.Column<double>(type: "double precision", nullable: true),
                    OxygenSaturation = table.Column<int>(type: "integer", nullable: true),
                    BloodGlucose = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_occurrence_vital_signs", x => new { x.OccurrenceId, x.Id });
                    table.ForeignKey(
                        name: "FK_occurrence_vital_signs_occurrences_OccurrenceId",
                        column: x => x.OccurrenceId,
                        principalTable: "occurrences",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_occurrences_ActivityId",
                table: "occurrences",
                column: "ActivityId");

            migrationBuilder.CreateIndex(
                name: "IX_occurrences_ParticipantId",
                table: "occurrences",
                column: "ParticipantId");

            migrationBuilder.CreateIndex(
                name: "IX_occurrences_RegisteredById_IdempotencyKey",
                table: "occurrences",
                columns: new[] { "RegisteredById", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_occurrences_RegisteredById_OccurredAt",
                table: "occurrences",
                columns: new[] { "RegisteredById", "OccurredAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "occurrence_vital_signs");

            migrationBuilder.DropTable(
                name: "occurrences");

            migrationBuilder.DropColumn(
                name: "OccurrenceId",
                table: "access_logs");
        }
    }
}
