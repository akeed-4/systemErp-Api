using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations
{
    /// <inheritdoc />
    public partial class AccountIdReferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CashAccountId",
                table: "Warehouse",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CogsAccountId",
                table: "Warehouse",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "EndingInventoryAccountId",
                table: "Warehouse",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "InventoryAccountId",
                table: "Warehouse",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OpeningInventoryAccountId",
                table: "Warehouse",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SalesAccountId",
                table: "Warehouse",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ShortageAccountId",
                table: "Warehouse",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SurplusAccountId",
                table: "Warehouse",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PartyAccountId",
                table: "Voucher",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TreasuryAccountId",
                table: "Voucher",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SiteInventoryAccountId",
                table: "Vehicle",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TreasuryAccountId",
                table: "TammWalletTransaction",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AccountId",
                table: "Supplier",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CounterAccountId",
                table: "StockMovement",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AccountId",
                table: "SiteRentalAccrualMovement",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RevenueAccountId",
                table: "SalesReturnItem",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CogsAccountId",
                table: "SalesReturn",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "InventoryAccountId",
                table: "SalesReturn",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RevenueAccountId",
                table: "SalesReturn",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SettlementAccountId",
                table: "SalesReturn",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RevenueAccountId",
                table: "SalesInvoiceItem",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CogsAccountId",
                table: "SalesInvoice",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "InventoryAccountId",
                table: "SalesInvoice",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RevenueAccountId",
                table: "SalesInvoice",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SettlementAccountId",
                table: "SalesInvoice",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RevenueAccountId",
                table: "RentalChargeType",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RevenueAccountId",
                table: "PurchaseReturnItem",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CogsAccountId",
                table: "PurchaseReturn",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "InventoryAccountId",
                table: "PurchaseReturn",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RevenueAccountId",
                table: "PurchaseReturn",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SettlementAccountId",
                table: "PurchaseReturn",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ExpenseAccountId",
                table: "PurchaseLandedCostLine",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ExpensedAccountId",
                table: "PurchaseLandedCost",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PaymentAccountId",
                table: "PurchaseLandedCost",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RevenueAccountId",
                table: "PurchaseInvoiceItem",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CogsAccountId",
                table: "PurchaseInvoice",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "InventoryAccountId",
                table: "PurchaseInvoice",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RevenueAccountId",
                table: "PurchaseInvoice",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SettlementAccountId",
                table: "PurchaseInvoice",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ExpenseAccountId",
                table: "PurchaseExpenseType",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DebitAccountId",
                table: "ProjectMaterialIssue",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AccountId",
                table: "ProductionOrderLine",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AccountId",
                table: "ProductComponent",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PaymentAccountId",
                table: "PrepaidExpense",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CashAccountId",
                table: "PosCashMovement",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CounterAccountId",
                table: "PosCashMovement",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "LinkedAccountId",
                table: "PaymentMethodItem",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SettlementAccountId",
                table: "PaymentGatewaySettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AccountId",
                table: "JournalEntryLine",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RevenueAccountId",
                table: "InvoiceItem",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CogsAccountId",
                table: "Invoice",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "InventoryAccountId",
                table: "Invoice",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RevenueAccountId",
                table: "Invoice",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SettlementAccountId",
                table: "Invoice",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CounterAccountId",
                table: "InventoryVoucherLine",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CounterAccountId",
                table: "InventoryVoucher",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PaymentAccountId",
                table: "ImportCostAdvance",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AccountId",
                table: "ExpenseType",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CreditAccountId",
                table: "EquipmentMaintenanceOrder",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ExpenseAccountId",
                table: "EquipmentMaintenanceOrder",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CreditAccountId",
                table: "EquipmentLog",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ExpenseAccountId",
                table: "EquipmentLog",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PaymentAccountId",
                table: "EmployeeLoan",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AccountId",
                table: "Customer",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "StandardCostVarianceAccountId",
                table: "CostingPolicy",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReceivableAccountId",
                table: "CommercialContract",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RevenueAccountId",
                table: "CommercialContract",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AccruedChargesAccountId",
                table: "CarShowroomSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AddOnCostAccountId",
                table: "CarShowroomSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AddOnRevenueAccountId",
                table: "CarShowroomSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CarCogsAccountId",
                table: "CarShowroomSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CarSalesRevenueAccountId",
                table: "CarShowroomSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CustomerDepositsAccountId",
                table: "CarShowroomSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CustomerRechargeAccountId",
                table: "CarShowroomSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ForfeitedDepositsAccountId",
                table: "CarShowroomSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ImportCostsClearingAccountId",
                table: "CarShowroomSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PrepaidExpensesAccountId",
                table: "CarShowroomSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PurchaseCancellationLossAccountId",
                table: "CarShowroomSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SupplierClaimsAccountId",
                table: "CarShowroomSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TammWalletAccountId",
                table: "CarShowroomSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "VehicleExpenseAccountId",
                table: "CarShowroomSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "VehicleInventoryAccountId",
                table: "CarShowroomSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "VehiclesInTransitAccountId",
                table: "CarShowroomSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AccountId",
                table: "BankReconciliation",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AccountId",
                table: "BankEntity",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PaymentAccountId",
                table: "AdditionalChargeLine",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CogsAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ContractAdvancesPaidAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ContractAdvancesReceivedAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ContractCostOfRevenueAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ContractOtherDeductionsAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ContractPenaltiesExpenseAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ContractPenaltiesIncomeAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ContractRetentionPayableAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ContractRetentionReceivableAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "EndingInventoryAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "InputVatAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "InventoryAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "InventoryIssueAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "InventoryOpeningReceiptAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "InventoryProjectIssueAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "InventoryReceiptAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "InventoryShortageAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "InventorySurplusAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OpeningInventoryAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OutputExciseAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OutputVatAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProjectAbsorbedCostAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProjectAccruedRentalAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProjectEquipmentCostAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProjectGoodsReceivedNotInvoicedAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProjectLaborCostAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProjectMaterialsWipAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProjectRentedEquipmentCostAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PurchaseReturnsAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PurchasesAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RentalCompensationIncomeAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RentalDepositsLiabilityAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RentalRevenueAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SalesReturnsAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SalesRevenueAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TailoringAbsorbedLaborAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TailoringAdvancesReceivedAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TailoringCostOfRevenueAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TailoringWipAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WorkshopAbsorbedLaborAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WorkshopCostOfRevenueAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WorkshopWarrantyExpenseAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WorkshopWipAccountId",
                table: "AccountingSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ParentAccountId",
                table: "Account",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Account_TenantId_Id",
                table: "Account",
                columns: new[] { "TenantId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Warehouse_TenantId_CashAccountId",
                table: "Warehouse",
                columns: new[] { "TenantId", "CashAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_Warehouse_TenantId_CogsAccountId",
                table: "Warehouse",
                columns: new[] { "TenantId", "CogsAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_Warehouse_TenantId_EndingInventoryAccountId",
                table: "Warehouse",
                columns: new[] { "TenantId", "EndingInventoryAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_Warehouse_TenantId_InventoryAccountId",
                table: "Warehouse",
                columns: new[] { "TenantId", "InventoryAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_Warehouse_TenantId_OpeningInventoryAccountId",
                table: "Warehouse",
                columns: new[] { "TenantId", "OpeningInventoryAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_Warehouse_TenantId_SalesAccountId",
                table: "Warehouse",
                columns: new[] { "TenantId", "SalesAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_Warehouse_TenantId_ShortageAccountId",
                table: "Warehouse",
                columns: new[] { "TenantId", "ShortageAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_Warehouse_TenantId_SurplusAccountId",
                table: "Warehouse",
                columns: new[] { "TenantId", "SurplusAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_Voucher_TenantId_PartyAccountId",
                table: "Voucher",
                columns: new[] { "TenantId", "PartyAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_Voucher_TenantId_TreasuryAccountId",
                table: "Voucher",
                columns: new[] { "TenantId", "TreasuryAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_Vehicle_TenantId_SiteInventoryAccountId",
                table: "Vehicle",
                columns: new[] { "TenantId", "SiteInventoryAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_TammWalletTransaction_TenantId_TreasuryAccountId",
                table: "TammWalletTransaction",
                columns: new[] { "TenantId", "TreasuryAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_Supplier_TenantId_AccountId",
                table: "Supplier",
                columns: new[] { "TenantId", "AccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockMovement_TenantId_CounterAccountId",
                table: "StockMovement",
                columns: new[] { "TenantId", "CounterAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_SiteRentalAccrualMovement_TenantId_AccountId",
                table: "SiteRentalAccrualMovement",
                columns: new[] { "TenantId", "AccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesReturnItem_TenantId_RevenueAccountId",
                table: "SalesReturnItem",
                columns: new[] { "TenantId", "RevenueAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesReturn_TenantId_CogsAccountId",
                table: "SalesReturn",
                columns: new[] { "TenantId", "CogsAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesReturn_TenantId_InventoryAccountId",
                table: "SalesReturn",
                columns: new[] { "TenantId", "InventoryAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesReturn_TenantId_RevenueAccountId",
                table: "SalesReturn",
                columns: new[] { "TenantId", "RevenueAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesReturn_TenantId_SettlementAccountId",
                table: "SalesReturn",
                columns: new[] { "TenantId", "SettlementAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceItem_TenantId_RevenueAccountId",
                table: "SalesInvoiceItem",
                columns: new[] { "TenantId", "RevenueAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoice_TenantId_CogsAccountId",
                table: "SalesInvoice",
                columns: new[] { "TenantId", "CogsAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoice_TenantId_InventoryAccountId",
                table: "SalesInvoice",
                columns: new[] { "TenantId", "InventoryAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoice_TenantId_RevenueAccountId",
                table: "SalesInvoice",
                columns: new[] { "TenantId", "RevenueAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoice_TenantId_SettlementAccountId",
                table: "SalesInvoice",
                columns: new[] { "TenantId", "SettlementAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_RentalChargeType_TenantId_RevenueAccountId",
                table: "RentalChargeType",
                columns: new[] { "TenantId", "RevenueAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseReturnItem_TenantId_RevenueAccountId",
                table: "PurchaseReturnItem",
                columns: new[] { "TenantId", "RevenueAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseReturn_TenantId_CogsAccountId",
                table: "PurchaseReturn",
                columns: new[] { "TenantId", "CogsAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseReturn_TenantId_InventoryAccountId",
                table: "PurchaseReturn",
                columns: new[] { "TenantId", "InventoryAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseReturn_TenantId_RevenueAccountId",
                table: "PurchaseReturn",
                columns: new[] { "TenantId", "RevenueAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseReturn_TenantId_SettlementAccountId",
                table: "PurchaseReturn",
                columns: new[] { "TenantId", "SettlementAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseLandedCostLine_TenantId_ExpenseAccountId",
                table: "PurchaseLandedCostLine",
                columns: new[] { "TenantId", "ExpenseAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseLandedCost_TenantId_ExpensedAccountId",
                table: "PurchaseLandedCost",
                columns: new[] { "TenantId", "ExpensedAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseLandedCost_TenantId_PaymentAccountId",
                table: "PurchaseLandedCost",
                columns: new[] { "TenantId", "PaymentAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseInvoiceItem_TenantId_RevenueAccountId",
                table: "PurchaseInvoiceItem",
                columns: new[] { "TenantId", "RevenueAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseInvoice_TenantId_CogsAccountId",
                table: "PurchaseInvoice",
                columns: new[] { "TenantId", "CogsAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseInvoice_TenantId_InventoryAccountId",
                table: "PurchaseInvoice",
                columns: new[] { "TenantId", "InventoryAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseInvoice_TenantId_RevenueAccountId",
                table: "PurchaseInvoice",
                columns: new[] { "TenantId", "RevenueAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseInvoice_TenantId_SettlementAccountId",
                table: "PurchaseInvoice",
                columns: new[] { "TenantId", "SettlementAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseExpenseType_TenantId_ExpenseAccountId",
                table: "PurchaseExpenseType",
                columns: new[] { "TenantId", "ExpenseAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectMaterialIssue_TenantId_DebitAccountId",
                table: "ProjectMaterialIssue",
                columns: new[] { "TenantId", "DebitAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrderLine_TenantId_AccountId",
                table: "ProductionOrderLine",
                columns: new[] { "TenantId", "AccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductComponent_TenantId_AccountId",
                table: "ProductComponent",
                columns: new[] { "TenantId", "AccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_PrepaidExpense_TenantId_PaymentAccountId",
                table: "PrepaidExpense",
                columns: new[] { "TenantId", "PaymentAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_PosCashMovement_TenantId_CashAccountId",
                table: "PosCashMovement",
                columns: new[] { "TenantId", "CashAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_PosCashMovement_TenantId_CounterAccountId",
                table: "PosCashMovement",
                columns: new[] { "TenantId", "CounterAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentMethodItem_TenantId_LinkedAccountId",
                table: "PaymentMethodItem",
                columns: new[] { "TenantId", "LinkedAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentGatewaySettings_TenantId_SettlementAccountId",
                table: "PaymentGatewaySettings",
                columns: new[] { "TenantId", "SettlementAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_JournalEntryLine_TenantId_AccountId",
                table: "JournalEntryLine",
                columns: new[] { "TenantId", "AccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceItem_TenantId_RevenueAccountId",
                table: "InvoiceItem",
                columns: new[] { "TenantId", "RevenueAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_Invoice_TenantId_CogsAccountId",
                table: "Invoice",
                columns: new[] { "TenantId", "CogsAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_Invoice_TenantId_InventoryAccountId",
                table: "Invoice",
                columns: new[] { "TenantId", "InventoryAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_Invoice_TenantId_RevenueAccountId",
                table: "Invoice",
                columns: new[] { "TenantId", "RevenueAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_Invoice_TenantId_SettlementAccountId",
                table: "Invoice",
                columns: new[] { "TenantId", "SettlementAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryVoucherLine_TenantId_CounterAccountId",
                table: "InventoryVoucherLine",
                columns: new[] { "TenantId", "CounterAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryVoucher_TenantId_CounterAccountId",
                table: "InventoryVoucher",
                columns: new[] { "TenantId", "CounterAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_ImportCostAdvance_TenantId_PaymentAccountId",
                table: "ImportCostAdvance",
                columns: new[] { "TenantId", "PaymentAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseType_TenantId_AccountId",
                table: "ExpenseType",
                columns: new[] { "TenantId", "AccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentMaintenanceOrder_TenantId_CreditAccountId",
                table: "EquipmentMaintenanceOrder",
                columns: new[] { "TenantId", "CreditAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentMaintenanceOrder_TenantId_ExpenseAccountId",
                table: "EquipmentMaintenanceOrder",
                columns: new[] { "TenantId", "ExpenseAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentLog_TenantId_CreditAccountId",
                table: "EquipmentLog",
                columns: new[] { "TenantId", "CreditAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentLog_TenantId_ExpenseAccountId",
                table: "EquipmentLog",
                columns: new[] { "TenantId", "ExpenseAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeLoan_TenantId_PaymentAccountId",
                table: "EmployeeLoan",
                columns: new[] { "TenantId", "PaymentAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_Customer_TenantId_AccountId",
                table: "Customer",
                columns: new[] { "TenantId", "AccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_CostingPolicy_TenantId_StandardCostVarianceAccountId",
                table: "CostingPolicy",
                columns: new[] { "TenantId", "StandardCostVarianceAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_CommercialContract_TenantId_ReceivableAccountId",
                table: "CommercialContract",
                columns: new[] { "TenantId", "ReceivableAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_CommercialContract_TenantId_RevenueAccountId",
                table: "CommercialContract",
                columns: new[] { "TenantId", "RevenueAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_CarShowroomSettings_TenantId_AccruedChargesAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "AccruedChargesAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_CarShowroomSettings_TenantId_AddOnCostAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "AddOnCostAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_CarShowroomSettings_TenantId_AddOnRevenueAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "AddOnRevenueAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_CarShowroomSettings_TenantId_CarCogsAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "CarCogsAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_CarShowroomSettings_TenantId_CarSalesRevenueAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "CarSalesRevenueAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_CarShowroomSettings_TenantId_CustomerDepositsAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "CustomerDepositsAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_CarShowroomSettings_TenantId_CustomerRechargeAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "CustomerRechargeAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_CarShowroomSettings_TenantId_ForfeitedDepositsAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "ForfeitedDepositsAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_CarShowroomSettings_TenantId_ImportCostsClearingAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "ImportCostsClearingAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_CarShowroomSettings_TenantId_PrepaidExpensesAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "PrepaidExpensesAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_CarShowroomSettings_TenantId_PurchaseCancellationLossAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "PurchaseCancellationLossAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_CarShowroomSettings_TenantId_SupplierClaimsAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "SupplierClaimsAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_CarShowroomSettings_TenantId_TammWalletAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "TammWalletAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_CarShowroomSettings_TenantId_VehicleExpenseAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "VehicleExpenseAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_CarShowroomSettings_TenantId_VehicleInventoryAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "VehicleInventoryAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_CarShowroomSettings_TenantId_VehiclesInTransitAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "VehiclesInTransitAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_BankReconciliation_TenantId_AccountId",
                table: "BankReconciliation",
                columns: new[] { "TenantId", "AccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_BankEntity_TenantId_AccountId",
                table: "BankEntity",
                columns: new[] { "TenantId", "AccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AdditionalChargeLine_TenantId_PaymentAccountId",
                table: "AdditionalChargeLine",
                columns: new[] { "TenantId", "PaymentAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_CogsAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "CogsAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_ContractAdvancesPaidAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ContractAdvancesPaidAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_ContractAdvancesReceivedAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ContractAdvancesReceivedAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_ContractCostOfRevenueAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ContractCostOfRevenueAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_ContractOtherDeductionsAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ContractOtherDeductionsAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_ContractPenaltiesExpenseAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ContractPenaltiesExpenseAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_ContractPenaltiesIncomeAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ContractPenaltiesIncomeAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_ContractRetentionPayableAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ContractRetentionPayableAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_ContractRetentionReceivableAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ContractRetentionReceivableAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_EndingInventoryAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "EndingInventoryAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_InputVatAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "InputVatAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_InventoryAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "InventoryAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_InventoryIssueAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "InventoryIssueAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_InventoryOpeningReceiptAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "InventoryOpeningReceiptAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_InventoryProjectIssueAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "InventoryProjectIssueAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_InventoryReceiptAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "InventoryReceiptAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_InventoryShortageAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "InventoryShortageAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_InventorySurplusAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "InventorySurplusAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_OpeningInventoryAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "OpeningInventoryAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_OutputExciseAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "OutputExciseAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_OutputVatAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "OutputVatAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_ProjectAbsorbedCostAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ProjectAbsorbedCostAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_ProjectAccruedRentalAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ProjectAccruedRentalAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_ProjectEquipmentCostAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ProjectEquipmentCostAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_ProjectGoodsReceivedNotInvoicedAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ProjectGoodsReceivedNotInvoicedAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_ProjectLaborCostAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ProjectLaborCostAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_ProjectMaterialsWipAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ProjectMaterialsWipAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_ProjectRentedEquipmentCostAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ProjectRentedEquipmentCostAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_PurchaseReturnsAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "PurchaseReturnsAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_PurchasesAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "PurchasesAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_RentalCompensationIncomeAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "RentalCompensationIncomeAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_RentalDepositsLiabilityAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "RentalDepositsLiabilityAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_RentalRevenueAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "RentalRevenueAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_SalesReturnsAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "SalesReturnsAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_SalesRevenueAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "SalesRevenueAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_TailoringAbsorbedLaborAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "TailoringAbsorbedLaborAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_TailoringAdvancesReceivedAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "TailoringAdvancesReceivedAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_TailoringCostOfRevenueAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "TailoringCostOfRevenueAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_TailoringWipAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "TailoringWipAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_WorkshopAbsorbedLaborAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "WorkshopAbsorbedLaborAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_WorkshopCostOfRevenueAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "WorkshopCostOfRevenueAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_WorkshopWarrantyExpenseAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "WorkshopWarrantyExpenseAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_TenantId_WorkshopWipAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "WorkshopWipAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_Account_TenantId_ParentAccountId",
                table: "Account",
                columns: new[] { "TenantId", "ParentAccountId" });

            migrationBuilder.AddForeignKey(
                name: "FK_Account_Account_TenantId_ParentAccountId",
                table: "Account",
                columns: new[] { "TenantId", "ParentAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_CogsAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "CogsAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ContractAdvancesPaidAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ContractAdvancesPaidAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ContractAdvancesReceivedAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ContractAdvancesReceivedAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ContractCostOfRevenueAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ContractCostOfRevenueAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ContractOtherDeductionsAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ContractOtherDeductionsAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ContractPenaltiesExpenseAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ContractPenaltiesExpenseAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ContractPenaltiesIncomeAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ContractPenaltiesIncomeAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ContractRetentionPayableAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ContractRetentionPayableAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ContractRetentionReceivableAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ContractRetentionReceivableAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_EndingInventoryAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "EndingInventoryAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_InputVatAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "InputVatAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_InventoryAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "InventoryAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_InventoryIssueAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "InventoryIssueAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_InventoryOpeningReceiptAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "InventoryOpeningReceiptAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_InventoryProjectIssueAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "InventoryProjectIssueAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_InventoryReceiptAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "InventoryReceiptAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_InventoryShortageAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "InventoryShortageAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_InventorySurplusAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "InventorySurplusAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_OpeningInventoryAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "OpeningInventoryAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_OutputExciseAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "OutputExciseAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_OutputVatAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "OutputVatAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ProjectAbsorbedCostAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ProjectAbsorbedCostAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ProjectAccruedRentalAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ProjectAccruedRentalAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ProjectEquipmentCostAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ProjectEquipmentCostAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ProjectGoodsReceivedNotInvoicedAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ProjectGoodsReceivedNotInvoicedAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ProjectLaborCostAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ProjectLaborCostAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ProjectMaterialsWipAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ProjectMaterialsWipAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ProjectRentedEquipmentCostAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "ProjectRentedEquipmentCostAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_PurchaseReturnsAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "PurchaseReturnsAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_PurchasesAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "PurchasesAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_RentalCompensationIncomeAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "RentalCompensationIncomeAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_RentalDepositsLiabilityAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "RentalDepositsLiabilityAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_RentalRevenueAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "RentalRevenueAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_SalesReturnsAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "SalesReturnsAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_SalesRevenueAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "SalesRevenueAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_TailoringAbsorbedLaborAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "TailoringAbsorbedLaborAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_TailoringAdvancesReceivedAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "TailoringAdvancesReceivedAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_TailoringCostOfRevenueAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "TailoringCostOfRevenueAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_TailoringWipAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "TailoringWipAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_WorkshopAbsorbedLaborAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "WorkshopAbsorbedLaborAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_WorkshopCostOfRevenueAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "WorkshopCostOfRevenueAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_WorkshopWarrantyExpenseAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "WorkshopWarrantyExpenseAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_WorkshopWipAccountId",
                table: "AccountingSettings",
                columns: new[] { "TenantId", "WorkshopWipAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AdditionalChargeLine_Account_TenantId_PaymentAccountId",
                table: "AdditionalChargeLine",
                columns: new[] { "TenantId", "PaymentAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_BankEntity_Account_TenantId_AccountId",
                table: "BankEntity",
                columns: new[] { "TenantId", "AccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_BankReconciliation_Account_TenantId_AccountId",
                table: "BankReconciliation",
                columns: new[] { "TenantId", "AccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_AccruedChargesAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "AccruedChargesAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_AddOnCostAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "AddOnCostAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_AddOnRevenueAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "AddOnRevenueAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_CarCogsAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "CarCogsAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_CarSalesRevenueAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "CarSalesRevenueAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_CustomerDepositsAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "CustomerDepositsAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_CustomerRechargeAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "CustomerRechargeAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_ForfeitedDepositsAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "ForfeitedDepositsAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_ImportCostsClearingAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "ImportCostsClearingAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_PrepaidExpensesAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "PrepaidExpensesAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_PurchaseCancellationLossAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "PurchaseCancellationLossAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_SupplierClaimsAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "SupplierClaimsAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_TammWalletAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "TammWalletAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_VehicleExpenseAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "VehicleExpenseAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_VehicleInventoryAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "VehicleInventoryAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_VehiclesInTransitAccountId",
                table: "CarShowroomSettings",
                columns: new[] { "TenantId", "VehiclesInTransitAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CommercialContract_Account_TenantId_ReceivableAccountId",
                table: "CommercialContract",
                columns: new[] { "TenantId", "ReceivableAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CommercialContract_Account_TenantId_RevenueAccountId",
                table: "CommercialContract",
                columns: new[] { "TenantId", "RevenueAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CostingPolicy_Account_TenantId_StandardCostVarianceAccountId",
                table: "CostingPolicy",
                columns: new[] { "TenantId", "StandardCostVarianceAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Customer_Account_TenantId_AccountId",
                table: "Customer",
                columns: new[] { "TenantId", "AccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_EmployeeLoan_Account_TenantId_PaymentAccountId",
                table: "EmployeeLoan",
                columns: new[] { "TenantId", "PaymentAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_EquipmentLog_Account_TenantId_CreditAccountId",
                table: "EquipmentLog",
                columns: new[] { "TenantId", "CreditAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_EquipmentLog_Account_TenantId_ExpenseAccountId",
                table: "EquipmentLog",
                columns: new[] { "TenantId", "ExpenseAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_EquipmentMaintenanceOrder_Account_TenantId_CreditAccountId",
                table: "EquipmentMaintenanceOrder",
                columns: new[] { "TenantId", "CreditAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_EquipmentMaintenanceOrder_Account_TenantId_ExpenseAccountId",
                table: "EquipmentMaintenanceOrder",
                columns: new[] { "TenantId", "ExpenseAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ExpenseType_Account_TenantId_AccountId",
                table: "ExpenseType",
                columns: new[] { "TenantId", "AccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ImportCostAdvance_Account_TenantId_PaymentAccountId",
                table: "ImportCostAdvance",
                columns: new[] { "TenantId", "PaymentAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_InventoryVoucher_Account_TenantId_CounterAccountId",
                table: "InventoryVoucher",
                columns: new[] { "TenantId", "CounterAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_InventoryVoucherLine_Account_TenantId_CounterAccountId",
                table: "InventoryVoucherLine",
                columns: new[] { "TenantId", "CounterAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Invoice_Account_TenantId_CogsAccountId",
                table: "Invoice",
                columns: new[] { "TenantId", "CogsAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Invoice_Account_TenantId_InventoryAccountId",
                table: "Invoice",
                columns: new[] { "TenantId", "InventoryAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Invoice_Account_TenantId_RevenueAccountId",
                table: "Invoice",
                columns: new[] { "TenantId", "RevenueAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Invoice_Account_TenantId_SettlementAccountId",
                table: "Invoice",
                columns: new[] { "TenantId", "SettlementAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_InvoiceItem_Account_TenantId_RevenueAccountId",
                table: "InvoiceItem",
                columns: new[] { "TenantId", "RevenueAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_JournalEntryLine_Account_TenantId_AccountId",
                table: "JournalEntryLine",
                columns: new[] { "TenantId", "AccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PaymentGatewaySettings_Account_TenantId_SettlementAccountId",
                table: "PaymentGatewaySettings",
                columns: new[] { "TenantId", "SettlementAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PaymentMethodItem_Account_TenantId_LinkedAccountId",
                table: "PaymentMethodItem",
                columns: new[] { "TenantId", "LinkedAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PosCashMovement_Account_TenantId_CashAccountId",
                table: "PosCashMovement",
                columns: new[] { "TenantId", "CashAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PosCashMovement_Account_TenantId_CounterAccountId",
                table: "PosCashMovement",
                columns: new[] { "TenantId", "CounterAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PrepaidExpense_Account_TenantId_PaymentAccountId",
                table: "PrepaidExpense",
                columns: new[] { "TenantId", "PaymentAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductComponent_Account_TenantId_AccountId",
                table: "ProductComponent",
                columns: new[] { "TenantId", "AccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionOrderLine_Account_TenantId_AccountId",
                table: "ProductionOrderLine",
                columns: new[] { "TenantId", "AccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectMaterialIssue_Account_TenantId_DebitAccountId",
                table: "ProjectMaterialIssue",
                columns: new[] { "TenantId", "DebitAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PurchaseExpenseType_Account_TenantId_ExpenseAccountId",
                table: "PurchaseExpenseType",
                columns: new[] { "TenantId", "ExpenseAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PurchaseInvoice_Account_TenantId_CogsAccountId",
                table: "PurchaseInvoice",
                columns: new[] { "TenantId", "CogsAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PurchaseInvoice_Account_TenantId_InventoryAccountId",
                table: "PurchaseInvoice",
                columns: new[] { "TenantId", "InventoryAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PurchaseInvoice_Account_TenantId_RevenueAccountId",
                table: "PurchaseInvoice",
                columns: new[] { "TenantId", "RevenueAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PurchaseInvoice_Account_TenantId_SettlementAccountId",
                table: "PurchaseInvoice",
                columns: new[] { "TenantId", "SettlementAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PurchaseInvoiceItem_Account_TenantId_RevenueAccountId",
                table: "PurchaseInvoiceItem",
                columns: new[] { "TenantId", "RevenueAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PurchaseLandedCost_Account_TenantId_ExpensedAccountId",
                table: "PurchaseLandedCost",
                columns: new[] { "TenantId", "ExpensedAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PurchaseLandedCost_Account_TenantId_PaymentAccountId",
                table: "PurchaseLandedCost",
                columns: new[] { "TenantId", "PaymentAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PurchaseLandedCostLine_Account_TenantId_ExpenseAccountId",
                table: "PurchaseLandedCostLine",
                columns: new[] { "TenantId", "ExpenseAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PurchaseReturn_Account_TenantId_CogsAccountId",
                table: "PurchaseReturn",
                columns: new[] { "TenantId", "CogsAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PurchaseReturn_Account_TenantId_InventoryAccountId",
                table: "PurchaseReturn",
                columns: new[] { "TenantId", "InventoryAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PurchaseReturn_Account_TenantId_RevenueAccountId",
                table: "PurchaseReturn",
                columns: new[] { "TenantId", "RevenueAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PurchaseReturn_Account_TenantId_SettlementAccountId",
                table: "PurchaseReturn",
                columns: new[] { "TenantId", "SettlementAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PurchaseReturnItem_Account_TenantId_RevenueAccountId",
                table: "PurchaseReturnItem",
                columns: new[] { "TenantId", "RevenueAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RentalChargeType_Account_TenantId_RevenueAccountId",
                table: "RentalChargeType",
                columns: new[] { "TenantId", "RevenueAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesInvoice_Account_TenantId_CogsAccountId",
                table: "SalesInvoice",
                columns: new[] { "TenantId", "CogsAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesInvoice_Account_TenantId_InventoryAccountId",
                table: "SalesInvoice",
                columns: new[] { "TenantId", "InventoryAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesInvoice_Account_TenantId_RevenueAccountId",
                table: "SalesInvoice",
                columns: new[] { "TenantId", "RevenueAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesInvoice_Account_TenantId_SettlementAccountId",
                table: "SalesInvoice",
                columns: new[] { "TenantId", "SettlementAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesInvoiceItem_Account_TenantId_RevenueAccountId",
                table: "SalesInvoiceItem",
                columns: new[] { "TenantId", "RevenueAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesReturn_Account_TenantId_CogsAccountId",
                table: "SalesReturn",
                columns: new[] { "TenantId", "CogsAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesReturn_Account_TenantId_InventoryAccountId",
                table: "SalesReturn",
                columns: new[] { "TenantId", "InventoryAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesReturn_Account_TenantId_RevenueAccountId",
                table: "SalesReturn",
                columns: new[] { "TenantId", "RevenueAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesReturn_Account_TenantId_SettlementAccountId",
                table: "SalesReturn",
                columns: new[] { "TenantId", "SettlementAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesReturnItem_Account_TenantId_RevenueAccountId",
                table: "SalesReturnItem",
                columns: new[] { "TenantId", "RevenueAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SiteRentalAccrualMovement_Account_TenantId_AccountId",
                table: "SiteRentalAccrualMovement",
                columns: new[] { "TenantId", "AccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_StockMovement_Account_TenantId_CounterAccountId",
                table: "StockMovement",
                columns: new[] { "TenantId", "CounterAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Supplier_Account_TenantId_AccountId",
                table: "Supplier",
                columns: new[] { "TenantId", "AccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TammWalletTransaction_Account_TenantId_TreasuryAccountId",
                table: "TammWalletTransaction",
                columns: new[] { "TenantId", "TreasuryAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Vehicle_Account_TenantId_SiteInventoryAccountId",
                table: "Vehicle",
                columns: new[] { "TenantId", "SiteInventoryAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Voucher_Account_TenantId_PartyAccountId",
                table: "Voucher",
                columns: new[] { "TenantId", "PartyAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Voucher_Account_TenantId_TreasuryAccountId",
                table: "Voucher",
                columns: new[] { "TenantId", "TreasuryAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Warehouse_Account_TenantId_CashAccountId",
                table: "Warehouse",
                columns: new[] { "TenantId", "CashAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Warehouse_Account_TenantId_CogsAccountId",
                table: "Warehouse",
                columns: new[] { "TenantId", "CogsAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Warehouse_Account_TenantId_EndingInventoryAccountId",
                table: "Warehouse",
                columns: new[] { "TenantId", "EndingInventoryAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Warehouse_Account_TenantId_InventoryAccountId",
                table: "Warehouse",
                columns: new[] { "TenantId", "InventoryAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Warehouse_Account_TenantId_OpeningInventoryAccountId",
                table: "Warehouse",
                columns: new[] { "TenantId", "OpeningInventoryAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Warehouse_Account_TenantId_SalesAccountId",
                table: "Warehouse",
                columns: new[] { "TenantId", "SalesAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Warehouse_Account_TenantId_ShortageAccountId",
                table: "Warehouse",
                columns: new[] { "TenantId", "ShortageAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Warehouse_Account_TenantId_SurplusAccountId",
                table: "Warehouse",
                columns: new[] { "TenantId", "SurplusAccountId" },
                principalTable: "Account",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Account_Account_TenantId_ParentAccountId",
                table: "Account");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_CogsAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ContractAdvancesPaidAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ContractAdvancesReceivedAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ContractCostOfRevenueAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ContractOtherDeductionsAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ContractPenaltiesExpenseAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ContractPenaltiesIncomeAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ContractRetentionPayableAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ContractRetentionReceivableAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_EndingInventoryAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_InputVatAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_InventoryAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_InventoryIssueAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_InventoryOpeningReceiptAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_InventoryProjectIssueAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_InventoryReceiptAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_InventoryShortageAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_InventorySurplusAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_OpeningInventoryAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_OutputExciseAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_OutputVatAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ProjectAbsorbedCostAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ProjectAccruedRentalAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ProjectEquipmentCostAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ProjectGoodsReceivedNotInvoicedAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ProjectLaborCostAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ProjectMaterialsWipAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_ProjectRentedEquipmentCostAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_PurchaseReturnsAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_PurchasesAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_RentalCompensationIncomeAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_RentalDepositsLiabilityAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_RentalRevenueAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_SalesReturnsAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_SalesRevenueAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_TailoringAbsorbedLaborAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_TailoringAdvancesReceivedAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_TailoringCostOfRevenueAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_TailoringWipAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_WorkshopAbsorbedLaborAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_WorkshopCostOfRevenueAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_WorkshopWarrantyExpenseAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountingSettings_Account_TenantId_WorkshopWipAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_AdditionalChargeLine_Account_TenantId_PaymentAccountId",
                table: "AdditionalChargeLine");

            migrationBuilder.DropForeignKey(
                name: "FK_BankEntity_Account_TenantId_AccountId",
                table: "BankEntity");

            migrationBuilder.DropForeignKey(
                name: "FK_BankReconciliation_Account_TenantId_AccountId",
                table: "BankReconciliation");

            migrationBuilder.DropForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_AccruedChargesAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_AddOnCostAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_AddOnRevenueAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_CarCogsAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_CarSalesRevenueAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_CustomerDepositsAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_CustomerRechargeAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_ForfeitedDepositsAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_ImportCostsClearingAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_PrepaidExpensesAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_PurchaseCancellationLossAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_SupplierClaimsAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_TammWalletAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_VehicleExpenseAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_VehicleInventoryAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_CarShowroomSettings_Account_TenantId_VehiclesInTransitAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_CommercialContract_Account_TenantId_ReceivableAccountId",
                table: "CommercialContract");

            migrationBuilder.DropForeignKey(
                name: "FK_CommercialContract_Account_TenantId_RevenueAccountId",
                table: "CommercialContract");

            migrationBuilder.DropForeignKey(
                name: "FK_CostingPolicy_Account_TenantId_StandardCostVarianceAccountId",
                table: "CostingPolicy");

            migrationBuilder.DropForeignKey(
                name: "FK_Customer_Account_TenantId_AccountId",
                table: "Customer");

            migrationBuilder.DropForeignKey(
                name: "FK_EmployeeLoan_Account_TenantId_PaymentAccountId",
                table: "EmployeeLoan");

            migrationBuilder.DropForeignKey(
                name: "FK_EquipmentLog_Account_TenantId_CreditAccountId",
                table: "EquipmentLog");

            migrationBuilder.DropForeignKey(
                name: "FK_EquipmentLog_Account_TenantId_ExpenseAccountId",
                table: "EquipmentLog");

            migrationBuilder.DropForeignKey(
                name: "FK_EquipmentMaintenanceOrder_Account_TenantId_CreditAccountId",
                table: "EquipmentMaintenanceOrder");

            migrationBuilder.DropForeignKey(
                name: "FK_EquipmentMaintenanceOrder_Account_TenantId_ExpenseAccountId",
                table: "EquipmentMaintenanceOrder");

            migrationBuilder.DropForeignKey(
                name: "FK_ExpenseType_Account_TenantId_AccountId",
                table: "ExpenseType");

            migrationBuilder.DropForeignKey(
                name: "FK_ImportCostAdvance_Account_TenantId_PaymentAccountId",
                table: "ImportCostAdvance");

            migrationBuilder.DropForeignKey(
                name: "FK_InventoryVoucher_Account_TenantId_CounterAccountId",
                table: "InventoryVoucher");

            migrationBuilder.DropForeignKey(
                name: "FK_InventoryVoucherLine_Account_TenantId_CounterAccountId",
                table: "InventoryVoucherLine");

            migrationBuilder.DropForeignKey(
                name: "FK_Invoice_Account_TenantId_CogsAccountId",
                table: "Invoice");

            migrationBuilder.DropForeignKey(
                name: "FK_Invoice_Account_TenantId_InventoryAccountId",
                table: "Invoice");

            migrationBuilder.DropForeignKey(
                name: "FK_Invoice_Account_TenantId_RevenueAccountId",
                table: "Invoice");

            migrationBuilder.DropForeignKey(
                name: "FK_Invoice_Account_TenantId_SettlementAccountId",
                table: "Invoice");

            migrationBuilder.DropForeignKey(
                name: "FK_InvoiceItem_Account_TenantId_RevenueAccountId",
                table: "InvoiceItem");

            migrationBuilder.DropForeignKey(
                name: "FK_JournalEntryLine_Account_TenantId_AccountId",
                table: "JournalEntryLine");

            migrationBuilder.DropForeignKey(
                name: "FK_PaymentGatewaySettings_Account_TenantId_SettlementAccountId",
                table: "PaymentGatewaySettings");

            migrationBuilder.DropForeignKey(
                name: "FK_PaymentMethodItem_Account_TenantId_LinkedAccountId",
                table: "PaymentMethodItem");

            migrationBuilder.DropForeignKey(
                name: "FK_PosCashMovement_Account_TenantId_CashAccountId",
                table: "PosCashMovement");

            migrationBuilder.DropForeignKey(
                name: "FK_PosCashMovement_Account_TenantId_CounterAccountId",
                table: "PosCashMovement");

            migrationBuilder.DropForeignKey(
                name: "FK_PrepaidExpense_Account_TenantId_PaymentAccountId",
                table: "PrepaidExpense");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductComponent_Account_TenantId_AccountId",
                table: "ProductComponent");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductionOrderLine_Account_TenantId_AccountId",
                table: "ProductionOrderLine");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectMaterialIssue_Account_TenantId_DebitAccountId",
                table: "ProjectMaterialIssue");

            migrationBuilder.DropForeignKey(
                name: "FK_PurchaseExpenseType_Account_TenantId_ExpenseAccountId",
                table: "PurchaseExpenseType");

            migrationBuilder.DropForeignKey(
                name: "FK_PurchaseInvoice_Account_TenantId_CogsAccountId",
                table: "PurchaseInvoice");

            migrationBuilder.DropForeignKey(
                name: "FK_PurchaseInvoice_Account_TenantId_InventoryAccountId",
                table: "PurchaseInvoice");

            migrationBuilder.DropForeignKey(
                name: "FK_PurchaseInvoice_Account_TenantId_RevenueAccountId",
                table: "PurchaseInvoice");

            migrationBuilder.DropForeignKey(
                name: "FK_PurchaseInvoice_Account_TenantId_SettlementAccountId",
                table: "PurchaseInvoice");

            migrationBuilder.DropForeignKey(
                name: "FK_PurchaseInvoiceItem_Account_TenantId_RevenueAccountId",
                table: "PurchaseInvoiceItem");

            migrationBuilder.DropForeignKey(
                name: "FK_PurchaseLandedCost_Account_TenantId_ExpensedAccountId",
                table: "PurchaseLandedCost");

            migrationBuilder.DropForeignKey(
                name: "FK_PurchaseLandedCost_Account_TenantId_PaymentAccountId",
                table: "PurchaseLandedCost");

            migrationBuilder.DropForeignKey(
                name: "FK_PurchaseLandedCostLine_Account_TenantId_ExpenseAccountId",
                table: "PurchaseLandedCostLine");

            migrationBuilder.DropForeignKey(
                name: "FK_PurchaseReturn_Account_TenantId_CogsAccountId",
                table: "PurchaseReturn");

            migrationBuilder.DropForeignKey(
                name: "FK_PurchaseReturn_Account_TenantId_InventoryAccountId",
                table: "PurchaseReturn");

            migrationBuilder.DropForeignKey(
                name: "FK_PurchaseReturn_Account_TenantId_RevenueAccountId",
                table: "PurchaseReturn");

            migrationBuilder.DropForeignKey(
                name: "FK_PurchaseReturn_Account_TenantId_SettlementAccountId",
                table: "PurchaseReturn");

            migrationBuilder.DropForeignKey(
                name: "FK_PurchaseReturnItem_Account_TenantId_RevenueAccountId",
                table: "PurchaseReturnItem");

            migrationBuilder.DropForeignKey(
                name: "FK_RentalChargeType_Account_TenantId_RevenueAccountId",
                table: "RentalChargeType");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesInvoice_Account_TenantId_CogsAccountId",
                table: "SalesInvoice");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesInvoice_Account_TenantId_InventoryAccountId",
                table: "SalesInvoice");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesInvoice_Account_TenantId_RevenueAccountId",
                table: "SalesInvoice");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesInvoice_Account_TenantId_SettlementAccountId",
                table: "SalesInvoice");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesInvoiceItem_Account_TenantId_RevenueAccountId",
                table: "SalesInvoiceItem");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesReturn_Account_TenantId_CogsAccountId",
                table: "SalesReturn");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesReturn_Account_TenantId_InventoryAccountId",
                table: "SalesReturn");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesReturn_Account_TenantId_RevenueAccountId",
                table: "SalesReturn");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesReturn_Account_TenantId_SettlementAccountId",
                table: "SalesReturn");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesReturnItem_Account_TenantId_RevenueAccountId",
                table: "SalesReturnItem");

            migrationBuilder.DropForeignKey(
                name: "FK_SiteRentalAccrualMovement_Account_TenantId_AccountId",
                table: "SiteRentalAccrualMovement");

            migrationBuilder.DropForeignKey(
                name: "FK_StockMovement_Account_TenantId_CounterAccountId",
                table: "StockMovement");

            migrationBuilder.DropForeignKey(
                name: "FK_Supplier_Account_TenantId_AccountId",
                table: "Supplier");

            migrationBuilder.DropForeignKey(
                name: "FK_TammWalletTransaction_Account_TenantId_TreasuryAccountId",
                table: "TammWalletTransaction");

            migrationBuilder.DropForeignKey(
                name: "FK_Vehicle_Account_TenantId_SiteInventoryAccountId",
                table: "Vehicle");

            migrationBuilder.DropForeignKey(
                name: "FK_Voucher_Account_TenantId_PartyAccountId",
                table: "Voucher");

            migrationBuilder.DropForeignKey(
                name: "FK_Voucher_Account_TenantId_TreasuryAccountId",
                table: "Voucher");

            migrationBuilder.DropForeignKey(
                name: "FK_Warehouse_Account_TenantId_CashAccountId",
                table: "Warehouse");

            migrationBuilder.DropForeignKey(
                name: "FK_Warehouse_Account_TenantId_CogsAccountId",
                table: "Warehouse");

            migrationBuilder.DropForeignKey(
                name: "FK_Warehouse_Account_TenantId_EndingInventoryAccountId",
                table: "Warehouse");

            migrationBuilder.DropForeignKey(
                name: "FK_Warehouse_Account_TenantId_InventoryAccountId",
                table: "Warehouse");

            migrationBuilder.DropForeignKey(
                name: "FK_Warehouse_Account_TenantId_OpeningInventoryAccountId",
                table: "Warehouse");

            migrationBuilder.DropForeignKey(
                name: "FK_Warehouse_Account_TenantId_SalesAccountId",
                table: "Warehouse");

            migrationBuilder.DropForeignKey(
                name: "FK_Warehouse_Account_TenantId_ShortageAccountId",
                table: "Warehouse");

            migrationBuilder.DropForeignKey(
                name: "FK_Warehouse_Account_TenantId_SurplusAccountId",
                table: "Warehouse");

            migrationBuilder.DropIndex(
                name: "IX_Warehouse_TenantId_CashAccountId",
                table: "Warehouse");

            migrationBuilder.DropIndex(
                name: "IX_Warehouse_TenantId_CogsAccountId",
                table: "Warehouse");

            migrationBuilder.DropIndex(
                name: "IX_Warehouse_TenantId_EndingInventoryAccountId",
                table: "Warehouse");

            migrationBuilder.DropIndex(
                name: "IX_Warehouse_TenantId_InventoryAccountId",
                table: "Warehouse");

            migrationBuilder.DropIndex(
                name: "IX_Warehouse_TenantId_OpeningInventoryAccountId",
                table: "Warehouse");

            migrationBuilder.DropIndex(
                name: "IX_Warehouse_TenantId_SalesAccountId",
                table: "Warehouse");

            migrationBuilder.DropIndex(
                name: "IX_Warehouse_TenantId_ShortageAccountId",
                table: "Warehouse");

            migrationBuilder.DropIndex(
                name: "IX_Warehouse_TenantId_SurplusAccountId",
                table: "Warehouse");

            migrationBuilder.DropIndex(
                name: "IX_Voucher_TenantId_PartyAccountId",
                table: "Voucher");

            migrationBuilder.DropIndex(
                name: "IX_Voucher_TenantId_TreasuryAccountId",
                table: "Voucher");

            migrationBuilder.DropIndex(
                name: "IX_Vehicle_TenantId_SiteInventoryAccountId",
                table: "Vehicle");

            migrationBuilder.DropIndex(
                name: "IX_TammWalletTransaction_TenantId_TreasuryAccountId",
                table: "TammWalletTransaction");

            migrationBuilder.DropIndex(
                name: "IX_Supplier_TenantId_AccountId",
                table: "Supplier");

            migrationBuilder.DropIndex(
                name: "IX_StockMovement_TenantId_CounterAccountId",
                table: "StockMovement");

            migrationBuilder.DropIndex(
                name: "IX_SiteRentalAccrualMovement_TenantId_AccountId",
                table: "SiteRentalAccrualMovement");

            migrationBuilder.DropIndex(
                name: "IX_SalesReturnItem_TenantId_RevenueAccountId",
                table: "SalesReturnItem");

            migrationBuilder.DropIndex(
                name: "IX_SalesReturn_TenantId_CogsAccountId",
                table: "SalesReturn");

            migrationBuilder.DropIndex(
                name: "IX_SalesReturn_TenantId_InventoryAccountId",
                table: "SalesReturn");

            migrationBuilder.DropIndex(
                name: "IX_SalesReturn_TenantId_RevenueAccountId",
                table: "SalesReturn");

            migrationBuilder.DropIndex(
                name: "IX_SalesReturn_TenantId_SettlementAccountId",
                table: "SalesReturn");

            migrationBuilder.DropIndex(
                name: "IX_SalesInvoiceItem_TenantId_RevenueAccountId",
                table: "SalesInvoiceItem");

            migrationBuilder.DropIndex(
                name: "IX_SalesInvoice_TenantId_CogsAccountId",
                table: "SalesInvoice");

            migrationBuilder.DropIndex(
                name: "IX_SalesInvoice_TenantId_InventoryAccountId",
                table: "SalesInvoice");

            migrationBuilder.DropIndex(
                name: "IX_SalesInvoice_TenantId_RevenueAccountId",
                table: "SalesInvoice");

            migrationBuilder.DropIndex(
                name: "IX_SalesInvoice_TenantId_SettlementAccountId",
                table: "SalesInvoice");

            migrationBuilder.DropIndex(
                name: "IX_RentalChargeType_TenantId_RevenueAccountId",
                table: "RentalChargeType");

            migrationBuilder.DropIndex(
                name: "IX_PurchaseReturnItem_TenantId_RevenueAccountId",
                table: "PurchaseReturnItem");

            migrationBuilder.DropIndex(
                name: "IX_PurchaseReturn_TenantId_CogsAccountId",
                table: "PurchaseReturn");

            migrationBuilder.DropIndex(
                name: "IX_PurchaseReturn_TenantId_InventoryAccountId",
                table: "PurchaseReturn");

            migrationBuilder.DropIndex(
                name: "IX_PurchaseReturn_TenantId_RevenueAccountId",
                table: "PurchaseReturn");

            migrationBuilder.DropIndex(
                name: "IX_PurchaseReturn_TenantId_SettlementAccountId",
                table: "PurchaseReturn");

            migrationBuilder.DropIndex(
                name: "IX_PurchaseLandedCostLine_TenantId_ExpenseAccountId",
                table: "PurchaseLandedCostLine");

            migrationBuilder.DropIndex(
                name: "IX_PurchaseLandedCost_TenantId_ExpensedAccountId",
                table: "PurchaseLandedCost");

            migrationBuilder.DropIndex(
                name: "IX_PurchaseLandedCost_TenantId_PaymentAccountId",
                table: "PurchaseLandedCost");

            migrationBuilder.DropIndex(
                name: "IX_PurchaseInvoiceItem_TenantId_RevenueAccountId",
                table: "PurchaseInvoiceItem");

            migrationBuilder.DropIndex(
                name: "IX_PurchaseInvoice_TenantId_CogsAccountId",
                table: "PurchaseInvoice");

            migrationBuilder.DropIndex(
                name: "IX_PurchaseInvoice_TenantId_InventoryAccountId",
                table: "PurchaseInvoice");

            migrationBuilder.DropIndex(
                name: "IX_PurchaseInvoice_TenantId_RevenueAccountId",
                table: "PurchaseInvoice");

            migrationBuilder.DropIndex(
                name: "IX_PurchaseInvoice_TenantId_SettlementAccountId",
                table: "PurchaseInvoice");

            migrationBuilder.DropIndex(
                name: "IX_PurchaseExpenseType_TenantId_ExpenseAccountId",
                table: "PurchaseExpenseType");

            migrationBuilder.DropIndex(
                name: "IX_ProjectMaterialIssue_TenantId_DebitAccountId",
                table: "ProjectMaterialIssue");

            migrationBuilder.DropIndex(
                name: "IX_ProductionOrderLine_TenantId_AccountId",
                table: "ProductionOrderLine");

            migrationBuilder.DropIndex(
                name: "IX_ProductComponent_TenantId_AccountId",
                table: "ProductComponent");

            migrationBuilder.DropIndex(
                name: "IX_PrepaidExpense_TenantId_PaymentAccountId",
                table: "PrepaidExpense");

            migrationBuilder.DropIndex(
                name: "IX_PosCashMovement_TenantId_CashAccountId",
                table: "PosCashMovement");

            migrationBuilder.DropIndex(
                name: "IX_PosCashMovement_TenantId_CounterAccountId",
                table: "PosCashMovement");

            migrationBuilder.DropIndex(
                name: "IX_PaymentMethodItem_TenantId_LinkedAccountId",
                table: "PaymentMethodItem");

            migrationBuilder.DropIndex(
                name: "IX_PaymentGatewaySettings_TenantId_SettlementAccountId",
                table: "PaymentGatewaySettings");

            migrationBuilder.DropIndex(
                name: "IX_JournalEntryLine_TenantId_AccountId",
                table: "JournalEntryLine");

            migrationBuilder.DropIndex(
                name: "IX_InvoiceItem_TenantId_RevenueAccountId",
                table: "InvoiceItem");

            migrationBuilder.DropIndex(
                name: "IX_Invoice_TenantId_CogsAccountId",
                table: "Invoice");

            migrationBuilder.DropIndex(
                name: "IX_Invoice_TenantId_InventoryAccountId",
                table: "Invoice");

            migrationBuilder.DropIndex(
                name: "IX_Invoice_TenantId_RevenueAccountId",
                table: "Invoice");

            migrationBuilder.DropIndex(
                name: "IX_Invoice_TenantId_SettlementAccountId",
                table: "Invoice");

            migrationBuilder.DropIndex(
                name: "IX_InventoryVoucherLine_TenantId_CounterAccountId",
                table: "InventoryVoucherLine");

            migrationBuilder.DropIndex(
                name: "IX_InventoryVoucher_TenantId_CounterAccountId",
                table: "InventoryVoucher");

            migrationBuilder.DropIndex(
                name: "IX_ImportCostAdvance_TenantId_PaymentAccountId",
                table: "ImportCostAdvance");

            migrationBuilder.DropIndex(
                name: "IX_ExpenseType_TenantId_AccountId",
                table: "ExpenseType");

            migrationBuilder.DropIndex(
                name: "IX_EquipmentMaintenanceOrder_TenantId_CreditAccountId",
                table: "EquipmentMaintenanceOrder");

            migrationBuilder.DropIndex(
                name: "IX_EquipmentMaintenanceOrder_TenantId_ExpenseAccountId",
                table: "EquipmentMaintenanceOrder");

            migrationBuilder.DropIndex(
                name: "IX_EquipmentLog_TenantId_CreditAccountId",
                table: "EquipmentLog");

            migrationBuilder.DropIndex(
                name: "IX_EquipmentLog_TenantId_ExpenseAccountId",
                table: "EquipmentLog");

            migrationBuilder.DropIndex(
                name: "IX_EmployeeLoan_TenantId_PaymentAccountId",
                table: "EmployeeLoan");

            migrationBuilder.DropIndex(
                name: "IX_Customer_TenantId_AccountId",
                table: "Customer");

            migrationBuilder.DropIndex(
                name: "IX_CostingPolicy_TenantId_StandardCostVarianceAccountId",
                table: "CostingPolicy");

            migrationBuilder.DropIndex(
                name: "IX_CommercialContract_TenantId_ReceivableAccountId",
                table: "CommercialContract");

            migrationBuilder.DropIndex(
                name: "IX_CommercialContract_TenantId_RevenueAccountId",
                table: "CommercialContract");

            migrationBuilder.DropIndex(
                name: "IX_CarShowroomSettings_TenantId_AccruedChargesAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropIndex(
                name: "IX_CarShowroomSettings_TenantId_AddOnCostAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropIndex(
                name: "IX_CarShowroomSettings_TenantId_AddOnRevenueAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropIndex(
                name: "IX_CarShowroomSettings_TenantId_CarCogsAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropIndex(
                name: "IX_CarShowroomSettings_TenantId_CarSalesRevenueAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropIndex(
                name: "IX_CarShowroomSettings_TenantId_CustomerDepositsAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropIndex(
                name: "IX_CarShowroomSettings_TenantId_CustomerRechargeAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropIndex(
                name: "IX_CarShowroomSettings_TenantId_ForfeitedDepositsAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropIndex(
                name: "IX_CarShowroomSettings_TenantId_ImportCostsClearingAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropIndex(
                name: "IX_CarShowroomSettings_TenantId_PrepaidExpensesAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropIndex(
                name: "IX_CarShowroomSettings_TenantId_PurchaseCancellationLossAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropIndex(
                name: "IX_CarShowroomSettings_TenantId_SupplierClaimsAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropIndex(
                name: "IX_CarShowroomSettings_TenantId_TammWalletAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropIndex(
                name: "IX_CarShowroomSettings_TenantId_VehicleExpenseAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropIndex(
                name: "IX_CarShowroomSettings_TenantId_VehicleInventoryAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropIndex(
                name: "IX_CarShowroomSettings_TenantId_VehiclesInTransitAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropIndex(
                name: "IX_BankReconciliation_TenantId_AccountId",
                table: "BankReconciliation");

            migrationBuilder.DropIndex(
                name: "IX_BankEntity_TenantId_AccountId",
                table: "BankEntity");

            migrationBuilder.DropIndex(
                name: "IX_AdditionalChargeLine_TenantId_PaymentAccountId",
                table: "AdditionalChargeLine");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_CogsAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_ContractAdvancesPaidAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_ContractAdvancesReceivedAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_ContractCostOfRevenueAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_ContractOtherDeductionsAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_ContractPenaltiesExpenseAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_ContractPenaltiesIncomeAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_ContractRetentionPayableAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_ContractRetentionReceivableAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_EndingInventoryAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_InputVatAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_InventoryAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_InventoryIssueAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_InventoryOpeningReceiptAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_InventoryProjectIssueAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_InventoryReceiptAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_InventoryShortageAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_InventorySurplusAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_OpeningInventoryAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_OutputExciseAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_OutputVatAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_ProjectAbsorbedCostAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_ProjectAccruedRentalAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_ProjectEquipmentCostAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_ProjectGoodsReceivedNotInvoicedAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_ProjectLaborCostAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_ProjectMaterialsWipAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_ProjectRentedEquipmentCostAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_PurchaseReturnsAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_PurchasesAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_RentalCompensationIncomeAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_RentalDepositsLiabilityAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_RentalRevenueAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_SalesReturnsAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_SalesRevenueAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_TailoringAbsorbedLaborAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_TailoringAdvancesReceivedAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_TailoringCostOfRevenueAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_TailoringWipAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_WorkshopAbsorbedLaborAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_WorkshopCostOfRevenueAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_WorkshopWarrantyExpenseAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingSettings_TenantId_WorkshopWipAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Account_TenantId_Id",
                table: "Account");

            migrationBuilder.DropIndex(
                name: "IX_Account_TenantId_ParentAccountId",
                table: "Account");

            migrationBuilder.DropColumn(
                name: "CashAccountId",
                table: "Warehouse");

            migrationBuilder.DropColumn(
                name: "CogsAccountId",
                table: "Warehouse");

            migrationBuilder.DropColumn(
                name: "EndingInventoryAccountId",
                table: "Warehouse");

            migrationBuilder.DropColumn(
                name: "InventoryAccountId",
                table: "Warehouse");

            migrationBuilder.DropColumn(
                name: "OpeningInventoryAccountId",
                table: "Warehouse");

            migrationBuilder.DropColumn(
                name: "SalesAccountId",
                table: "Warehouse");

            migrationBuilder.DropColumn(
                name: "ShortageAccountId",
                table: "Warehouse");

            migrationBuilder.DropColumn(
                name: "SurplusAccountId",
                table: "Warehouse");

            migrationBuilder.DropColumn(
                name: "PartyAccountId",
                table: "Voucher");

            migrationBuilder.DropColumn(
                name: "TreasuryAccountId",
                table: "Voucher");

            migrationBuilder.DropColumn(
                name: "SiteInventoryAccountId",
                table: "Vehicle");

            migrationBuilder.DropColumn(
                name: "TreasuryAccountId",
                table: "TammWalletTransaction");

            migrationBuilder.DropColumn(
                name: "AccountId",
                table: "Supplier");

            migrationBuilder.DropColumn(
                name: "CounterAccountId",
                table: "StockMovement");

            migrationBuilder.DropColumn(
                name: "AccountId",
                table: "SiteRentalAccrualMovement");

            migrationBuilder.DropColumn(
                name: "RevenueAccountId",
                table: "SalesReturnItem");

            migrationBuilder.DropColumn(
                name: "CogsAccountId",
                table: "SalesReturn");

            migrationBuilder.DropColumn(
                name: "InventoryAccountId",
                table: "SalesReturn");

            migrationBuilder.DropColumn(
                name: "RevenueAccountId",
                table: "SalesReturn");

            migrationBuilder.DropColumn(
                name: "SettlementAccountId",
                table: "SalesReturn");

            migrationBuilder.DropColumn(
                name: "RevenueAccountId",
                table: "SalesInvoiceItem");

            migrationBuilder.DropColumn(
                name: "CogsAccountId",
                table: "SalesInvoice");

            migrationBuilder.DropColumn(
                name: "InventoryAccountId",
                table: "SalesInvoice");

            migrationBuilder.DropColumn(
                name: "RevenueAccountId",
                table: "SalesInvoice");

            migrationBuilder.DropColumn(
                name: "SettlementAccountId",
                table: "SalesInvoice");

            migrationBuilder.DropColumn(
                name: "RevenueAccountId",
                table: "RentalChargeType");

            migrationBuilder.DropColumn(
                name: "RevenueAccountId",
                table: "PurchaseReturnItem");

            migrationBuilder.DropColumn(
                name: "CogsAccountId",
                table: "PurchaseReturn");

            migrationBuilder.DropColumn(
                name: "InventoryAccountId",
                table: "PurchaseReturn");

            migrationBuilder.DropColumn(
                name: "RevenueAccountId",
                table: "PurchaseReturn");

            migrationBuilder.DropColumn(
                name: "SettlementAccountId",
                table: "PurchaseReturn");

            migrationBuilder.DropColumn(
                name: "ExpenseAccountId",
                table: "PurchaseLandedCostLine");

            migrationBuilder.DropColumn(
                name: "ExpensedAccountId",
                table: "PurchaseLandedCost");

            migrationBuilder.DropColumn(
                name: "PaymentAccountId",
                table: "PurchaseLandedCost");

            migrationBuilder.DropColumn(
                name: "RevenueAccountId",
                table: "PurchaseInvoiceItem");

            migrationBuilder.DropColumn(
                name: "CogsAccountId",
                table: "PurchaseInvoice");

            migrationBuilder.DropColumn(
                name: "InventoryAccountId",
                table: "PurchaseInvoice");

            migrationBuilder.DropColumn(
                name: "RevenueAccountId",
                table: "PurchaseInvoice");

            migrationBuilder.DropColumn(
                name: "SettlementAccountId",
                table: "PurchaseInvoice");

            migrationBuilder.DropColumn(
                name: "ExpenseAccountId",
                table: "PurchaseExpenseType");

            migrationBuilder.DropColumn(
                name: "DebitAccountId",
                table: "ProjectMaterialIssue");

            migrationBuilder.DropColumn(
                name: "AccountId",
                table: "ProductionOrderLine");

            migrationBuilder.DropColumn(
                name: "AccountId",
                table: "ProductComponent");

            migrationBuilder.DropColumn(
                name: "PaymentAccountId",
                table: "PrepaidExpense");

            migrationBuilder.DropColumn(
                name: "CashAccountId",
                table: "PosCashMovement");

            migrationBuilder.DropColumn(
                name: "CounterAccountId",
                table: "PosCashMovement");

            migrationBuilder.DropColumn(
                name: "LinkedAccountId",
                table: "PaymentMethodItem");

            migrationBuilder.DropColumn(
                name: "SettlementAccountId",
                table: "PaymentGatewaySettings");

            migrationBuilder.DropColumn(
                name: "AccountId",
                table: "JournalEntryLine");

            migrationBuilder.DropColumn(
                name: "RevenueAccountId",
                table: "InvoiceItem");

            migrationBuilder.DropColumn(
                name: "CogsAccountId",
                table: "Invoice");

            migrationBuilder.DropColumn(
                name: "InventoryAccountId",
                table: "Invoice");

            migrationBuilder.DropColumn(
                name: "RevenueAccountId",
                table: "Invoice");

            migrationBuilder.DropColumn(
                name: "SettlementAccountId",
                table: "Invoice");

            migrationBuilder.DropColumn(
                name: "CounterAccountId",
                table: "InventoryVoucherLine");

            migrationBuilder.DropColumn(
                name: "CounterAccountId",
                table: "InventoryVoucher");

            migrationBuilder.DropColumn(
                name: "PaymentAccountId",
                table: "ImportCostAdvance");

            migrationBuilder.DropColumn(
                name: "AccountId",
                table: "ExpenseType");

            migrationBuilder.DropColumn(
                name: "CreditAccountId",
                table: "EquipmentMaintenanceOrder");

            migrationBuilder.DropColumn(
                name: "ExpenseAccountId",
                table: "EquipmentMaintenanceOrder");

            migrationBuilder.DropColumn(
                name: "CreditAccountId",
                table: "EquipmentLog");

            migrationBuilder.DropColumn(
                name: "ExpenseAccountId",
                table: "EquipmentLog");

            migrationBuilder.DropColumn(
                name: "PaymentAccountId",
                table: "EmployeeLoan");

            migrationBuilder.DropColumn(
                name: "AccountId",
                table: "Customer");

            migrationBuilder.DropColumn(
                name: "StandardCostVarianceAccountId",
                table: "CostingPolicy");

            migrationBuilder.DropColumn(
                name: "ReceivableAccountId",
                table: "CommercialContract");

            migrationBuilder.DropColumn(
                name: "RevenueAccountId",
                table: "CommercialContract");

            migrationBuilder.DropColumn(
                name: "AccruedChargesAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropColumn(
                name: "AddOnCostAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropColumn(
                name: "AddOnRevenueAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropColumn(
                name: "CarCogsAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropColumn(
                name: "CarSalesRevenueAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropColumn(
                name: "CustomerDepositsAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropColumn(
                name: "CustomerRechargeAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropColumn(
                name: "ForfeitedDepositsAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropColumn(
                name: "ImportCostsClearingAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropColumn(
                name: "PrepaidExpensesAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropColumn(
                name: "PurchaseCancellationLossAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropColumn(
                name: "SupplierClaimsAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropColumn(
                name: "TammWalletAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropColumn(
                name: "VehicleExpenseAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropColumn(
                name: "VehicleInventoryAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropColumn(
                name: "VehiclesInTransitAccountId",
                table: "CarShowroomSettings");

            migrationBuilder.DropColumn(
                name: "AccountId",
                table: "BankReconciliation");

            migrationBuilder.DropColumn(
                name: "AccountId",
                table: "BankEntity");

            migrationBuilder.DropColumn(
                name: "PaymentAccountId",
                table: "AdditionalChargeLine");

            migrationBuilder.DropColumn(
                name: "CogsAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "ContractAdvancesPaidAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "ContractAdvancesReceivedAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "ContractCostOfRevenueAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "ContractOtherDeductionsAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "ContractPenaltiesExpenseAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "ContractPenaltiesIncomeAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "ContractRetentionPayableAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "ContractRetentionReceivableAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "EndingInventoryAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "InputVatAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "InventoryAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "InventoryIssueAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "InventoryOpeningReceiptAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "InventoryProjectIssueAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "InventoryReceiptAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "InventoryShortageAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "InventorySurplusAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "OpeningInventoryAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "OutputExciseAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "OutputVatAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "ProjectAbsorbedCostAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "ProjectAccruedRentalAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "ProjectEquipmentCostAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "ProjectGoodsReceivedNotInvoicedAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "ProjectLaborCostAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "ProjectMaterialsWipAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "ProjectRentedEquipmentCostAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "PurchaseReturnsAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "PurchasesAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "RentalCompensationIncomeAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "RentalDepositsLiabilityAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "RentalRevenueAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "SalesReturnsAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "SalesRevenueAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "TailoringAbsorbedLaborAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "TailoringAdvancesReceivedAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "TailoringCostOfRevenueAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "TailoringWipAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "WorkshopAbsorbedLaborAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "WorkshopCostOfRevenueAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "WorkshopWarrantyExpenseAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "WorkshopWipAccountId",
                table: "AccountingSettings");

            migrationBuilder.DropColumn(
                name: "ParentAccountId",
                table: "Account");
        }
    }
}
