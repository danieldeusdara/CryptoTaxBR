using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CryptoTaxBR.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMonthlyTaxSummary : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MonthlyTaxSummaries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    Month = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    TotalDisposalsNationalBrl = table.Column<decimal>(type: "numeric(38,18)", precision: 38, scale: 18, nullable: false),
                    TransactionCountNational = table.Column<int>(type: "integer", nullable: false),
                    TotalFeesNationalBrl = table.Column<decimal>(type: "numeric(38,18)", precision: 38, scale: 18, nullable: false),
                    ProfitOrLossNationalBrl = table.Column<decimal>(type: "numeric(38,18)", precision: 38, scale: 18, nullable: false),
                    TaxRateNational = table.Column<decimal>(type: "numeric(38,18)", precision: 38, scale: 18, nullable: false),
                    TaxDueNationalBrl = table.Column<decimal>(type: "numeric(38,18)", precision: 38, scale: 18, nullable: false),
                    TotalDisposalsExteriorBrl = table.Column<decimal>(type: "numeric(38,18)", precision: 38, scale: 18, nullable: false),
                    TransactionCountExterior = table.Column<int>(type: "integer", nullable: false),
                    TotalFeesExteriorBrl = table.Column<decimal>(type: "numeric(38,18)", precision: 38, scale: 18, nullable: false),
                    ProfitOrLossExteriorBrl = table.Column<decimal>(type: "numeric(38,18)", precision: 38, scale: 18, nullable: false),
                    AccumulatedProfitOrLossExteriorBrl = table.Column<decimal>(type: "numeric(38,18)", precision: 38, scale: 18, nullable: false),
                    TaxDueExteriorBrl = table.Column<decimal>(type: "numeric(38,18)", precision: 38, scale: 18, nullable: false),
                    BaseIn2291ExchangeBrl = table.Column<decimal>(type: "numeric(38,18)", precision: 38, scale: 18, nullable: true),
                    BaseIn2291BlockchainBrl = table.Column<decimal>(type: "numeric(38,18)", precision: 38, scale: 18, nullable: true),
                    GcapDocumentId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    DarfDocumentId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    CalculatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeliveredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MonthlyTaxSummaries", x => x.Id);
                    table.CheckConstraint("CK_MonthlyTaxSummaries_ExteriorNonNegative", "\"TotalDisposalsExteriorBrl\" >= 0 AND \"TransactionCountExterior\" >= 0 AND \"TotalFeesExteriorBrl\" >= 0 AND \"TaxDueExteriorBrl\" >= 0");
                    table.CheckConstraint("CK_MonthlyTaxSummaries_In2291NonNegative", "(\"BaseIn2291ExchangeBrl\" IS NULL OR \"BaseIn2291ExchangeBrl\" >= 0) AND (\"BaseIn2291BlockchainBrl\" IS NULL OR \"BaseIn2291BlockchainBrl\" >= 0)");
                    table.CheckConstraint("CK_MonthlyTaxSummaries_Month", "\"Month\" >= 1 AND \"Month\" <= 12");
                    table.CheckConstraint("CK_MonthlyTaxSummaries_NationalNonNegative", "\"TotalDisposalsNationalBrl\" >= 0 AND \"TransactionCountNational\" >= 0 AND \"TotalFeesNationalBrl\" >= 0 AND \"TaxRateNational\" >= 0 AND \"TaxDueNationalBrl\" >= 0");
                    table.CheckConstraint("CK_MonthlyTaxSummaries_Year", "\"Year\" >= 2000 AND \"Year\" <= 9999");
                    table.ForeignKey(
                        name: "FK_MonthlyTaxSummaries_OwnerProfiles_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "OwnerProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MonthlyTaxSummaries_OwnerId_Year_Month",
                table: "MonthlyTaxSummaries",
                columns: new[] { "OwnerId", "Year", "Month" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MonthlyTaxSummaries");
        }
    }
}
