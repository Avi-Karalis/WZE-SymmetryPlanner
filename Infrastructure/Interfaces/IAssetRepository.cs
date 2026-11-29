using Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace Infrastructure.Interfaces {
    public interface IAssetRepository : IGenericRepository<Asset> {
        Task<IEnumerable<Asset>> GetAllVisibleAsync(bool includeTesting);
        Task<Asset?> GetVisibleByIdAsync(Guid id, bool includeTesting);
        Task<IEnumerable<Asset>> GetAllByFactionAsync(string faction, bool includeTesting);
    }
}
