using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations
{
    /// <inheritdoc />
    public partial class ProjectManagementFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Project",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AssignedToUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ProjectNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CustomerName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CustomerVatNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ContractNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PurchaseOrderNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AgreementId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ContractDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeliveryDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ContractValue = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    CostCenterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Project", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Project_Agreement_AgreementId",
                        column: x => x.AgreementId,
                        principalTable: "Agreement",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Project_CostCenter_CostCenterId",
                        column: x => x.CostCenterId,
                        principalTable: "CostCenter",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Project_Customer_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customer",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProgressCertificate",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SequenceNumber = table.Column<int>(type: "int", nullable: false),
                    CertificateNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CertificateDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PeriodFrom = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PeriodTo = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SettingsVersionNumber = table.Column<int>(type: "int", nullable: false),
                    PreviousWorkValue = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    CurrentWorkValue = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    CumulativeWorkValue = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    TaxableAmount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    VatRate = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    VatAmount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    TotalWithVat = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    TotalDeductions = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    NetPayable = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    InvoiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    InvoiceNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ReturnNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SubmittedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ApprovedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ApprovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProgressCertificate", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProgressCertificate_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Project",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProjectAdvance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AdvanceNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    AdvanceDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AmountBeforeVat = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    VatAmount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    TotalAmount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    InvoiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    InvoiceNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    RecoveredAmount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    RefundedAmount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectAdvance", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectAdvance_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Project",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProjectFinancialSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionNumber = table.Column<int>(type: "int", nullable: false),
                    EffectiveAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    VatTreatment = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: true),
                    DefaultVatRate = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: true),
                    AdvanceEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AdvancePercent = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: true),
                    AdvanceFixedAmount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    AdvanceRecoveryPercent = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: true),
                    AdvanceRecoveryCap = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    AdvanceRecoveryMethod = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    CustomerAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RevenueAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AdvanceAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AdvanceRecoveryAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RequireCertificateReview = table.Column<bool>(type: "bit", nullable: false),
                    RequireCertificateApproval = table.Column<bool>(type: "bit", nullable: false),
                    AllowContractValueOverride = table.Column<bool>(type: "bit", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectFinancialSettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectFinancialSettings_Account_AdvanceAccountId",
                        column: x => x.AdvanceAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectFinancialSettings_Account_AdvanceRecoveryAccountId",
                        column: x => x.AdvanceRecoveryAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectFinancialSettings_Account_CustomerAccountId",
                        column: x => x.CustomerAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectFinancialSettings_Account_RevenueAccountId",
                        column: x => x.RevenueAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectFinancialSettings_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Project",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProjectItem",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LineNumber = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MeasurementMethod = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    ContractQuantity = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    ContractAmount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    VatRate = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    VatCategory = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    VatExemptionReasonCode = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    RevenueAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectItem", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectItem_Account_RevenueAccountId",
                        column: x => x.RevenueAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectItem_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Project",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProjectCertificateTransition",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CertificateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FromStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ToStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UserName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectCertificateTransition", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectCertificateTransition_ProgressCertificate_CertificateId",
                        column: x => x.CertificateId,
                        principalTable: "ProgressCertificate",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProjectRetentionSettlement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CertificateId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    SettlementDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    JournalEntryId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReferenceNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectRetentionSettlement", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectRetentionSettlement_JournalEntry_JournalEntryId",
                        column: x => x.JournalEntryId,
                        principalTable: "JournalEntry",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectRetentionSettlement_ProgressCertificate_CertificateId",
                        column: x => x.CertificateId,
                        principalTable: "ProgressCertificate",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectRetentionSettlement_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Project",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProgressCertificateDeduction",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CertificateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AdvanceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Type = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    CalculationBasis = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    BasisAmount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    Rate = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TaxTreatment = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    ManualReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    EnteredByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProgressCertificateDeduction", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProgressCertificateDeduction_Account_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProgressCertificateDeduction_ProgressCertificate_CertificateId",
                        column: x => x.CertificateId,
                        principalTable: "ProgressCertificate",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProgressCertificateDeduction_ProjectAdvance_AdvanceId",
                        column: x => x.AdvanceId,
                        principalTable: "ProjectAdvance",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProjectInvoiceLink",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InvoiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CertificateId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AdvanceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Purpose = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    InvoiceNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    LinkedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectInvoiceLink", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectInvoiceLink_ProgressCertificate_CertificateId",
                        column: x => x.CertificateId,
                        principalTable: "ProgressCertificate",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectInvoiceLink_ProjectAdvance_AdvanceId",
                        column: x => x.AdvanceId,
                        principalTable: "ProjectAdvance",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectInvoiceLink_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Project",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProjectDeductionRule",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SettingsId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    CalculationMode = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Rate = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    FixedAmount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    CalculationBasis = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    MaximumAmount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    MaximumPercent = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: true),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SettlementMode = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    TaxTreatment = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    AllowManualAmount = table.Column<bool>(type: "bit", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectDeductionRule", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectDeductionRule_Account_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectDeductionRule_ProjectFinancialSettings_SettingsId",
                        column: x => x.SettingsId,
                        principalTable: "ProjectFinancialSettings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProgressCertificateItem",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CertificateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProjectItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MeasurementMethod = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    ContractQuantity = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    PreviousQuantity = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    CurrentQuantity = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    CumulativeQuantity = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    PreviousAmount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    CurrentAmount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    CumulativeAmount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    CompletionPercent = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    VatRate = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    VatCategory = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    VatAmount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProgressCertificateItem", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProgressCertificateItem_ProgressCertificate_CertificateId",
                        column: x => x.CertificateId,
                        principalTable: "ProgressCertificate",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProgressCertificateItem_ProjectItem_ProjectItemId",
                        column: x => x.ProjectItemId,
                        principalTable: "ProjectItem",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProgressCertificate_ProjectId",
                table: "ProgressCertificate",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ProgressCertificate_TenantId",
                table: "ProgressCertificate",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ProgressCertificate_TenantId_CertificateNumber",
                table: "ProgressCertificate",
                columns: new[] { "TenantId", "CertificateNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProgressCertificate_TenantId_ProjectId_SequenceNumber",
                table: "ProgressCertificate",
                columns: new[] { "TenantId", "ProjectId", "SequenceNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjectCertificate_TenantId_ProjectId_Open",
                table: "ProgressCertificate",
                columns: new[] { "TenantId", "ProjectId" },
                unique: true,
                filter: "[Status] IN (N'draft', N'submitted', N'under_review', N'returned')");

            migrationBuilder.CreateIndex(
                name: "IX_ProgressCertificateDeduction_AccountId",
                table: "ProgressCertificateDeduction",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_ProgressCertificateDeduction_AdvanceId",
                table: "ProgressCertificateDeduction",
                column: "AdvanceId");

            migrationBuilder.CreateIndex(
                name: "IX_ProgressCertificateDeduction_CertificateId",
                table: "ProgressCertificateDeduction",
                column: "CertificateId");

            migrationBuilder.CreateIndex(
                name: "IX_ProgressCertificateDeduction_TenantId",
                table: "ProgressCertificateDeduction",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ProgressCertificateItem_CertificateId",
                table: "ProgressCertificateItem",
                column: "CertificateId");

            migrationBuilder.CreateIndex(
                name: "IX_ProgressCertificateItem_ProjectItemId",
                table: "ProgressCertificateItem",
                column: "ProjectItemId");

            migrationBuilder.CreateIndex(
                name: "IX_ProgressCertificateItem_TenantId",
                table: "ProgressCertificateItem",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ProgressCertificateItem_TenantId_CertificateId_ProjectItemId",
                table: "ProgressCertificateItem",
                columns: new[] { "TenantId", "CertificateId", "ProjectItemId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Project_AgreementId",
                table: "Project",
                column: "AgreementId");

            migrationBuilder.CreateIndex(
                name: "IX_Project_CostCenterId",
                table: "Project",
                column: "CostCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_Project_CustomerId",
                table: "Project",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_Project_TenantId",
                table: "Project",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Project_TenantId_CustomerId_Status",
                table: "Project",
                columns: new[] { "TenantId", "CustomerId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Project_TenantId_ProjectNumber",
                table: "Project",
                columns: new[] { "TenantId", "ProjectNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjectAdvance_ProjectId",
                table: "ProjectAdvance",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectAdvance_TenantId",
                table: "ProjectAdvance",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectAdvance_TenantId_AdvanceNumber",
                table: "ProjectAdvance",
                columns: new[] { "TenantId", "AdvanceNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjectAdvance_TenantId_ProjectId_Status",
                table: "ProjectAdvance",
                columns: new[] { "TenantId", "ProjectId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectCertificateTransition_CertificateId",
                table: "ProjectCertificateTransition",
                column: "CertificateId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectCertificateTransition_TenantId",
                table: "ProjectCertificateTransition",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectCertificateTransition_TenantId_CertificateId_At",
                table: "ProjectCertificateTransition",
                columns: new[] { "TenantId", "CertificateId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectDeductionRule_AccountId",
                table: "ProjectDeductionRule",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectDeductionRule_SettingsId",
                table: "ProjectDeductionRule",
                column: "SettingsId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectDeductionRule_TenantId",
                table: "ProjectDeductionRule",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectDeductionRule_TenantId_SettingsId_Type",
                table: "ProjectDeductionRule",
                columns: new[] { "TenantId", "SettingsId", "Type" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjectFinancialSettings_AdvanceAccountId",
                table: "ProjectFinancialSettings",
                column: "AdvanceAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectFinancialSettings_AdvanceRecoveryAccountId",
                table: "ProjectFinancialSettings",
                column: "AdvanceRecoveryAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectFinancialSettings_CustomerAccountId",
                table: "ProjectFinancialSettings",
                column: "CustomerAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectFinancialSettings_ProjectId",
                table: "ProjectFinancialSettings",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectFinancialSettings_RevenueAccountId",
                table: "ProjectFinancialSettings",
                column: "RevenueAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectFinancialSettings_TenantId",
                table: "ProjectFinancialSettings",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectFinancialSettings_TenantId_ProjectId_VersionNumber",
                table: "ProjectFinancialSettings",
                columns: new[] { "TenantId", "ProjectId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjectInvoiceLink_AdvanceId",
                table: "ProjectInvoiceLink",
                column: "AdvanceId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectInvoiceLink_CertificateId",
                table: "ProjectInvoiceLink",
                column: "CertificateId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectInvoiceLink_ProjectId",
                table: "ProjectInvoiceLink",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectInvoiceLink_TenantId",
                table: "ProjectInvoiceLink",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectInvoiceLink_TenantId_AdvanceId",
                table: "ProjectInvoiceLink",
                columns: new[] { "TenantId", "AdvanceId" },
                unique: true,
                filter: "[AdvanceId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectInvoiceLink_TenantId_CertificateId",
                table: "ProjectInvoiceLink",
                columns: new[] { "TenantId", "CertificateId" },
                unique: true,
                filter: "[CertificateId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectInvoiceLink_TenantId_InvoiceId",
                table: "ProjectInvoiceLink",
                columns: new[] { "TenantId", "InvoiceId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjectInvoiceLink_TenantId_ProjectId_Purpose",
                table: "ProjectInvoiceLink",
                columns: new[] { "TenantId", "ProjectId", "Purpose" });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectItem_ProjectId",
                table: "ProjectItem",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectItem_RevenueAccountId",
                table: "ProjectItem",
                column: "RevenueAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectItem_TenantId",
                table: "ProjectItem",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectItem_TenantId_ProjectId_LineNumber",
                table: "ProjectItem",
                columns: new[] { "TenantId", "ProjectId", "LineNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjectRetentionSettlement_CertificateId",
                table: "ProjectRetentionSettlement",
                column: "CertificateId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectRetentionSettlement_JournalEntryId",
                table: "ProjectRetentionSettlement",
                column: "JournalEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectRetentionSettlement_ProjectId",
                table: "ProjectRetentionSettlement",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectRetentionSettlement_TenantId",
                table: "ProjectRetentionSettlement",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectRetentionSettlement_TenantId_ProjectId_SettlementDate",
                table: "ProjectRetentionSettlement",
                columns: new[] { "TenantId", "ProjectId", "SettlementDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProgressCertificateDeduction");

            migrationBuilder.DropTable(
                name: "ProgressCertificateItem");

            migrationBuilder.DropTable(
                name: "ProjectCertificateTransition");

            migrationBuilder.DropTable(
                name: "ProjectDeductionRule");

            migrationBuilder.DropTable(
                name: "ProjectInvoiceLink");

            migrationBuilder.DropTable(
                name: "ProjectRetentionSettlement");

            migrationBuilder.DropTable(
                name: "ProjectItem");

            migrationBuilder.DropTable(
                name: "ProjectFinancialSettings");

            migrationBuilder.DropTable(
                name: "ProjectAdvance");

            migrationBuilder.DropTable(
                name: "ProgressCertificate");

            migrationBuilder.DropTable(
                name: "Project");
        }
    }
}
