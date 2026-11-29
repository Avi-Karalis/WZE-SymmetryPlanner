using Application.Interfaces;
using Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace WebAPI.Controllers {
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class WeaponSpecialAbilityController : ControllerBase {
        private readonly IWeaponSpecialAbilityService _service;

        public WeaponSpecialAbilityController(IWeaponSpecialAbilityService service) {
            _service = service;
        }

        private bool CanSeeTesting => User.IsInRole("Admin") || User.IsInRole("SuperAdmin") || User.IsInRole("Playtester");

        [HttpGet]
        public async Task<IActionResult> GetAll() => Ok(await _service.GetAllVisibleAsync(CanSeeTesting));

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(Guid id) {
            var ability = await _service.GetVisibleByIdAsync(id, CanSeeTesting);
            if (ability == null) return NotFound();
            return Ok(ability);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> Create([FromBody] WeaponSpecialAbilityCreateDto ability) {
            var created = await _service.CreateAsync(ability);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> Delete(Guid id) {
            var result = await _service.DeleteAsync(id);
            return result ? NoContent() : NotFound();
        }

        [HttpPatch("restore/{id}")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> Restore(Guid id) {
            var restored = await _service.RestoreAsync(id);
            return Ok(restored);
        }
    }
}
