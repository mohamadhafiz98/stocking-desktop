using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Stocking.Api.Migrations
{
    /// <inheritdoc />
    public partial class Baseline : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Baseline migration: schema already exists in database.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Baseline migration: no rollback actions.
        }
    }
}
