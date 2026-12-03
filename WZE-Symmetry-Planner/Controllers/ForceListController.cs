using Application.DTOs;
using Application.Interfaces;
using Application.Services;
using Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace WZE_Symmetry_Planner.Controllers {
    [ApiController]
    [Route("api/force-lists")]
    [Authorize]
    public class ForceListController : ControllerBase {
        private readonly IForceListService _service;
        private readonly IUserService _userService;
        public ForceListController(IForceListService service, IUserService userService) {
            _service = service;
            _userService = userService;
        }

        private bool CanSeeTestingUnits => User.IsInRole("Admin") || User.IsInRole("SuperAdmin") || User.IsInRole("Playtester");

        private Guid CurrentUserId =>
            Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        private async Task<IActionResult?> CheckOwnership(Guid id) {
            var ownerId = await _service.GetOwnerIdAsync(id);
            if (ownerId == null) return NotFound();
            return ownerId == CurrentUserId ? null : Forbid();
        }

        [HttpGet]
        public async Task<IActionResult> GetAll() {
            return Ok(await _service.GetAllAsync(CurrentUserId));
        }

        [HttpGet("factions")]
        public async Task<IActionResult> GetFactions() {
            return Ok(await _service.GetAvailableFactionsAsync(CanSeeTestingUnits));
        }

        [HttpGet("units/{faction}")]
        public async Task<IActionResult> GetUnits(string faction) {
            return Ok(await _service.GetUnitsForFactionAsync(faction, CanSeeTestingUnits));
        }

        [HttpGet("assets/{faction}")]
        public async Task<IActionResult> GetAssets(string faction) {
            return Ok(await _service.GetAssetsForFactionAsync(faction, CanSeeTestingUnits));
        }
        [HttpPost("create")]
        public async Task<IActionResult> Create([FromBody] ForceListCreateDto dto) {
            var userId = CurrentUserId;
            var user = await _userService.GetByIdAsync(userId);
            if (user is null)
                return Unauthorized(new { message = "Authenticated user was not found. Sign out and back in; if this persists, verify that login and force-list requests use the same database." });
            var dtoWithUser = dto with { UserId = userId };
            var id = await _service.CreateForceListAsync(dtoWithUser);
            return Ok(new { ForceListId = id });
        }

        [HttpPut("{id:guid}/sync")]
        public async Task<IActionResult> Sync(Guid id, [FromBody] ForceListSyncDto dto) {
            if (id != dto.Id) return BadRequest(new { message = "Route ID must match the request ID." });
            if (await _userService.GetByIdAsync(CurrentUserId) is null)
                return Unauthorized(new { message = "Authenticated user was not found. Sign out and back in; if this persists, verify that login and force-list requests use the same database." });

            try {
                return Ok(await _service.SyncAsync(dto, CurrentUserId, CanSeeTestingUnits));
            } catch (ForceListSyncConflictException ex) {
                return Conflict(new { message = ex.Message });
            } catch (UnauthorizedAccessException) {
                return Forbid();
            } catch (DbUpdateConcurrencyException) {
                return Conflict(new { message = "The force list changed on another device." });
            } catch (DbUpdateException) {
                return Conflict(new { message = "The force list could not be synchronized. Refresh and retry." });
            } catch (ArgumentException ex) {
                return BadRequest(new { message = ex.Message });
            } catch (KeyNotFoundException ex) {
                return BadRequest(new { message = ex.Message });
            } catch (InvalidOperationException) {
                return BadRequest(new { message = "A selected unit or asset could not be found." });
            }
        }

        [HttpPost("{id}/units")]
        public async Task<IActionResult> AddUnit(Guid id, Guid unitId) {
            var ownershipResult = await CheckOwnership(id);
            if (ownershipResult != null) return ownershipResult;
            try {
                var added = await _service.AddUnitAsync(id, unitId, CanSeeTestingUnits);
                return added ? NoContent() : NotFound();
            } catch (ArgumentException ex) {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("{id}/units/rem")]
        public async Task<IActionResult> RemoveUnit(Guid id, Guid unitId) {
            var ownershipResult = await CheckOwnership(id);
            if (ownershipResult != null) return ownershipResult;
            await _service.RemoveUnitAsync(id, unitId);
            return NoContent();
        }

        [HttpPost("{id}/assets")]
        public async Task<IActionResult> AddAsset(Guid id, Guid assetId) {
            var ownershipResult = await CheckOwnership(id);
            if (ownershipResult != null) return ownershipResult;
            await _service.AddAsset(id, assetId, CanSeeTestingUnits);
            return NoContent();
        }

        [HttpPost("{id}/assets/rem")]
        public async Task<IActionResult> RemoveAsset(Guid id, Guid assetId) {
            var ownershipResult = await CheckOwnership(id);
            if (ownershipResult != null) return ownershipResult;
            await _service.RemoveAsset( id, assetId);
            return NoContent();
        }
        [HttpPost("{id}/validate")]
        public async Task<IActionResult> Validate(Guid id) {
            var ownershipResult = await CheckOwnership(id);
            if (ownershipResult != null) return ownershipResult;
            var (isValid, errors) = await _service.ValidateAsync(id);
            return Ok(new { isValid, errors });
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(Guid id) {
            var result = await _service.GetByIdAsync(id);
            if (result.UserId != CurrentUserId) return Forbid();
            return Ok(result);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid id) {
            var ownerId = await _service.GetOwnerIdAsync(id);
            if (ownerId == null) return NoContent();
            if (ownerId != CurrentUserId) return Forbid();
            await _service.DeleteAsync(id);
            return NoContent();
        }
    }
}
