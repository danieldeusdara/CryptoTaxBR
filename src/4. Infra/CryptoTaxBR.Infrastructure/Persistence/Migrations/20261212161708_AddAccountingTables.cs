using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CryptoTaxBR.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountingTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AccountingCalculationRuns",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    PolicyVersion = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    PeriodStart = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    PeriodEnd = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CalculatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    DisposalCount = table.Column<int>(type: "integer", nullable: false),
                    TotalRealizedResultBrl = table.Column<decimal>(type: "numeric(38,8)", precision: 38, scale: 8, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountingCalculationRuns", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AccountingCalculationRuns_OwnerProfiles_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "OwnerProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AcquisitionLots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssetId = table.Column<Guid>(type: "uuid", nullable: false),
                    CalculationRunId = table.Column<Guid>(type: "uuid", nullable: false),
                    OriginTransactionId = table.Column<Guid>(type: "uuid", nullable: false),
                    AcquiredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    QuantityAcquired = table.Column<decimal>(type: "numeric(38,18)", precision: 38, scale: 18, nullable: false),
                    QuantityRemaining = table.Column<decimal>(type: "numeric(38,18)", precision: 38, scale: 18, nullable: false),
                    CostBasisBrl = table.Column<decimal>(type: "numeric(38,8)", precision: 38, scale: 8, nullable: true),
                    CostBasisStatus = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    AcquisitionClassification = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    AccountingPolicyVersion = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AcquisitionLots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AcquisitionLots_AccountingCalculationRuns_CalculationRunId",
                        column: x => x.CalculationRunId,
                        principalTable: "AccountingCalculationRuns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AcquisitionLots_Assets_AssetId",
                        column: x => x.AssetId,
                        principalTable: "Assets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AcquisitionLots_OwnerProfiles_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "OwnerProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AcquisitionLots_Transactions_OriginTransactionId",
                        column: x => x.OriginTransactionId,
                        principalTable: "Transactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Disposals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    CalculationRunId = table.Column<Guid>(type: "uuid", nullable: false),
                    TransactionId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssetId = table.Column<Guid>(type: "uuid", nullable: false),
                    QuantityDisposed = table.Column<decimal>(type: "numeric(38,18)", precision: 38, scale: 18, nullable: false),
                    ProceedsBrl = table.Column<decimal>(type: "numeric(38,8)", precision: 38, scale: 8, nullable: true),
                    ProceedsStatus = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    DisposalDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    AccountingPolicyVersion = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    CalculationStatus = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Disposals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Disposals_AccountingCalculationRuns_CalculationRunId",
                        column: x => x.CalculationRunId,
                        principalTable: "AccountingCalculationRuns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Disposals_Assets_AssetId",
                        column: x => x.AssetId,
                        principalTable: "Assets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Disposals_OwnerProfiles_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "OwnerProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Disposals_Transactions_TransactionId",
                        column: x => x.TransactionId,
                        principalTable: "Transactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LotAllocations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DisposalId = table.Column<Guid>(type: "uuid", nullable: false),
                    AcquisitionLotId = table.Column<Guid>(type: "uuid", nullable: false),
                    QuantityAllocated = table.Column<decimal>(type: "numeric(38,18)", precision: 38, scale: 18, nullable: false),
                    CostAllocatedBrl = table.Column<decimal>(type: "numeric(38,8)", precision: 38, scale: 8, nullable: false),
                    AllocationMethod = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LotAllocations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LotAllocations_AcquisitionLots_AcquisitionLotId",
                        column: x => x.AcquisitionLotId,
                        principalTable: "AcquisitionLots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LotAllocations_Disposals_DisposalId",
                        column: x => x.DisposalId,
                        principalTable: "Disposals",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RealizedGainLosses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    CalculationRunId = table.Column<Guid>(type: "uuid", nullable: false),
                    TransactionId = table.Column<Guid>(type: "uuid", nullable: false),
                    DisposalId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssetId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(38,18)", precision: 38, scale: 18, nullable: false),
                    CostAllocatedBrl = table.Column<decimal>(type: "numeric(38,8)", precision: 38, scale: 8, nullable: false),
                    ProceedsBrl = table.Column<decimal>(type: "numeric(38,8)", precision: 38, scale: 8, nullable: true),
                    RealizedResultBrl = table.Column<decimal>(type: "numeric(38,8)", precision: 38, scale: 8, nullable: false),
                    AccountingPolicyVersion = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    EffectiveAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RealizedGainLosses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RealizedGainLosses_AccountingCalculationRuns_CalculationRun~",
                        column: x => x.CalculationRunId,
                        principalTable: "AccountingCalculationRuns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RealizedGainLosses_Assets_AssetId",
                        column: x => x.AssetId,
                        principalTable: "Assets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RealizedGainLosses_Disposals_DisposalId",
                        column: x => x.DisposalId,
                        principalTable: "Disposals",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RealizedGainLosses_OwnerProfiles_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "OwnerProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RealizedGainLosses_Transactions_TransactionId",
                        column: x => x.TransactionId,
                        principalTable: "Transactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingCalculationRuns_OwnerId",
                table: "AccountingCalculationRuns",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountingCalculationRuns_OwnerId_CalculatedAt",
                table: "AccountingCalculationRuns",
                columns: new[] { "OwnerId", "CalculatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AcquisitionLots_AssetId",
                table: "AcquisitionLots",
                column: "AssetId");

            migrationBuilder.CreateIndex(
                name: "IX_AcquisitionLots_CalculationRunId",
                table: "AcquisitionLots",
                column: "CalculationRunId");

            migrationBuilder.CreateIndex(
                name: "IX_AcquisitionLots_CalculationRunId_AssetId",
                table: "AcquisitionLots",
                columns: new[] { "CalculationRunId", "AssetId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AcquisitionLots_OriginTransactionId",
                table: "AcquisitionLots",
                column: "OriginTransactionId");

            migrationBuilder.CreateIndex(
                name: "IX_AcquisitionLots_OwnerId",
                table: "AcquisitionLots",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_Disposals_AssetId",
                table: "Disposals",
                column: "AssetId");

            migrationBuilder.CreateIndex(
                name: "IX_Disposals_CalculationRunId",
                table: "Disposals",
                column: "CalculationRunId");

            migrationBuilder.CreateIndex(
                name: "IX_Disposals_OwnerId",
                table: "Disposals",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_Disposals_TransactionId",
                table: "Disposals",
                column: "TransactionId");

            migrationBuilder.CreateIndex(
                name: "IX_LotAllocations_AcquisitionLotId",
                table: "LotAllocations",
                column: "AcquisitionLotId");

            migrationBuilder.CreateIndex(
                name: "IX_LotAllocations_DisposalId",
                table: "LotAllocations",
                column: "DisposalId");

            migrationBuilder.CreateIndex(
                name: "IX_RealizedGainLosses_AssetId",
                table: "RealizedGainLosses",
                column: "AssetId");

            migrationBuilder.CreateIndex(
                name: "IX_RealizedGainLosses_CalculationRunId",
                table: "RealizedGainLosses",
                column: "CalculationRunId");

            migrationBuilder.CreateIndex(
                name: "IX_RealizedGainLosses_DisposalId",
                table: "RealizedGainLosses",
                column: "DisposalId");

            migrationBuilder.CreateIndex(
                name: "IX_RealizedGainLosses_OwnerId",
                table: "RealizedGainLosses",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_RealizedGainLosses_TransactionId",
                table: "RealizedGainLosses",
                column: "TransactionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LotAllocations");

            migrationBuilder.DropTable(
                name: "RealizedGainLosses");

            migrationBuilder.DropTable(
                name: "AcquisitionLots");

            migrationBuilder.DropTable(
                name: "Disposals");

            migrationBuilder.DropTable(
                name: "AccountingCalculationRuns");
        }
    }
}
