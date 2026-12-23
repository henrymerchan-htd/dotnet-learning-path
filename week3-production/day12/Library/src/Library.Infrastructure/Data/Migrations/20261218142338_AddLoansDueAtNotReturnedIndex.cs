using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Library.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddLoansDueAtNotReturnedIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Loans_ReturnedAt",
                table: "Loans");

            migrationBuilder.CreateIndex(
                name: "IX_Loans_DueAt_NotReturned",
                table: "Loans",
                column: "DueAt",
                filter: "[ReturnedAt] IS NULL")
                .Annotation("SqlServer:Include", new[] { "ReturnedAt", "LoanedAt", "BookId", "MemberId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Loans_DueAt_NotReturned",
                table: "Loans");

            migrationBuilder.CreateIndex(
                name: "IX_Loans_ReturnedAt",
                table: "Loans",
                column: "ReturnedAt");
        }
    }
}
