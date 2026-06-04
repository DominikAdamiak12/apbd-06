using HospitalApi.Data;
using HospitalApi.Dtos;
using HospitalApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HospitalApi.Controllers;

[ApiController]
[Route("api/patients")]
public class PatientsController : ControllerBase
{
    private readonly HospitalContext _context;

    public PatientsController(HospitalContext context)
    {
        _context = context;
    }

    // ---------- Zad2 ----------
    // GET /api/patients
    // GET /api/patients?search=an
    [HttpGet]
    public async Task<ActionResult<IEnumerable<PatientGetDto>>> GetPatients([FromQuery] string? search)
    {
        var query = _context.Patients.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search}%";
            query = query.Where(p =>
                EF.Functions.Like(p.FirstName, pattern) ||
                EF.Functions.Like(p.LastName, pattern));
        }

        var patients = await query
            .Select(p => new PatientGetDto
            {
                Pesel = p.Pesel,
                FirstName = p.FirstName,
                LastName = p.LastName,
                Age = p.Age,
                Sex = p.Sex ? "Male" : "Female",
                Admissions = p.Admissions.Select(a => new AdmissionDto
                {
                    Id = a.Id,
                    AdmissionDate = a.AdmissionDate,
                    DischargeDate = a.DischargeDate,
                    Ward = new WardDto
                    {
                        Id = a.Ward.Id,
                        Name = a.Ward.Name,
                        Description = a.Ward.Description
                    }
                }).ToList(),
                BedAssignments = p.BedAssignments.Select(ba => new BedAssignmentDto
                {
                    Id = ba.Id,
                    From = ba.From,
                    To = ba.To,
                    Bed = new BedDto
                    {
                        Id = ba.Bed.Id,
                        BedType = new BedTypeDto
                        {
                            Id = ba.Bed.BedType.Id,
                            Name = ba.Bed.BedType.Name,
                            Description = ba.Bed.BedType.Description
                        },
                        Room = new RoomDto
                        {
                            Id = ba.Bed.Room.Id,
                            HasTv = ba.Bed.Room.HasTv,
                            Ward = new WardDto
                            {
                                Id = ba.Bed.Room.Ward.Id,
                                Name = ba.Bed.Room.Ward.Name,
                                Description = ba.Bed.Room.Ward.Description
                            }
                        }
                    }
                }).ToList()
            })
            .ToListAsync();

        return Ok(patients);
    }

    // ---------- Zad3 ----------
    // POST /api/patients/{pesel}/bedassignments
    [HttpPost("{pesel}/bedassignments")]
    public async Task<IActionResult> AssignBed(string pesel, [FromBody] CreateBedAssignmentDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        // 1. Pacjent musi istnieć
        var patientExists = await _context.Patients.AnyAsync(p => p.Pesel == pesel);
        if (!patientExists)
            return NotFound($"Patient with pesel '{pesel}' was not found.");

        // 2. Walidacja zakresu czasu (jeśli podano To)
        if (dto.To.HasValue && dto.To.Value <= dto.From)
            return BadRequest("'to' must be later than 'from'.");

        // 3. Typ łóżka musi istnieć
        var bedType = await _context.BedTypes
            .FirstOrDefaultAsync(t => t.Name == dto.BedType);
        if (bedType is null)
            return NotFound($"Bed type '{dto.BedType}' was not found.");

        // 4. Oddział musi istnieć
        var ward = await _context.Wards
            .FirstOrDefaultAsync(w => w.Name == dto.Ward);
        if (ward is null)
            return NotFound($"Ward '{dto.Ward}' was not found.");

        // 5. Szukamy wolnego łóżka:
        //    - danego typu,
        //    - w pokoju należącym do danego oddziału,
        //    - bez nakładającego się przypisania w żądanym okresie.
        // Dwa okresy [from, to) i [baFrom, baTo) nakładają się, gdy:
        //    from < baTo  &&  baFrom < to   (null = nieskończoność).
        var requestedFrom = dto.From;
        var requestedTo = dto.To;

        var freeBed = await _context.Beds
            .Where(b => b.BedTypeId == bedType.Id
                        && b.Room.WardId == ward.Id
                        && !b.BedAssignments.Any(ba =>
                            (ba.To == null || ba.To > requestedFrom) &&
                            (requestedTo == null || ba.From < requestedTo)))
            .FirstOrDefaultAsync();

        if (freeBed is null)
            return NotFound(
                $"No free bed of type '{dto.BedType}' in ward '{dto.Ward}' " +
                $"is available for the requested period.");

        // 6. Tworzymy przypisanie
        var assignment = new BedAssignment
        {
            PatientPesel = pesel,
            BedId = freeBed.Id,
            From = requestedFrom,
            To = requestedTo
        };

        _context.BedAssignments.Add(assignment);
        await _context.SaveChangesAsync();

        return Created(
            $"/api/patients/{pesel}/bedassignments/{assignment.Id}",
            new
            {
                assignment.Id,
                assignment.PatientPesel,
                assignment.BedId,
                assignment.From,
                assignment.To
            });
    }
}
