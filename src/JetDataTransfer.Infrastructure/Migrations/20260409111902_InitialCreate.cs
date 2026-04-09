using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JetDataTransfer.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConnectionProfiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    DatabaseType = table.Column<int>(type: "INTEGER", nullable: false),
                    EncryptedConnectionString = table.Column<string>(type: "TEXT", nullable: false),
                    Host = table.Column<string>(type: "TEXT", nullable: false),
                    Port = table.Column<int>(type: "INTEGER", nullable: false),
                    DatabaseName = table.Column<string>(type: "TEXT", nullable: false),
                    Username = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastTestedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastTestSucceeded = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConnectionProfiles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TransferJobs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: true),
                    SourceConnectionId = table.Column<Guid>(type: "TEXT", nullable: false),
                    TargetConnectionId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ConflictStrategy = table.Column<int>(type: "INTEGER", nullable: false),
                    BatchSize = table.Column<int>(type: "INTEGER", nullable: false),
                    CronExpression = table.Column<string>(type: "TEXT", nullable: true),
                    IsScheduled = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastRunAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransferJobs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TransferJobs_ConnectionProfiles_SourceConnectionId",
                        column: x => x.SourceConnectionId,
                        principalTable: "ConnectionProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransferJobs_ConnectionProfiles_TargetConnectionId",
                        column: x => x.TargetConnectionId,
                        principalTable: "ConnectionProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TableMappings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    TransferJobId = table.Column<Guid>(type: "TEXT", nullable: false),
                    SourceSchema = table.Column<string>(type: "TEXT", nullable: false),
                    SourceTable = table.Column<string>(type: "TEXT", nullable: false),
                    TargetSchema = table.Column<string>(type: "TEXT", nullable: false),
                    TargetTable = table.Column<string>(type: "TEXT", nullable: false),
                    WhereFilter = table.Column<string>(type: "TEXT", nullable: true),
                    Order = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TableMappings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TableMappings_TransferJobs_TransferJobId",
                        column: x => x.TransferJobId,
                        principalTable: "TransferJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TransferHistories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    TransferJobId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    TotalRowsRead = table.Column<long>(type: "INTEGER", nullable: false),
                    TotalRowsWritten = table.Column<long>(type: "INTEGER", nullable: false),
                    TotalBytesTransferred = table.Column<long>(type: "INTEGER", nullable: false),
                    AverageRowsPerSecond = table.Column<double>(type: "REAL", nullable: true),
                    ErrorMessage = table.Column<string>(type: "TEXT", nullable: true),
                    LogPath = table.Column<string>(type: "TEXT", nullable: true),
                    TableSummaryJson = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransferHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TransferHistories_TransferJobs_TransferJobId",
                        column: x => x.TransferJobId,
                        principalTable: "TransferJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ColumnMappings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    TableMappingId = table.Column<Guid>(type: "TEXT", nullable: false),
                    SourceColumn = table.Column<string>(type: "TEXT", nullable: false),
                    TargetColumn = table.Column<string>(type: "TEXT", nullable: false),
                    TargetTypeOverride = table.Column<string>(type: "TEXT", nullable: true),
                    IsEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    Order = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ColumnMappings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ColumnMappings_TableMappings_TableMappingId",
                        column: x => x.TableMappingId,
                        principalTable: "TableMappings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ColumnMappings_TableMappingId",
                table: "ColumnMappings",
                column: "TableMappingId");

            migrationBuilder.CreateIndex(
                name: "IX_TableMappings_TransferJobId",
                table: "TableMappings",
                column: "TransferJobId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferHistories_TransferJobId",
                table: "TransferHistories",
                column: "TransferJobId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferJobs_SourceConnectionId",
                table: "TransferJobs",
                column: "SourceConnectionId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferJobs_TargetConnectionId",
                table: "TransferJobs",
                column: "TargetConnectionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ColumnMappings");

            migrationBuilder.DropTable(
                name: "TransferHistories");

            migrationBuilder.DropTable(
                name: "TableMappings");

            migrationBuilder.DropTable(
                name: "TransferJobs");

            migrationBuilder.DropTable(
                name: "ConnectionProfiles");
        }
    }
}
