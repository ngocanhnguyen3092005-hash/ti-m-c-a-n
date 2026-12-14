using System;
using System.Data;
using System.Data.SqlClient;

namespace EnBubbleTea.Services
{
    internal static class ReceiptTotals
    {
        public static decimal ForAccount(string connectionString, int accountId)
        {
            const string query = @"SELECT COALESCE(SUM(Total), 0)
FROM rot.Receipts
WHERE AccountId = @AccountId;";

            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand(query, connection))
            {
                command.Parameters.Add("@AccountId", SqlDbType.Int).Value = accountId;
                connection.Open();
                return Convert.ToDecimal(command.ExecuteScalar());
            }
        }
    }
}
