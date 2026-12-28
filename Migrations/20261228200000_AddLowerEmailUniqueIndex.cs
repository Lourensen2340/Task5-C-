using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Task5.Migrations
{
    /// <inheritdoc />
    public partial class AddLowerEmailUniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // important: unique index, not only a primary key, guarantees e-mail uniqueness.
            // nota bene: LOWER(email) keeps uniqueness even if another source inserts mixed-case values.
            migrationBuilder.Sql("""
                DROP INDEX IF EXISTS ix_users_email_lower;
                CREATE UNIQUE INDEX ix_users_email_lower ON users (LOWER(email));
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP INDEX IF EXISTS ix_users_email_lower;
                CREATE UNIQUE INDEX ix_users_email_lower ON users (email);
                """);
        }
    }
}
