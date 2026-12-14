using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;

namespace EnBubbleTea.Data
{
    internal static class LocalTeaDatabase
    {
        private const string Catalog = "2311556255";
        private const string SetupResource = "EnBubbleTea.Database.Setup.sql";
        private static readonly string[] LocalServers =
        {
            @"localhost\SQLEXPRESS",
            @"(localdb)\MSSQLLocalDB",
            "localhost"
        };

        private static readonly object Gate = new object();
        private static readonly bool UseAutomaticSetup = AutomaticSetupEnabled();
        private static string selectedConnection;
        private static DateTime retryAfter;

        internal static string GetConnectionString()
        {
            if (!UseAutomaticSetup)
                return "name=RotStore";

            lock (Gate)
            {
                if (selectedConnection != null)
                    return selectedConnection;

                if (DateTime.UtcNow < retryAfter)
                    throw new LocalTeaDatabaseUnavailableException();

                try
                {
                    selectedConnection = FindDatabase();
                    return selectedConnection;
                }
                catch (LocalTeaDatabaseUnavailableException)
                {
                    retryAfter = DateTime.UtcNow.AddSeconds(10);
                    throw;
                }
            }
        }

        private static bool AutomaticSetupEnabled()
        {
            if (!string.Equals(ConfigurationManager.AppSettings["AutoConfigureLocalDatabase"], "true", StringComparison.OrdinalIgnoreCase))
                return false;

            using (var process = Process.GetCurrentProcess())
                return string.Equals(process.ProcessName, "iisexpress", StringComparison.OrdinalIgnoreCase);
        }

        private static string FindDatabase()
        {
            var configured = new SqlConnectionStringBuilder(ConfigurationManager.ConnectionStrings["RotStore"].ConnectionString);
            if (!configured.IntegratedSecurity || !string.Equals(configured.InitialCatalog, Catalog, StringComparison.Ordinal)
                || Array.FindIndex(LocalServers, server => string.Equals(server, configured.DataSource, StringComparison.OrdinalIgnoreCase)) < 0)
                return "name=RotStore";

            // Reuse an existing database on any of the supported local instances before creating one.
            foreach (var server in LocalServers)
            {
                var candidate = ForServer(configured, server);
                if (CanRead(candidate))
                    return candidate.ConnectionString;
            }

            foreach (var server in LocalServers)
            {
                var candidate = ForServer(configured, server);
                if (TrySetUp(candidate) && CanRead(candidate))
                    return candidate.ConnectionString;
            }

            throw new LocalTeaDatabaseUnavailableException();
        }

        private static SqlConnectionStringBuilder ForServer(SqlConnectionStringBuilder configured, string server)
        {
            return new SqlConnectionStringBuilder(configured.ConnectionString)
            {
                DataSource = server,
                ConnectTimeout = 4,
                ConnectRetryCount = 0
            };
        }

        private static bool CanRead(SqlConnectionStringBuilder candidate)
        {
            try
            {
                using (var connection = new SqlConnection(candidate.ConnectionString))
                using (var query = connection.CreateCommand())
                {
                    connection.Open();
                    query.CommandTimeout = 5;
                    query.CommandText = @"SELECT TOP (0) Id FROM rot.DrinkGroups;
SELECT TOP (0) Id FROM rot.Drinks;
SELECT TOP (0) Id FROM rot.Accounts;
SELECT TOP (0) Id FROM rot.Receipts;
SELECT TOP (0) Id FROM rot.ReceiptLines;";
                    query.ExecuteNonQuery();
                }

                return true;
            }
            catch (SqlException ex)
            {
                Trace.TraceWarning("Én Bubble Tea SQL probe on {0}: SQL error {1}.", candidate.DataSource, ex.Number);
                return false;
            }
        }

        private static bool TrySetUp(SqlConnectionStringBuilder candidate)
        {
            var admin = new SqlConnectionStringBuilder(candidate.ConnectionString)
            {
                InitialCatalog = "master",
                Pooling = false
            };

            try
            {
                using (var connection = new SqlConnection(admin.ConnectionString))
                using (var command = connection.CreateCommand())
                using (var stream = typeof(LocalTeaDatabase).Assembly.GetManifestResourceStream(SetupResource))
                using (var script = new StreamReader(stream))
                {
                    connection.Open();
                    command.CommandText = @"DECLARE @result int;
EXEC @result = sys.sp_getapplock @Resource = N'EnBubbleTea:2311556255', @LockMode = 'Exclusive',
    @LockOwner = 'Session', @LockTimeout = 10000;
IF @result < 0 THROW 50004, N'Không lấy được khóa khởi tạo Én Bubble Tea.', 1;";
                    command.ExecuteNonQuery();

                    foreach (var batch in Regex.Split(script.ReadToEnd(), @"^\s*GO[ \t]*\r?$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
                    {
                        if (string.IsNullOrWhiteSpace(batch))
                            continue;
                        command.CommandText = batch;
                        command.ExecuteNonQuery();
                    }
                }

                return true;
            }
            catch (SqlException ex)
            {
                Trace.TraceWarning("Én Bubble Tea SQL setup on {0}: SQL error {1}.", candidate.DataSource, ex.Number);
                return false;
            }
        }
    }

    internal sealed class LocalTeaDatabaseUnavailableException : InvalidOperationException { }
}
