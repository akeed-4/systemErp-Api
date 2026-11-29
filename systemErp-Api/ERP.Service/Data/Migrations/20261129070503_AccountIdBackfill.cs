using System;
using ERP.Service.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations
{
    /// <summary>
    /// ترحيل مراجع الحسابات من الرمز إلى المعرّف (docs/accountid-migration، المرحلة 1ب): يملأ كل عمود *AccountId فارغ من حساب المنشأة
    /// نفسها الذي رمزه مطابق، ويسجّل ما لم يُحل في AccountRefMigrationIssue بلا تخمين. لا يمس رصيداً ولا مبلغاً ولا تاريخاً ولا ينشئ قيداً.
    /// القائمة مجمّدة كما أُضيفت أعمدتها في AccountIdReferences.
    /// </summary>
    public partial class AccountIdBackfill : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AccountRefMigrationIssue",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TableName = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    CodeColumn = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    IdColumn = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    RowId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountCode = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountRefMigrationIssue", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccountRefMigrationIssue_TenantId",
                table: "AccountRefMigrationIssue",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountRefMigrationIssue_TenantId_TableName",
                table: "AccountRefMigrationIssue",
                columns: new[] { "TenantId", "TableName" });

            foreach (var (table, code, id) in References)
            {
                migrationBuilder.Sql(AccountReferenceSql.Backfill(table, code, id));
                migrationBuilder.Sql(AccountReferenceSql.CollectIssues(table, code, id, snapshot: table == "JournalEntryLine"));
            }
        }

        /// <summary>(الجدول، عمود الرمز، عمود المعرّف) كما أضافتها هجرة AccountIdReferences.</summary>
        private static readonly (string Table, string Code, string Id)[] References =
        {
            ("AccountingSettings", "CogsAccountCode", "CogsAccountId"),
            ("AccountingSettings", "ContractAdvancesPaidAccountCode", "ContractAdvancesPaidAccountId"),
            ("AccountingSettings", "ContractAdvancesReceivedAccountCode", "ContractAdvancesReceivedAccountId"),
            ("AccountingSettings", "ContractCostOfRevenueAccountCode", "ContractCostOfRevenueAccountId"),
            ("AccountingSettings", "ContractOtherDeductionsAccountCode", "ContractOtherDeductionsAccountId"),
            ("AccountingSettings", "ContractPenaltiesExpenseAccountCode", "ContractPenaltiesExpenseAccountId"),
            ("AccountingSettings", "ContractPenaltiesIncomeAccountCode", "ContractPenaltiesIncomeAccountId"),
            ("AccountingSettings", "ContractRetentionPayableAccountCode", "ContractRetentionPayableAccountId"),
            ("AccountingSettings", "ContractRetentionReceivableAccountCode", "ContractRetentionReceivableAccountId"),
            ("AccountingSettings", "EndingInventoryAccountCode", "EndingInventoryAccountId"),
            ("AccountingSettings", "InputVatAccountCode", "InputVatAccountId"),
            ("AccountingSettings", "InventoryAccountCode", "InventoryAccountId"),
            ("AccountingSettings", "InventoryIssueAccountCode", "InventoryIssueAccountId"),
            ("AccountingSettings", "InventoryOpeningReceiptAccountCode", "InventoryOpeningReceiptAccountId"),
            ("AccountingSettings", "InventoryProjectIssueAccountCode", "InventoryProjectIssueAccountId"),
            ("AccountingSettings", "InventoryReceiptAccountCode", "InventoryReceiptAccountId"),
            ("AccountingSettings", "InventoryShortageAccountCode", "InventoryShortageAccountId"),
            ("AccountingSettings", "InventorySurplusAccountCode", "InventorySurplusAccountId"),
            ("AccountingSettings", "OpeningInventoryAccountCode", "OpeningInventoryAccountId"),
            ("AccountingSettings", "OutputExciseAccountCode", "OutputExciseAccountId"),
            ("AccountingSettings", "OutputVatAccountCode", "OutputVatAccountId"),
            ("AccountingSettings", "ProjectAbsorbedCostAccountCode", "ProjectAbsorbedCostAccountId"),
            ("AccountingSettings", "ProjectAccruedRentalAccountCode", "ProjectAccruedRentalAccountId"),
            ("AccountingSettings", "ProjectEquipmentCostAccountCode", "ProjectEquipmentCostAccountId"),
            ("AccountingSettings", "ProjectGoodsReceivedNotInvoicedAccountCode", "ProjectGoodsReceivedNotInvoicedAccountId"),
            ("AccountingSettings", "ProjectLaborCostAccountCode", "ProjectLaborCostAccountId"),
            ("AccountingSettings", "ProjectMaterialsWipAccountCode", "ProjectMaterialsWipAccountId"),
            ("AccountingSettings", "ProjectRentedEquipmentCostAccountCode", "ProjectRentedEquipmentCostAccountId"),
            ("AccountingSettings", "PurchaseReturnsAccountCode", "PurchaseReturnsAccountId"),
            ("AccountingSettings", "PurchasesAccountCode", "PurchasesAccountId"),
            ("AccountingSettings", "RentalCompensationIncomeAccountCode", "RentalCompensationIncomeAccountId"),
            ("AccountingSettings", "RentalDepositsLiabilityAccountCode", "RentalDepositsLiabilityAccountId"),
            ("AccountingSettings", "RentalRevenueAccountCode", "RentalRevenueAccountId"),
            ("AccountingSettings", "SalesReturnsAccountCode", "SalesReturnsAccountId"),
            ("AccountingSettings", "SalesRevenueAccountCode", "SalesRevenueAccountId"),
            ("AccountingSettings", "TailoringAbsorbedLaborAccountCode", "TailoringAbsorbedLaborAccountId"),
            ("AccountingSettings", "TailoringAdvancesReceivedAccountCode", "TailoringAdvancesReceivedAccountId"),
            ("AccountingSettings", "TailoringCostOfRevenueAccountCode", "TailoringCostOfRevenueAccountId"),
            ("AccountingSettings", "TailoringWipAccountCode", "TailoringWipAccountId"),
            ("AccountingSettings", "WorkshopAbsorbedLaborAccountCode", "WorkshopAbsorbedLaborAccountId"),
            ("AccountingSettings", "WorkshopCostOfRevenueAccountCode", "WorkshopCostOfRevenueAccountId"),
            ("AccountingSettings", "WorkshopWarrantyExpenseAccountCode", "WorkshopWarrantyExpenseAccountId"),
            ("AccountingSettings", "WorkshopWipAccountCode", "WorkshopWipAccountId"),
            ("Account", "ParentCode", "ParentAccountId"),
            ("AdditionalChargeLine", "PaymentAccountCode", "PaymentAccountId"),
            ("BankEntity", "AccountCode", "AccountId"),
            ("BankReconciliation", "AccountCode", "AccountId"),
            ("CarShowroomSettings", "AccruedChargesAccount", "AccruedChargesAccountId"),
            ("CarShowroomSettings", "AddOnCostAccount", "AddOnCostAccountId"),
            ("CarShowroomSettings", "AddOnRevenueAccount", "AddOnRevenueAccountId"),
            ("CarShowroomSettings", "CarCogsAccount", "CarCogsAccountId"),
            ("CarShowroomSettings", "CarSalesRevenueAccount", "CarSalesRevenueAccountId"),
            ("CarShowroomSettings", "CustomerDepositsAccount", "CustomerDepositsAccountId"),
            ("CarShowroomSettings", "CustomerRechargeAccount", "CustomerRechargeAccountId"),
            ("CarShowroomSettings", "ForfeitedDepositsAccount", "ForfeitedDepositsAccountId"),
            ("CarShowroomSettings", "ImportCostsClearingAccount", "ImportCostsClearingAccountId"),
            ("CarShowroomSettings", "PrepaidExpensesAccount", "PrepaidExpensesAccountId"),
            ("CarShowroomSettings", "PurchaseCancellationLossAccount", "PurchaseCancellationLossAccountId"),
            ("CarShowroomSettings", "SupplierClaimsAccount", "SupplierClaimsAccountId"),
            ("CarShowroomSettings", "TammWalletAccount", "TammWalletAccountId"),
            ("CarShowroomSettings", "VehicleExpenseAccount", "VehicleExpenseAccountId"),
            ("CarShowroomSettings", "VehicleInventoryAccount", "VehicleInventoryAccountId"),
            ("CarShowroomSettings", "VehiclesInTransitAccount", "VehiclesInTransitAccountId"),
            ("CommercialContract", "ReceivableAccountCode", "ReceivableAccountId"),
            ("CommercialContract", "RevenueAccountCode", "RevenueAccountId"),
            ("CostingPolicy", "StandardCostVarianceAccountCode", "StandardCostVarianceAccountId"),
            ("Customer", "AccountCode", "AccountId"),
            ("EmployeeLoan", "PaymentAccountCode", "PaymentAccountId"),
            ("EquipmentLog", "CreditAccountCode", "CreditAccountId"),
            ("EquipmentLog", "ExpenseAccountCode", "ExpenseAccountId"),
            ("EquipmentMaintenanceOrder", "CreditAccountCode", "CreditAccountId"),
            ("EquipmentMaintenanceOrder", "ExpenseAccountCode", "ExpenseAccountId"),
            ("ExpenseType", "AccountCode", "AccountId"),
            ("ImportCostAdvance", "PaymentAccountCode", "PaymentAccountId"),
            ("InventoryVoucherLine", "CounterAccountCode", "CounterAccountId"),
            ("InventoryVoucher", "CounterAccountCode", "CounterAccountId"),
            ("InvoiceItem", "RevenueAccountCode", "RevenueAccountId"),
            ("Invoice", "CogsAccountCode", "CogsAccountId"),
            ("Invoice", "InventoryAccountCode", "InventoryAccountId"),
            ("Invoice", "RevenueAccountCode", "RevenueAccountId"),
            ("Invoice", "SettlementAccountCode", "SettlementAccountId"),
            ("JournalEntryLine", "AccountCode", "AccountId"),
            ("PaymentGatewaySettings", "SettlementAccountCode", "SettlementAccountId"),
            ("PaymentMethodItem", "LinkedAccountCode", "LinkedAccountId"),
            ("PosCashMovement", "CashAccountCode", "CashAccountId"),
            ("PosCashMovement", "CounterAccountCode", "CounterAccountId"),
            ("PrepaidExpense", "PaymentAccountCode", "PaymentAccountId"),
            ("ProductComponent", "AccountCode", "AccountId"),
            ("ProductionOrderLine", "AccountCode", "AccountId"),
            ("ProjectMaterialIssue", "DebitAccountCode", "DebitAccountId"),
            ("PurchaseExpenseType", "ExpenseAccountCode", "ExpenseAccountId"),
            ("PurchaseInvoiceItem", "RevenueAccountCode", "RevenueAccountId"),
            ("PurchaseInvoice", "CogsAccountCode", "CogsAccountId"),
            ("PurchaseInvoice", "InventoryAccountCode", "InventoryAccountId"),
            ("PurchaseInvoice", "RevenueAccountCode", "RevenueAccountId"),
            ("PurchaseInvoice", "SettlementAccountCode", "SettlementAccountId"),
            ("PurchaseLandedCostLine", "ExpenseAccountCode", "ExpenseAccountId"),
            ("PurchaseLandedCost", "ExpensedAccountCode", "ExpensedAccountId"),
            ("PurchaseLandedCost", "PaymentAccountCode", "PaymentAccountId"),
            ("PurchaseReturnItem", "RevenueAccountCode", "RevenueAccountId"),
            ("PurchaseReturn", "CogsAccountCode", "CogsAccountId"),
            ("PurchaseReturn", "InventoryAccountCode", "InventoryAccountId"),
            ("PurchaseReturn", "RevenueAccountCode", "RevenueAccountId"),
            ("PurchaseReturn", "SettlementAccountCode", "SettlementAccountId"),
            ("RentalChargeType", "RevenueAccountCode", "RevenueAccountId"),
            ("SalesInvoiceItem", "RevenueAccountCode", "RevenueAccountId"),
            ("SalesInvoice", "CogsAccountCode", "CogsAccountId"),
            ("SalesInvoice", "InventoryAccountCode", "InventoryAccountId"),
            ("SalesInvoice", "RevenueAccountCode", "RevenueAccountId"),
            ("SalesInvoice", "SettlementAccountCode", "SettlementAccountId"),
            ("SalesReturnItem", "RevenueAccountCode", "RevenueAccountId"),
            ("SalesReturn", "CogsAccountCode", "CogsAccountId"),
            ("SalesReturn", "InventoryAccountCode", "InventoryAccountId"),
            ("SalesReturn", "RevenueAccountCode", "RevenueAccountId"),
            ("SalesReturn", "SettlementAccountCode", "SettlementAccountId"),
            ("SiteRentalAccrualMovement", "AccountCode", "AccountId"),
            ("StockMovement", "CounterAccountCode", "CounterAccountId"),
            ("Supplier", "AccountCode", "AccountId"),
            ("TammWalletTransaction", "TreasuryAccountCode", "TreasuryAccountId"),
            ("Vehicle", "SiteInventoryAccountCode", "SiteInventoryAccountId"),
            ("Voucher", "PartyAccountCode", "PartyAccountId"),
            ("Voucher", "TreasuryAccountCode", "TreasuryAccountId"),
            ("Warehouse", "CashAccountCode", "CashAccountId"),
            ("Warehouse", "CogsAccountCode", "CogsAccountId"),
            ("Warehouse", "EndingInventoryAccountCode", "EndingInventoryAccountId"),
            ("Warehouse", "InventoryAccountCode", "InventoryAccountId"),
            ("Warehouse", "OpeningInventoryAccountCode", "OpeningInventoryAccountId"),
            ("Warehouse", "SalesAccountCode", "SalesAccountId"),
            ("Warehouse", "ShortageAccountCode", "ShortageAccountId"),
            ("Warehouse", "SurplusAccountCode", "SurplusAccountId"),
        };

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AccountRefMigrationIssue");
        }
    }
}
