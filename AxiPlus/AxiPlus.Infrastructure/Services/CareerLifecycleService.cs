using AxiPlus.Application.DTOs.CareerLifecycle;
using AxiPlus.Application.Interfaces;
using AxiPlus.Domain.Entities;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
namespace AxiPlus.Infrastructure.Services;
public sealed class CareerLifecycleService(AppDbContext db) : ICareerLifecycleService
{
    /// <summary>
    /// Performs the opportunities operation for CareerLifecycleService.
    /// </summary>
    public async Task<List<OpportunityDto>> OpportunitiesAsync(string kind, CancellationToken ct = default) => kind.Equals("internship", StringComparison.OrdinalIgnoreCase) ? await db.InternshipOpportunities.AsNoTracking().Where(x => x.IsPublished && x.ApplyBy >= DateTime.UtcNow).OrderBy(x => x.ApplyBy).Select(x => new OpportunityDto(x.Id, x.Organization, x.Role, x.Description, x.Location, null, x.ApplyBy, x.IsPublished)).ToListAsync(ct) : await db.PlacementOpportunities.AsNoTracking().Where(x => x.IsPublished && x.ApplyBy >= DateTime.UtcNow).OrderBy(x => x.ApplyBy).Select(x => new OpportunityDto(x.Id, x.Organization, x.Role, x.Description, x.Location, x.Salary, x.ApplyBy, x.IsPublished)).ToListAsync(ct);
    /// <summary>
    /// Saves opportunity for CareerLifecycleService.
    /// </summary>
    public async Task<Guid> SaveOpportunityAsync(string kind, Guid? id, SaveOpportunityDto d, CancellationToken ct = default) { if (d.ApplyBy <= DateTime.UtcNow) throw new ArgumentException("Apply-by date must be in the future."); if (kind.Equals("internship", StringComparison.OrdinalIgnoreCase)) { var x = id.HasValue ? await db.InternshipOpportunities.FindAsync([id.Value], ct) : null; x ??= new InternshipOpportunity(); x.Organization = d.Organization.Trim(); x.Role = d.Role.Trim(); x.Description = d.Description.Trim(); x.Location = d.Location.Trim(); x.ApplyBy = d.ApplyBy; x.IsPublished = d.IsPublished; if (!id.HasValue) db.Add(x); await db.SaveChangesAsync(ct); return x.Id; } else { var x = id.HasValue ? await db.PlacementOpportunities.FindAsync([id.Value], ct) : null; x ??= new PlacementOpportunity(); x.Organization = d.Organization.Trim(); x.Role = d.Role.Trim(); x.Description = d.Description.Trim(); x.Location = d.Location.Trim(); x.Salary = d.Salary; x.ApplyBy = d.ApplyBy; x.IsPublished = d.IsPublished; if (!id.HasValue) db.Add(x); await db.SaveChangesAsync(ct); return x.Id; } }
    /// <summary>
    /// Applies data for CareerLifecycleService.
    /// </summary>
    public async Task<CareerApplicationDto> ApplyAsync(Guid userId, string kind, Guid oid, CancellationToken ct = default) { var sid = await StudentId(userId, ct); if (kind.Equals("internship", StringComparison.OrdinalIgnoreCase)) { var o = await db.InternshipOpportunities.SingleAsync(x => x.Id == oid && x.IsPublished && x.ApplyBy >= DateTime.UtcNow, ct); if (await db.InternshipApplications.AnyAsync(x => x.StudentId == sid && x.InternshipOpportunityId == oid, ct)) throw new InvalidOperationException("Already applied."); var a = new InternshipApplication { StudentId = sid, InternshipOpportunityId = oid }; db.Add(a); await db.SaveChangesAsync(ct); return new(a.Id, "Internship", oid, o.Organization, o.Role, a.Status, a.AppliedAt, a.CompletedAt, a.DeliverablesUrl); } else { var o = await db.PlacementOpportunities.SingleAsync(x => x.Id == oid && x.IsPublished && x.ApplyBy >= DateTime.UtcNow, ct); if (await db.PlacementApplications.AnyAsync(x => x.StudentId == sid && x.PlacementOpportunityId == oid, ct)) throw new InvalidOperationException("Already applied."); var a = new PlacementApplication { StudentId = sid, PlacementOpportunityId = oid }; db.Add(a); await db.SaveChangesAsync(ct); return new(a.Id, "Placement", oid, o.Organization, o.Role, a.Status, a.AppliedAt, a.JoinedAt, a.Notes); } }
    /// <summary>
    /// Performs the my applications operation for CareerLifecycleService.
    /// </summary>
    public async Task<List<CareerApplicationDto>> MyApplicationsAsync(Guid uid, CancellationToken ct = default) { var sid = await StudentId(uid, ct); var i = await db.InternshipApplications.AsNoTracking().Where(x => x.StudentId == sid).Select(x => new CareerApplicationDto(x.Id, "Internship", x.InternshipOpportunityId, x.Opportunity.Organization, x.Opportunity.Role, x.Status, x.AppliedAt, x.CompletedAt, x.DeliverablesUrl)).ToListAsync(ct); var p = await db.PlacementApplications.AsNoTracking().Where(x => x.StudentId == sid).Select(x => new CareerApplicationDto(x.Id, "Placement", x.PlacementOpportunityId, x.Opportunity.Organization, x.Opportunity.Role, x.Status, x.AppliedAt, x.JoinedAt, x.Notes)).ToListAsync(ct); return i.Concat(p).OrderByDescending(x => x.AppliedAt).ToList(); }
    /// <summary>
    /// Updates application for CareerLifecycleService.
    /// </summary>
    public async Task<CareerApplicationDto?> UpdateApplicationAsync(string kind, Guid id, UpdateCareerApplicationDto d, CancellationToken ct = default) { if (kind.Equals("internship", StringComparison.OrdinalIgnoreCase)) { var x = await db.InternshipApplications.Include(x => x.Opportunity).SingleOrDefaultAsync(x => x.Id == id, ct); if (x is null) return null; x.Status = d.Status.Trim(); x.SupervisorName = d.SupervisorName.Trim(); x.SupervisorFeedback = d.Notes.Trim(); x.DeliverablesUrl = d.EvidenceUrl.Trim(); x.StartedAt ??= x.Status == "Started" ? DateTime.UtcNow : null; x.CompletedAt = x.Status == "Completed" ? DateTime.UtcNow : x.CompletedAt; await db.SaveChangesAsync(ct); return new(x.Id, "Internship", x.InternshipOpportunityId, x.Opportunity.Organization, x.Opportunity.Role, x.Status, x.AppliedAt, x.CompletedAt, x.DeliverablesUrl); } else { var x = await db.PlacementApplications.Include(x => x.Opportunity).SingleOrDefaultAsync(x => x.Id == id, ct); if (x is null) return null; x.Status = d.Status.Trim(); x.Notes = d.Notes.Trim(); x.OfferedAt ??= x.Status == "Offered" ? DateTime.UtcNow : null; x.JoinedAt = x.Status == "Joined" ? DateTime.UtcNow : x.JoinedAt; await db.SaveChangesAsync(ct); return new(x.Id, "Placement", x.PlacementOpportunityId, x.Opportunity.Organization, x.Opportunity.Role, x.Status, x.AppliedAt, x.JoinedAt, x.Notes); } }
    /// <summary>
    /// Performs the issue certificate operation for CareerLifecycleService.
    /// </summary>
    public async Task<CertificateDto> IssueCertificateAsync(IssueCertificateDto d, CancellationToken ct = default) { if (!await db.Students.AnyAsync(x => x.Id == d.StudentId, ct)) throw new ArgumentException("Student not found."); var x = new StudentCertificate { StudentId = d.StudentId, Type = d.Type.Trim(), Title = d.Title.Trim(), Issuer = string.IsNullOrWhiteSpace(d.Issuer) ? "Axionora" : d.Issuer.Trim(), ExpiresAt = d.ExpiresAt, EvidenceUrl = d.EvidenceUrl.Trim() }; db.Add(x); await db.SaveChangesAsync(ct); return Map(x); }
    /// <summary>
    /// Performs the my certificates operation for CareerLifecycleService.
    /// </summary>
    public async Task<List<CertificateDto>> MyCertificatesAsync(Guid uid, CancellationToken ct = default) { var sid = await StudentId(uid, ct); return await db.StudentCertificates.AsNoTracking().Where(x => x.StudentId == sid).OrderByDescending(x => x.IssuedAt).Select(x => new CertificateDto(x.Id, x.StudentId, x.Type, x.Title, x.Issuer, x.VerificationCode, x.IssuedAt, x.ExpiresAt, x.EvidenceUrl, x.IsRevoked)).ToListAsync(ct); }
    /// <summary>
    /// Verifies data for CareerLifecycleService.
    /// </summary>
    public async Task<CertificateDto?> VerifyAsync(string code, CancellationToken ct = default) { var x = await db.StudentCertificates.AsNoTracking().SingleOrDefaultAsync(x => x.VerificationCode == code, ct); return x is null ? null : Map(x); }
    /// <summary>
    /// Performs the student id operation for CareerLifecycleService.
    /// </summary>
    private async Task<Guid> StudentId(Guid uid, CancellationToken ct) => await db.Students.Where(x => x.UserId == uid).Select(x => x.Id).SingleAsync(ct); /// <summary>
                                                                                                                                                           /// Maps data for CareerLifecycleService.
                                                                                                                                                           /// </summary>
    private static CertificateDto Map(StudentCertificate x) => new(x.Id, x.StudentId, x.Type, x.Title, x.Issuer, x.VerificationCode, x.IssuedAt, x.ExpiresAt, x.EvidenceUrl, x.IsRevoked);
}