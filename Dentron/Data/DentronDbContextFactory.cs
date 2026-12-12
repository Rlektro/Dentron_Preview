using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore.Design;
namespace Dentron.Data
{
    internal class DentronDbContextFactory : IDesignTimeDbContextFactory<DentronDbContext>
    {
        public DentronDbContext CreateDbContext(string[] args)
        {
            var options = FirebirdConnectionSetup.CreateDbContextOptions(FirebirdConnectionSetup.DatabasePath, FirebirdConnectionSetup.ClientLibraryPath);
            return new DentronDbContext(options);
        }
    }
}
