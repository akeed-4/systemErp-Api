using System;
using ERP.Service.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations
{
    /// <summary>
    /// بند المشروع يحفظ الصنف المختار له (اختياري): البنود القائمة تبقى نصاً حراً بلا صنف.
    /// </summary>
    [DbContext(typeof(ErpDbContext))]
    [Migration("20261201120000_ProjectItemProduct")]
    public partial class ProjectItemProduct : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(name: "ProductId", table: "ProjectItem", type: "uniqueidentifier", nullable: true);
            migrationBuilder.CreateIndex(name: "IX_ProjectItem_ProductId", table: "ProjectItem", column: "ProductId");
            migrationBuilder.AddForeignKey(name: "FK_ProjectItem_Product_ProductId", table: "ProjectItem", column: "ProductId",
                principalTable: "Product", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(name: "FK_ProjectItem_Product_ProductId", table: "ProjectItem");
            migrationBuilder.DropIndex(name: "IX_ProjectItem_ProductId", table: "ProjectItem");
            migrationBuilder.DropColumn(name: "ProductId", table: "ProjectItem");
        }
    }
}
