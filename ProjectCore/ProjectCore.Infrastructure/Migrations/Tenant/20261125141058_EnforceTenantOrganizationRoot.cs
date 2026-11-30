using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProjectCore.Infrastructure.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class EnforceTenantOrganizationRoot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserRoles_Roles_TenantId_RoleId",
                table: "UserRoles");

            migrationBuilder.CreateIndex(
                name: "IX_Organizations_TenantId",
                table: "Organizations",
                column: "TenantId",
                unique: true,
                filter: "[ParentId] IS NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_UserRoles_Roles_TenantId_RoleId",
                table: "UserRoles",
                columns: new[] { "TenantId", "RoleId" },
                principalTable: "Roles",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserRoles_Roles_TenantId_RoleId",
                table: "UserRoles");

            migrationBuilder.DropIndex(
                name: "IX_Organizations_TenantId",
                table: "Organizations");

            migrationBuilder.AddForeignKey(
                name: "FK_UserRoles_Roles_TenantId_RoleId",
                table: "UserRoles",
                columns: new[] { "TenantId", "RoleId" },
                principalTable: "Roles",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Cascade);
        }
    }
}
