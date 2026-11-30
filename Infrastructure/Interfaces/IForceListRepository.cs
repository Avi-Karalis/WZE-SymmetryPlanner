using Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Interfaces {
    public interface IForceListRepository : IGenericRepository<ForceList> {
        Task AddAsync(ForceList forceList);
        Task<Allegiance> GetAllegianceAsync(AllegianceType type);
        Task<ForceList> GetByIdWithUnitsAsync(Guid id);
        Task<ForceList?> GetForSyncAsync(Guid id);
        Task<Guid?> GetOwnerIdAsync(Guid id);
        Task<Unit> GetUnitByIdAsync(Guid unitId);
        Task<IEnumerable<ForceList>> GetAllWithUnitsAsync(Guid userId);
        Task<IEnumerable<ForceList>> GetAllDeletedAsync();
    }
}
