using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations
{
    /// <summary>
    /// تكامل العنوان الوطني (سبل) المركزي — المرحلة 3: إعداد المنصة (التشغيل، موافقة سبل الكتابية، الحد الافتراضي ونسبة التنبيه)،
    /// وإعداد كل منشأة (تفعيلها، حدها الخاص، إيقافها)، واستهلاكها اليومي. تُستعمل في القاعدة المشتركة وحدها (وتُنشأ فارغة في القواعد المستقلة
    /// لأن النموذج واحد). لا مفتاح API ولا بيانات عناوين هنا. صف إعداد المنصة يُنشأ عند أول قراءة (معطّل وبلا موافقة).
    /// </summary>
    [DbContext(typeof(ErpDbContext))]
    [Migration("20261209100000_NationalAddressIntegration")]
    public partial class NationalAddressIntegration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "NationalAddressPlatformSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Enabled = table.Column<bool>(type: "bit", nullable: false),
                    CommercialApprovalConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    ApprovalReference = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ApprovalDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ApprovalNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DefaultMonthlyQuota = table.Column<int>(type: "int", nullable: false),
                    AlertThresholdPercent = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedByName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                },
                constraints: table => table.PrimaryKey("PK_NationalAddressPlatformSettings", x => x.Id));

            migrationBuilder.CreateTable(
                name: "NationalAddressTenantSettings",
                columns: table => new
                {
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Enabled = table.Column<bool>(type: "bit", nullable: false),
                    MonthlyQuota = table.Column<int>(type: "int", nullable: true),
                    Suspended = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                },
                constraints: table => table.PrimaryKey("PK_NationalAddressTenantSettings", x => x.TenantId));

            migrationBuilder.CreateTable(
                name: "NationalAddressUsageDay",
                columns: table => new
                {
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Day = table.Column<DateTime>(type: "date", nullable: false),
                    Requests = table.Column<int>(type: "int", nullable: false),
                    CacheHits = table.Column<int>(type: "int", nullable: false),
                    Failures = table.Column<int>(type: "int", nullable: false),
                    Rejected = table.Column<int>(type: "int", nullable: false),
                    LastAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                },
                constraints: table => table.PrimaryKey("PK_NationalAddressUsageDay", x => new { x.TenantId, x.Day }));

            migrationBuilder.CreateIndex(name: "IX_NationalAddressUsageDay_Day", table: "NationalAddressUsageDay", column: "Day");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "NationalAddressUsageDay");
            migrationBuilder.DropTable(name: "NationalAddressTenantSettings");
            migrationBuilder.DropTable(name: "NationalAddressPlatformSettings");
        }
    }
}
