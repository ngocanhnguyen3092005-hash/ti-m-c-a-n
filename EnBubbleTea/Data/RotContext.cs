using System.Configuration;
using System.ComponentModel.DataAnnotations.Schema;
using System.Data.Entity;
using EnBubbleTea.Models;

namespace EnBubbleTea.Data
{
    public sealed class RotContext : DbContext
    {
        private const string NamedConnection = "name=RotStore";

        public RotContext() : this(LocalTeaDatabase.GetConnectionString()) { }

        private RotContext(string connection) : base(connection)
        {
            SqlConnectionString = connection == NamedConnection
                ? ConfigurationManager.ConnectionStrings["RotStore"].ConnectionString
                : connection;
            Configuration.LazyLoadingEnabled = false;
            Configuration.ProxyCreationEnabled = false;
        }

        internal string SqlConnectionString { get; }

        public DbSet<DrinkGroup> DrinkGroups { get; set; }
        public DbSet<Drink> Drinks { get; set; }
        public DbSet<Account> Accounts { get; set; }
        public DbSet<Receipt> Receipts { get; set; }
        public DbSet<ReceiptLine> ReceiptLines { get; set; }

        protected override void OnModelCreating(DbModelBuilder model)
        {
            var groups = model.Entity<DrinkGroup>().ToTable("DrinkGroups", "rot");
            groups.Property(group => group.Id).HasDatabaseGeneratedOption(DatabaseGeneratedOption.None);
            groups.Property(group => group.Name).IsRequired().HasMaxLength(80);

            var drinks = model.Entity<Drink>().ToTable("Drinks", "rot");
            drinks.Property(drink => drink.Id).HasDatabaseGeneratedOption(DatabaseGeneratedOption.None);
            drinks.Property(drink => drink.Name).IsRequired().HasMaxLength(120);
            drinks.Property(drink => drink.Description).IsRequired().HasMaxLength(600);
            drinks.Property(drink => drink.ImagePath).IsRequired().HasMaxLength(180);
            drinks.Property(drink => drink.UnitPrice).HasPrecision(18, 2);
            drinks.HasRequired(drink => drink.Group).WithMany()
                .HasForeignKey(drink => drink.GroupId).WillCascadeOnDelete(false);

            var accounts = model.Entity<Account>().ToTable("Accounts", "rot");
            accounts.Property(account => account.DisplayName).IsRequired().HasMaxLength(100);
            accounts.Property(account => account.Email).IsRequired().HasMaxLength(160);
            accounts.Property(account => account.PasswordSalt).IsRequired().IsFixedLength().HasMaxLength(16);
            accounts.Property(account => account.PasswordHash).IsRequired().IsFixedLength().HasMaxLength(32);

            var receipts = model.Entity<Receipt>().ToTable("Receipts", "rot");
            receipts.Property(receipt => receipt.BuyerName).IsRequired().HasMaxLength(100);
            receipts.Property(receipt => receipt.PlacedUtc).HasColumnType("datetime2").HasPrecision(0);
            receipts.Property(receipt => receipt.Total).HasPrecision(18, 2);
            receipts.HasRequired(receipt => receipt.Account).WithMany()
                .HasForeignKey(receipt => receipt.AccountId).WillCascadeOnDelete(false);

            var lines = model.Entity<ReceiptLine>().ToTable("ReceiptLines", "rot");
            lines.Property(line => line.DrinkName).IsRequired().HasMaxLength(120);
            lines.Property(line => line.UnitPrice).HasPrecision(18, 2);
            lines.HasRequired(line => line.Receipt).WithMany(receipt => receipt.Lines)
                .HasForeignKey(line => line.ReceiptId).WillCascadeOnDelete(false);
            lines.HasRequired(line => line.Drink).WithMany()
                .HasForeignKey(line => line.DrinkId).WillCascadeOnDelete(false);
        }
    }
}
