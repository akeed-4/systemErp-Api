using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations
{
    /// <summary>
    /// AUD-04: حجز معرّف طلب الإنشاء (ClientRequestId) لكل منشأة ونوع مستند، حتى لا تُنشئ إعادة إرسال الطلب نفسه مستنداً ثانياً.
    /// جدول جديد لا يمس أي جدول قائم.
    /// </summary>
    [DbContext(typeof(ErpDbContext))]
    [Migration("20261208090000_IdempotencyRecords")]
    public partial class IdempotencyRecords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "IdempotencyRecord",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Scope = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Key = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DocumentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IdempotencyRecord", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_IdempotencyRecord_TenantId",
                table: "IdempotencyRecord",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_IdempotencyRecord_TenantId_Scope_Key",
                table: "IdempotencyRecord",
                columns: new[] { "TenantId", "Scope", "Key" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "IdempotencyRecord");
        }
    }
}
