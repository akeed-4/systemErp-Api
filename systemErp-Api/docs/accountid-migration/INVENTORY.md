# حصر مراجع الحسابات بالرمز

مولَّد في المرحلة 0 من النموذج. المصدر الحي هو `ERP.Service/Data/AccountReferences.cs`؛ الأعمدة الفعلية لكل جدول (TPC: الفواتير وبنودها خمسة جداول لكل أساس) في الهجرة `AccountIdReferences`.

| الكيان | حقل الرمز | حقل المعرّف | النوع | ملفات الخدمات التي تذكر الحقل |
|---|---|---|---|---|
| Account | ParentCode | ParentAccountId | Tree | 27 |
| BankReconciliation | AccountCode | AccountId | Link | 43 |
| JournalEntryLine | AccountCode | AccountId | Snapshot | 43 |
| CommercialContract | RevenueAccountCode | RevenueAccountId | Link | 10 |
| CommercialContract | ReceivableAccountCode | ReceivableAccountId | Link | 0 |
| EquipmentLog | ExpenseAccountCode | ExpenseAccountId | Link | 6 |
| EquipmentLog | CreditAccountCode | CreditAccountId | Link | 2 |
| EquipmentMaintenanceOrder | ExpenseAccountCode | ExpenseAccountId | Link | 6 |
| EquipmentMaintenanceOrder | CreditAccountCode | CreditAccountId | Link | 2 |
| ProjectMaterialIssue | DebitAccountCode | DebitAccountId | Link | 4 |
| SiteRentalAccrualMovement | AccountCode | AccountId | Link | 43 |
| EmployeeLoan | PaymentAccountCode | PaymentAccountId | Link | 6 |
| AccountingSettings | InventoryAccountCode | InventoryAccountId | Link | 21 |
| AccountingSettings | CogsAccountCode | CogsAccountId | Link | 10 |
| AccountingSettings | InventoryShortageAccountCode | InventoryShortageAccountId | Link | 3 |
| AccountingSettings | InventorySurplusAccountCode | InventorySurplusAccountId | Link | 3 |
| AccountingSettings | InventoryIssueAccountCode | InventoryIssueAccountId | Link | 3 |
| AccountingSettings | InventoryReceiptAccountCode | InventoryReceiptAccountId | Link | 3 |
| AccountingSettings | InventoryProjectIssueAccountCode | InventoryProjectIssueAccountId | Link | 3 |
| AccountingSettings | InventoryOpeningReceiptAccountCode | InventoryOpeningReceiptAccountId | Link | 3 |
| AccountingSettings | PurchasesAccountCode | PurchasesAccountId | Link | 5 |
| AccountingSettings | PurchaseReturnsAccountCode | PurchaseReturnsAccountId | Link | 5 |
| AccountingSettings | OpeningInventoryAccountCode | OpeningInventoryAccountId | Link | 8 |
| AccountingSettings | EndingInventoryAccountCode | EndingInventoryAccountId | Link | 7 |
| AccountingSettings | SalesRevenueAccountCode | SalesRevenueAccountId | Link | 2 |
| AccountingSettings | SalesReturnsAccountCode | SalesReturnsAccountId | Link | 3 |
| AccountingSettings | OutputVatAccountCode | OutputVatAccountId | Link | 2 |
| AccountingSettings | InputVatAccountCode | InputVatAccountId | Link | 2 |
| AccountingSettings | OutputExciseAccountCode | OutputExciseAccountId | Link | 2 |
| AccountingSettings | ContractAdvancesReceivedAccountCode | ContractAdvancesReceivedAccountId | Link | 4 |
| AccountingSettings | ContractAdvancesPaidAccountCode | ContractAdvancesPaidAccountId | Link | 4 |
| AccountingSettings | ContractRetentionReceivableAccountCode | ContractRetentionReceivableAccountId | Link | 4 |
| AccountingSettings | ContractRetentionPayableAccountCode | ContractRetentionPayableAccountId | Link | 4 |
| AccountingSettings | ContractPenaltiesExpenseAccountCode | ContractPenaltiesExpenseAccountId | Link | 5 |
| AccountingSettings | ContractPenaltiesIncomeAccountCode | ContractPenaltiesIncomeAccountId | Link | 4 |
| AccountingSettings | ContractOtherDeductionsAccountCode | ContractOtherDeductionsAccountId | Link | 5 |
| AccountingSettings | ProjectMaterialsWipAccountCode | ProjectMaterialsWipAccountId | Link | 6 |
| AccountingSettings | ContractCostOfRevenueAccountCode | ContractCostOfRevenueAccountId | Link | 5 |
| AccountingSettings | ProjectLaborCostAccountCode | ProjectLaborCostAccountId | Link | 5 |
| AccountingSettings | ProjectEquipmentCostAccountCode | ProjectEquipmentCostAccountId | Link | 7 |
| AccountingSettings | ProjectAbsorbedCostAccountCode | ProjectAbsorbedCostAccountId | Link | 5 |
| AccountingSettings | ProjectRentedEquipmentCostAccountCode | ProjectRentedEquipmentCostAccountId | Link | 4 |
| AccountingSettings | ProjectAccruedRentalAccountCode | ProjectAccruedRentalAccountId | Link | 4 |
| AccountingSettings | ProjectGoodsReceivedNotInvoicedAccountCode | ProjectGoodsReceivedNotInvoicedAccountId | Link | 5 |
| AccountingSettings | WorkshopWipAccountCode | WorkshopWipAccountId | Link | 5 |
| AccountingSettings | WorkshopAbsorbedLaborAccountCode | WorkshopAbsorbedLaborAccountId | Link | 4 |
| AccountingSettings | WorkshopCostOfRevenueAccountCode | WorkshopCostOfRevenueAccountId | Link | 4 |
| AccountingSettings | WorkshopWarrantyExpenseAccountCode | WorkshopWarrantyExpenseAccountId | Link | 4 |
| AccountingSettings | RentalRevenueAccountCode | RentalRevenueAccountId | Link | 4 |
| AccountingSettings | RentalCompensationIncomeAccountCode | RentalCompensationIncomeAccountId | Link | 4 |
| AccountingSettings | RentalDepositsLiabilityAccountCode | RentalDepositsLiabilityAccountId | Link | 4 |
| AccountingSettings | TailoringWipAccountCode | TailoringWipAccountId | Link | 5 |
| AccountingSettings | TailoringAbsorbedLaborAccountCode | TailoringAbsorbedLaborAccountId | Link | 4 |
| AccountingSettings | TailoringCostOfRevenueAccountCode | TailoringCostOfRevenueAccountId | Link | 4 |
| AccountingSettings | TailoringAdvancesReceivedAccountCode | TailoringAdvancesReceivedAccountId | Link | 5 |
| PurchaseExpenseType | ExpenseAccountCode | ExpenseAccountId | Link | 6 |
| PurchaseLandedCost | PaymentAccountCode | PaymentAccountId | Link | 6 |
| PurchaseLandedCost | ExpensedAccountCode | ExpensedAccountId | Link | 1 |
| PurchaseLandedCostLine | ExpenseAccountCode | ExpenseAccountId | Link | 6 |
| RentalChargeType | RevenueAccountCode | RevenueAccountId | Link | 10 |
| InvoiceBase | RevenueAccountCode | RevenueAccountId | Link | 10 |
| InvoiceBase | InventoryAccountCode | InventoryAccountId | Link | 21 |
| InvoiceBase | CogsAccountCode | CogsAccountId | Link | 10 |
| InvoiceBase | SettlementAccountCode | SettlementAccountId | Link | 3 |
| InvoiceItemBase | RevenueAccountCode | RevenueAccountId | Link | 10 |
| Voucher | PartyAccountCode | PartyAccountId | Link | 7 |
| Voucher | TreasuryAccountCode | TreasuryAccountId | Link | 8 |
| AdditionalChargeLine | PaymentAccountCode | PaymentAccountId | Link | 6 |
| ExpenseType | AccountCode | AccountId | Link | 43 |
| ImportCostAdvance | PaymentAccountCode | PaymentAccountId | Link | 6 |
| PrepaidExpense | PaymentAccountCode | PaymentAccountId | Link | 6 |
| CarShowroomSettings | VehicleInventoryAccount | VehicleInventoryAccountId | Link | 7 |
| CarShowroomSettings | VehiclesInTransitAccount | VehiclesInTransitAccountId | Link | 2 |
| CarShowroomSettings | CarSalesRevenueAccount | CarSalesRevenueAccountId | Link | 3 |
| CarShowroomSettings | CarCogsAccount | CarCogsAccountId | Link | 3 |
| CarShowroomSettings | AccruedChargesAccount | AccruedChargesAccountId | Link | 3 |
| CarShowroomSettings | TammWalletAccount | TammWalletAccountId | Link | 2 |
| CarShowroomSettings | CustomerRechargeAccount | CustomerRechargeAccountId | Link | 3 |
| CarShowroomSettings | AddOnRevenueAccount | AddOnRevenueAccountId | Link | 2 |
| CarShowroomSettings | AddOnCostAccount | AddOnCostAccountId | Link | 1 |
| CarShowroomSettings | VehicleExpenseAccount | VehicleExpenseAccountId | Link | 4 |
| CarShowroomSettings | CustomerDepositsAccount | CustomerDepositsAccountId | Link | 4 |
| CarShowroomSettings | PrepaidExpensesAccount | PrepaidExpensesAccountId | Link | 2 |
| CarShowroomSettings | PurchaseCancellationLossAccount | PurchaseCancellationLossAccountId | Link | 2 |
| CarShowroomSettings | SupplierClaimsAccount | SupplierClaimsAccountId | Link | 2 |
| CarShowroomSettings | ForfeitedDepositsAccount | ForfeitedDepositsAccountId | Link | 2 |
| CarShowroomSettings | ImportCostsClearingAccount | ImportCostsClearingAccountId | Link | 2 |
| TammWalletTransaction | TreasuryAccountCode | TreasuryAccountId | Link | 8 |
| Vehicle | SiteInventoryAccountCode | SiteInventoryAccountId | Link | 3 |
| PosCashMovement | CounterAccountCode | CounterAccountId | Link | 3 |
| PosCashMovement | CashAccountCode | CashAccountId | Link | 3 |
| CostingPolicy | StandardCostVarianceAccountCode | StandardCostVarianceAccountId | Link | 7 |
| InventoryVoucher | CounterAccountCode | CounterAccountId | Link | 3 |
| InventoryVoucherLine | CounterAccountCode | CounterAccountId | Link | 3 |
| ProductionOrderLine | AccountCode | AccountId | Link | 43 |
| StockMovement | CounterAccountCode | CounterAccountId | Link | 3 |
| BankEntity | AccountCode | AccountId | Link | 43 |
| Customer | AccountCode | AccountId | Link | 43 |
| PaymentMethodItem | LinkedAccountCode | LinkedAccountId | Link | 6 |
| ProductComponent | AccountCode | AccountId | Link | 43 |
| Supplier | AccountCode | AccountId | Link | 43 |
| Warehouse | InventoryAccountCode | InventoryAccountId | Link | 21 |
| Warehouse | SalesAccountCode | SalesAccountId | Link | 3 |
| Warehouse | CogsAccountCode | CogsAccountId | Link | 10 |
| Warehouse | CashAccountCode | CashAccountId | Link | 3 |
| Warehouse | ShortageAccountCode | ShortageAccountId | Link | 4 |
| Warehouse | SurplusAccountCode | SurplusAccountId | Link | 4 |
| Warehouse | OpeningInventoryAccountCode | OpeningInventoryAccountId | Link | 8 |
| Warehouse | EndingInventoryAccountCode | EndingInventoryAccountId | Link | 7 |

## مستثنى

- `ChartTemplateAccount.ParentCode`: قالب عام على مستوى المنصة، ليس حساب منشأة.
- `BankEntity.AccountNumber`: رقم حساب بنكي (IBAN)، ليس رمز حساب محاسبي.
- حقول الأسماء (`AccountName`، `LinkedAccountName`): لقطات عرض.
- `FixedAsset.*AccountId` و`AccountBinding.AccountId`: بالمعرّف أصلاً.

## الأثر خارج الكيانات (لحظة الحصر)

- ملفات الخدمات التي تستخدم رموز الحسابات: 95
- استخدامات `DefaultAccounts.`: 266 في 46 ملفاً
- تصنيف بالبادئة (`StartsWith` على رمز): 7 ملفاً
