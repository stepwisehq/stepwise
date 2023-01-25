using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StepWise.Data;

namespace stepwise.Controllers;

[Route("api/[controller]")]
[ApiController]
public class RunbookController : ControllerBase
{
    private readonly StepWiseDbContext _context;

    public RunbookController(StepWiseDbContext context)
    {
        _context = context;
    }

    // GET: api/Runbook
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Runbook>>> GetRunbook()
    {
        return await _context.Runbooks.ToListAsync();
    }

    // GET: api/Runbook/5
    [HttpGet("{id}")]
    public async Task<ActionResult<Runbook>> GetRunbook(int id)
    {
        var runbook = await _context.Runbooks.FindAsync(id);

        if (runbook == null)
        {
            return NotFound();
        }

        return runbook;
    }

    // PUT: api/Runbook/5
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPut("{id}")]
    public async Task<IActionResult> PutRunbook(int id, Runbook runbook)
    {
        if (id != runbook.RunbookId)
        {
            return BadRequest();
        }

        _context.Entry(runbook).State = EntityState.Modified;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!RunbookExists(id))
            {
                return NotFound();
            }
            else
            {
                throw;
            }
        }

        return NoContent();
    }

    // POST: api/Runbook
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPost]
    public async Task<ActionResult<Runbook>> PostRunbook(Runbook runbook)
    {
        _context.Runbooks.Add(runbook);
        await _context.SaveChangesAsync();

        return CreatedAtAction("GetRunbook", new { id = runbook.RunbookId }, runbook);
    }

    // DELETE: api/Runbook/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteRunbook(int id)
    {
        var runbook = await _context.Runbooks.FindAsync(id);
        if (runbook == null)
        {
            return NotFound();
        }

        _context.Runbooks.Remove(runbook);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private bool RunbookExists(int id)
    {
        return _context.Runbooks.Any(e => e.RunbookId == id);
    }
}

