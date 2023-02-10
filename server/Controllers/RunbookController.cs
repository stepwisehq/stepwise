using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StepWise.Data;
using StepWise.Dto;

namespace StepWise.Controllers;

[Route("api/[controller]")]
[ApiController]
public class RunbookController : ControllerBase {
    private readonly StepWiseDbContext _context;

    public RunbookController(StepWiseDbContext context) {
        _context = context;
    }

    [HttpGet(Name = "RunbookList")]
    public async Task<ActionResult<IEnumerable<RunbookDto>>> GetRunbook() =>
        (await _context.Runbooks.ToListAsync()).Select(r => new RunbookDto {
            Id = r.Id,
            Name = r.Name,
            DocId = r.DocId
        }).ToList();

    [HttpGet("{id}", Name = "RunbookGet")]
    public async Task<ActionResult<RunbookDto>> GetRunbook(int id) {
        var runbook = await _context.Runbooks.FindAsync(id);

        if (runbook == null)
            return NotFound();

        var dto = new RunbookDto {
            Id = runbook.Id,
            Name = runbook.Name,
            DocId = runbook.DocId
        };

        return dto;
    }

    [HttpPut("{id}", Name = "RunbookUpdate")]
    public async Task<IActionResult> PutRunbook(int id, RunbookDto dto) {
        var runbook = new Runbook {
            Id = dto.Id,
            Name = dto.Name
        };

        if (id != runbook.Id) {
            return BadRequest();
        }

        _context.Entry(runbook).State = EntityState.Modified;

        try {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException) {
            if (!RunbookExists(id))
                return NotFound();
            else
                throw;
        }

        return NoContent();
    }

    [HttpPost(Name = "RunbookCreate")]
    public async Task<ActionResult<RunbookDto>> PostRunbook(RunbookCreateDto dto) {

        var runbook = new Runbook {
            Id = 0,
            Name = dto.Name
        };

        _context.Runbooks.Add(runbook);
        await _context.SaveChangesAsync();

        return CreatedAtAction("GetRunbook", new { id = runbook.Id}, runbook);
    }

    [HttpDelete("{id}", Name = "RunbookDelete")]
    public async Task<IActionResult> DeleteRunbook(int id) {
        var runbook = await _context.Runbooks.FindAsync(id);
        if (runbook == null)
            return NotFound();

        _context.Runbooks.Remove(runbook);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private bool RunbookExists(int id) {
        return _context.Runbooks.Any(e => e.Id == id);
    }
}

