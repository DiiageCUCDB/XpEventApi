using Microsoft.EntityFrameworkCore;

namespace DevFest.Infrastructure.Data;

internal static class DbContextExtensions
{
    /// <summary>Marks a new entity for insertion; tracked entities are left to change detection.</summary>
    public static void AddIfDetached<TEntity>(this DbContext db, TEntity entity) where TEntity : class
    {
        if (db.Entry(entity).State == EntityState.Detached) db.Add(entity);
    }
}
