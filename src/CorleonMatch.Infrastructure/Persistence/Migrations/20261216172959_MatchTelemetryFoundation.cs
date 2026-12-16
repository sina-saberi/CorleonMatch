using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CorleonMatch.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MatchTelemetryFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TournamentRun_TournamentId",
                table: "TournamentRun");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_TournamentRun_TournamentId_Id",
                table: "TournamentRun",
                columns: new[] { "TournamentId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_TournamentMaps_TournamentId_Id",
                table: "TournamentMaps",
                columns: new[] { "TournamentId", "Id" });

            migrationBuilder.CreateTable(
                name: "MapMatches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TournamentId = table.Column<Guid>(type: "uuid", nullable: false),
                    TournamentMapId = table.Column<Guid>(type: "uuid", nullable: false),
                    MapName = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    SettingsJson = table.Column<string>(type: "text", nullable: false),
                    MapSha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MapMatches", x => x.Id);
                    table.UniqueConstraint("AK_MapMatches_TournamentId_Id", x => new { x.TournamentId, x.Id });
                    table.ForeignKey(
                        name: "FK_MapMatches_TournamentMaps_TournamentId_TournamentMapId",
                        columns: x => new { x.TournamentId, x.TournamentMapId },
                        principalTable: "TournamentMaps",
                        principalColumns: new[] { "TournamentId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MatchAttempts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MapMatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    TournamentId = table.Column<Guid>(type: "uuid", nullable: false),
                    TournamentRunId = table.Column<Guid>(type: "uuid", nullable: false),
                    AttemptNumber = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    StartedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    StartedTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    EndedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    EndedTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    TerminationReason = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MatchAttempts", x => x.Id);
                    table.UniqueConstraint("AK_MatchAttempts_MapMatchId_Id", x => new { x.MapMatchId, x.Id });
                    table.CheckConstraint("CK_MatchAttempts_Number", "\"AttemptNumber\" > 0");
                    table.ForeignKey(
                        name: "FK_MatchAttempts_MapMatches_TournamentId_MapMatchId",
                        columns: x => new { x.TournamentId, x.MapMatchId },
                        principalTable: "MapMatches",
                        principalColumns: new[] { "TournamentId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MatchAttempts_TournamentRun_TournamentId_TournamentRunId",
                        columns: x => new { x.TournamentId, x.TournamentRunId },
                        principalTable: "TournamentRun",
                        principalColumns: new[] { "TournamentId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MatchPlayers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MapMatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    TournamentId = table.Column<Guid>(type: "uuid", nullable: false),
                    TournamentParticipantId = table.Column<Guid>(type: "uuid", nullable: false),
                    TournamentTeamId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    SteamId64 = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MatchPlayers", x => x.Id);
                    table.UniqueConstraint("AK_MatchPlayers_MapMatchId_Id", x => new { x.MapMatchId, x.Id });
                    table.ForeignKey(
                        name: "FK_MatchPlayers_MapMatches_TournamentId_MapMatchId",
                        columns: x => new { x.TournamentId, x.MapMatchId },
                        principalTable: "MapMatches",
                        principalColumns: new[] { "TournamentId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MatchPlayers_TournamentParticipants_TournamentId_Tournament~",
                        columns: x => new { x.TournamentId, x.TournamentParticipantId },
                        principalTable: "TournamentParticipants",
                        principalColumns: new[] { "TournamentId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MatchPlayers_TournamentTeams_TournamentId_TournamentTeamId",
                        columns: x => new { x.TournamentId, x.TournamentTeamId },
                        principalTable: "TournamentTeams",
                        principalColumns: new[] { "TournamentId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MatchCaptures",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MatchAttemptId = table.Column<Guid>(type: "uuid", nullable: false),
                    MapMatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    ManifestSha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CreatedTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    Integrity = table.Column<int>(type: "integer", nullable: false),
                    BoundaryProvenanceJson = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MatchCaptures", x => x.Id);
                    table.UniqueConstraint("AK_MatchCaptures_MapMatchId_Id", x => new { x.MapMatchId, x.Id });
                    table.ForeignKey(
                        name: "FK_MatchCaptures_MatchAttempts_MapMatchId_MatchAttemptId",
                        columns: x => new { x.MapMatchId, x.MatchAttemptId },
                        principalTable: "MatchAttempts",
                        principalColumns: new[] { "MapMatchId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MatchAnalysisRevisions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MatchCaptureId = table.Column<Guid>(type: "uuid", nullable: false),
                    MapMatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    InputFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ExtractorVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SchemaVersion = table.Column<int>(type: "integer", nullable: false),
                    PolicyVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CreatedTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    AttemptCount = table.Column<int>(type: "integer", nullable: false),
                    StartedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    StartedTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    FinishedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    FinishedTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    DiagnosticsJson = table.Column<string>(type: "text", nullable: true),
                    ResultObjectKey = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MatchAnalysisRevisions", x => x.Id);
                    table.UniqueConstraint("AK_MatchAnalysisRevisions_MapMatchId_Id", x => new { x.MapMatchId, x.Id });
                    table.ForeignKey(
                        name: "FK_MatchAnalysisRevisions_MatchCaptures_MapMatchId_MatchCaptur~",
                        columns: x => new { x.MapMatchId, x.MatchCaptureId },
                        principalTable: "MatchCaptures",
                        principalColumns: new[] { "MapMatchId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MatchArtifacts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MatchCaptureId = table.Column<Guid>(type: "uuid", nullable: false),
                    Role = table.Column<int>(type: "integer", nullable: false),
                    Ordinal = table.Column<int>(type: "integer", nullable: false),
                    ObjectKey = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: false),
                    Bytes = table.Column<long>(type: "bigint", nullable: false),
                    Sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MatchArtifacts", x => x.Id);
                    table.CheckConstraint("CK_MatchArtifacts_Bytes", "\"Bytes\" > 0");
                    table.CheckConstraint("CK_MatchArtifacts_Ordinal", "\"Ordinal\" >= 0");
                    table.ForeignKey(
                        name: "FK_MatchArtifacts_MatchCaptures_MatchCaptureId",
                        column: x => x.MatchCaptureId,
                        principalTable: "MatchCaptures",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MatchPlayerResults",
                columns: table => new
                {
                    AnalysisRevisionId = table.Column<Guid>(type: "uuid", nullable: false),
                    MatchPlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                    MapMatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    EligibleRounds = table.Column<int>(type: "integer", nullable: true),
                    Kills = table.Column<int>(type: "integer", nullable: true),
                    Deaths = table.Column<int>(type: "integer", nullable: true),
                    Assists = table.Column<int>(type: "integer", nullable: true),
                    Headshots = table.Column<int>(type: "integer", nullable: true),
                    EffectiveEnemyDamage = table.Column<int>(type: "integer", nullable: true),
                    EligibleShots = table.Column<int>(type: "integer", nullable: true),
                    EnemyHitShots = table.Column<int>(type: "integer", nullable: true),
                    CoverageJson = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MatchPlayerResults", x => new { x.AnalysisRevisionId, x.MatchPlayerId });
                    table.ForeignKey(
                        name: "FK_MatchPlayerResults_MatchAnalysisRevisions_MapMatchId_Analys~",
                        columns: x => new { x.MapMatchId, x.AnalysisRevisionId },
                        principalTable: "MatchAnalysisRevisions",
                        principalColumns: new[] { "MapMatchId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MatchPlayerResults_MatchPlayers_MapMatchId_MatchPlayerId",
                        columns: x => new { x.MapMatchId, x.MatchPlayerId },
                        principalTable: "MatchPlayers",
                        principalColumns: new[] { "MapMatchId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MatchRounds",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AnalysisRevisionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    Segment = table.Column<int>(type: "integer", nullable: false),
                    StartTick = table.Column<int>(type: "integer", nullable: true),
                    EndTick = table.Column<int>(type: "integer", nullable: true),
                    Eligible = table.Column<bool>(type: "boolean", nullable: false),
                    CounterTerroristTeam = table.Column<int>(type: "integer", nullable: true),
                    Winner = table.Column<int>(type: "integer", nullable: true),
                    Reason = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    ProvenanceJson = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MatchRounds", x => x.Id);
                    table.CheckConstraint("CK_MatchRounds_Sequence", "\"Sequence\" > 0 AND \"Segment\" >= 0");
                    table.ForeignKey(
                        name: "FK_MatchRounds_MatchAnalysisRevisions_AnalysisRevisionId",
                        column: x => x.AnalysisRevisionId,
                        principalTable: "MatchAnalysisRevisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MapMatches_TournamentId_TournamentMapId",
                table: "MapMatches",
                columns: new[] { "TournamentId", "TournamentMapId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MatchAnalysisRevisions_MapMatchId_MatchCaptureId",
                table: "MatchAnalysisRevisions",
                columns: new[] { "MapMatchId", "MatchCaptureId" });

            migrationBuilder.CreateIndex(
                name: "IX_MatchAnalysisRevisions_MatchCaptureId_InputFingerprint_Extr~",
                table: "MatchAnalysisRevisions",
                columns: new[] { "MatchCaptureId", "InputFingerprint", "ExtractorVersion", "SchemaVersion", "PolicyVersion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MatchAnalysisRevisions_Status",
                table: "MatchAnalysisRevisions",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_MatchArtifacts_MatchCaptureId_Role_Ordinal",
                table: "MatchArtifacts",
                columns: new[] { "MatchCaptureId", "Role", "Ordinal" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MatchAttempts_MapMatchId_AttemptNumber",
                table: "MatchAttempts",
                columns: new[] { "MapMatchId", "AttemptNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MatchAttempts_MapMatchId_TournamentRunId_AttemptNumber",
                table: "MatchAttempts",
                columns: new[] { "MapMatchId", "TournamentRunId", "AttemptNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_MatchAttempts_TournamentId_MapMatchId",
                table: "MatchAttempts",
                columns: new[] { "TournamentId", "MapMatchId" });

            migrationBuilder.CreateIndex(
                name: "IX_MatchAttempts_TournamentId_TournamentRunId",
                table: "MatchAttempts",
                columns: new[] { "TournamentId", "TournamentRunId" });

            migrationBuilder.CreateIndex(
                name: "IX_MatchCaptures_MapMatchId_MatchAttemptId",
                table: "MatchCaptures",
                columns: new[] { "MapMatchId", "MatchAttemptId" });

            migrationBuilder.CreateIndex(
                name: "IX_MatchCaptures_MatchAttemptId_ManifestSha256",
                table: "MatchCaptures",
                columns: new[] { "MatchAttemptId", "ManifestSha256" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MatchPlayerResults_MapMatchId_AnalysisRevisionId",
                table: "MatchPlayerResults",
                columns: new[] { "MapMatchId", "AnalysisRevisionId" });

            migrationBuilder.CreateIndex(
                name: "IX_MatchPlayerResults_MapMatchId_MatchPlayerId",
                table: "MatchPlayerResults",
                columns: new[] { "MapMatchId", "MatchPlayerId" });

            migrationBuilder.CreateIndex(
                name: "IX_MatchPlayers_MapMatchId_TournamentParticipantId",
                table: "MatchPlayers",
                columns: new[] { "MapMatchId", "TournamentParticipantId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MatchPlayers_TournamentId_MapMatchId",
                table: "MatchPlayers",
                columns: new[] { "TournamentId", "MapMatchId" });

            migrationBuilder.CreateIndex(
                name: "IX_MatchPlayers_TournamentId_TournamentParticipantId",
                table: "MatchPlayers",
                columns: new[] { "TournamentId", "TournamentParticipantId" });

            migrationBuilder.CreateIndex(
                name: "IX_MatchPlayers_TournamentId_TournamentTeamId",
                table: "MatchPlayers",
                columns: new[] { "TournamentId", "TournamentTeamId" });

            migrationBuilder.CreateIndex(
                name: "IX_MatchPlayers_UserId",
                table: "MatchPlayers",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_MatchRounds_AnalysisRevisionId_Sequence",
                table: "MatchRounds",
                columns: new[] { "AnalysisRevisionId", "Sequence" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MatchArtifacts");

            migrationBuilder.DropTable(
                name: "MatchPlayerResults");

            migrationBuilder.DropTable(
                name: "MatchRounds");

            migrationBuilder.DropTable(
                name: "MatchPlayers");

            migrationBuilder.DropTable(
                name: "MatchAnalysisRevisions");

            migrationBuilder.DropTable(
                name: "MatchCaptures");

            migrationBuilder.DropTable(
                name: "MatchAttempts");

            migrationBuilder.DropTable(
                name: "MapMatches");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_TournamentRun_TournamentId_Id",
                table: "TournamentRun");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_TournamentMaps_TournamentId_Id",
                table: "TournamentMaps");

            migrationBuilder.CreateIndex(
                name: "IX_TournamentRun_TournamentId",
                table: "TournamentRun",
                column: "TournamentId");
        }
    }
}
