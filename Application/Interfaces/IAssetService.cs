using Application.DTOs;
using Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Interfaces{
    public interface IAssetService : IGenericService<Asset, AssetReadDTO, AssetCreateDTO, AssetUpdateDTO>{
        Task<IEnumerable<AssetReadDTO>> GetAllVisibleAsync(bool includeTesting);
        Task<AssetReadDTO?> GetVisibleByIdAsync(Guid id, bool includeTesting);
        Task<IEnumerable<AssetReadDTO>> GetAllByFactionAsync(string faction, bool includeTesting);
    }
}
