using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MyEventos.Infrastructure;

public class MyEventosContextFactory : IDesignTimeDbContextFactory<MyEventosContext>
{
    public MyEventosContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<MyEventosContext>();
        optionsBuilder.UseSqlite(MyEventosContext.BuildConnectionString());
        return new MyEventosContext(optionsBuilder.Options);
    }
}
