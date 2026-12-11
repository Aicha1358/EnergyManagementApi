using System.Linq.Expressions;
using EnergyManagementApi.Data;
using EnergyManagementApi.DataAccess.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EnergyManagementApi.DataAccess.Concrete
{
    public class GenericRepository<T> : IGenericRepository<T> where T : class
    {
        protected readonly EnergyManagementContext _context;
        protected readonly DbSet<T> _table;

        public GenericRepository(EnergyManagementContext context)
        {
            _context = context;
            _table = context.Set<T>();
        }

        public async Task<IEnumerable<T>> GetAllAsync(CancellationToken cancellationToken = default)
            => await _table.AsNoTracking().ToListAsync(cancellationToken);

        public async Task<T?> GetByIdAsync(object id, CancellationToken cancellationToken = default)
            => await _table.FindAsync(new[] { id }, cancellationToken);

        public virtual async Task<IEnumerable<T>> GetWhere(Expression<Func<T, bool>> predicate, params Expression<Func<T, object?>>[] includes)
            => await ApplyIncludes(includes).Where(predicate).ToListAsync();

        public async Task<T?> GetFirstOrDefaultAsync(Expression<Func<T, bool>> predicate, params Expression<Func<T, object?>>[] includes)
            => await ApplyIncludes(includes).FirstOrDefaultAsync(predicate);

        public async Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
            => await _table.AnyAsync(predicate, cancellationToken);

        public async Task<int> CountAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
            => await _table.CountAsync(predicate, cancellationToken);

        public async Task<T> InsertAsync(T entity, CancellationToken cancellationToken = default)
        {
            await _table.AddAsync(entity, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            return entity;
        }

        public async Task<int> AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default)
        {
            await _table.AddRangeAsync(entities, cancellationToken);
            return await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<T> UpdateAsync(T entity, CancellationToken cancellationToken = default)
        {
            // A tracked entity (loaded by this context) only needs SaveChanges: EF writes just the changed columns.
            // Update() is used for detached entities; it would otherwise mark every loaded navigation as modified too.
            if (_context.Entry(entity).State == EntityState.Detached)
            {
                _table.Update(entity);
            }
            await _context.SaveChangesAsync(cancellationToken);
            return entity;
        }

        public async Task<bool> DeleteAsync(object id, CancellationToken cancellationToken = default)
        {
            var entity = await GetByIdAsync(id, cancellationToken);
            if (entity is null)
            {
                return false;
            }

            _table.Remove(entity);
            return await _context.SaveChangesAsync(cancellationToken) > 0;
        }

        public async Task<int> DeleteRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default)
        {
            _table.RemoveRange(entities);
            return await _context.SaveChangesAsync(cancellationToken);
        }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
            => _context.SaveChangesAsync(cancellationToken);

        private IQueryable<T> ApplyIncludes(IEnumerable<Expression<Func<T, object?>>> includes)
        {
            IQueryable<T> query = _table;
            foreach (var include in includes)
            {
                query = query.Include(include);
            }
            return query;
        }
    }
}
