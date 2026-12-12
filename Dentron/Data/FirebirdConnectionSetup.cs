using FirebirdSql.Data.FirebirdClient;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Dentron.Data
{
    internal static class FirebirdConnectionSetup
    {
        public static string DatabasePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Dentron", "Data", "training.fdb");
        public static string ClientLibraryPath => Path.Combine(
        Path.GetDirectoryName(typeof(FirebirdConnectionSetup).Assembly.Location)!,
        "Firebird",
        "fbclient.dll");
        public static string CreateConnectionString(string databasePath, string clientLibraryPath)
        {
            var builder = new FbConnectionStringBuilder();
            builder.Database = databasePath;
            builder.ServerType = FbServerType.Embedded;
            builder.ClientLibrary = clientLibraryPath;
            builder.UserID = "SYSDBA";

            return builder.ConnectionString;
        }
        public static DbContextOptions<DentronDbContext> CreateDbContextOptions(string databasePath, string clientLibraryPath)
        {
            var connectionSting = CreateConnectionString(databasePath, clientLibraryPath);
            var builder = new DbContextOptionsBuilder<DentronDbContext>();
            builder.UseFirebird(connectionSting);
            return builder.Options;
        }
    }

}
