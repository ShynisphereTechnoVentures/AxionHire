using AxiPlus.Application.DTOs.Operations;
using AxiPlus.Application.Interfaces;
using AxiCore.Persistence;
using AxiPlus.Domain.Entities;
using AxiPlus.Domain.Enums;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AxiPlus.Infrastructure.Services;

public class OperationsService : IOperationsService
{
    private readonly AppDbContext _context;
    private readonly AxiCoreDbContext _axiCoreContext;

    /// <summary>
    /// Initializes a new instance of OperationsService.
    /// </summary>
    public OperationsService(
        AppDbContext context,
        AxiCoreDbContext axiCoreContext)
    {
        _context = context;
        _axiCoreContext = axiCoreContext;
    }

    /// <summary>
    /// Retrieves mentor profile for OperationsService.
    /// </summary>
    public async Task<MentorProfileDto?> GetMentorProfileAsync(Guid userId)
    {
        var user = await _axiCoreContext.Users
            .FirstOrDefaultAsync(x => x.Id == userId);

        if (user == null)
        {
            return null;
        }

        var roleName = await GetPrimaryRoleNameAsync(user.Id);
        var profile = await _context.MentorProfiles
            .FirstOrDefaultAsync(x => x.UserId == userId);

        return new MentorProfileDto
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = roleName,
            PhoneNumber = profile?.PhoneNumber ?? string.Empty,
            Address = profile?.Address ?? string.Empty,
            EmergencyContact = profile?.EmergencyContact ?? string.Empty,
            Designation = profile?.Designation ?? roleName,
            JoinedDate = profile?.JoinedDate ?? user.CreatedAt,
            SalarySlips = await GetSalarySlipsAsync(userId)
        };
    }

    /// <summary>
    /// Retrieves salary slips for OperationsService.
    /// </summary>
    public async Task<List<SalarySlipDto>> GetSalarySlipsAsync(Guid userId)
    {
        var slips = await _context.SalarySlips
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.Year)
            .ThenByDescending(x => x.Month)
            .ToListAsync();

        var userNames = await GetUserNamesAsync(slips.Select(x => x.UserId));
        return slips
            .Select(x => MapSalarySlip(x, userNames))
            .ToList();
    }

    /// <summary>
    /// Creates salary slip for OperationsService.
    /// </summary>
    public async Task<SalarySlipDto?> CreateSalarySlipAsync(
        Guid adminUserId,
        CreateSalarySlipDto dto)
    {
        var userExists = await _axiCoreContext.Users.AnyAsync(x => x.Id == dto.UserId);

        if (!userExists ||
            dto.Month < 1 ||
            dto.Month > 12 ||
            dto.Year < 2000 ||
            string.IsNullOrWhiteSpace(dto.FileUrl))
        {
            return null;
        }

        var slip = new SalarySlip
        {
            UserId = dto.UserId,
            Month = dto.Month,
            Year = dto.Year,
            GrossAmount = dto.GrossAmount,
            NetAmount = dto.NetAmount,
            FileUrl = dto.FileUrl.Trim(),
            UploadedByUserId = adminUserId
        };

        _context.SalarySlips.Add(slip);
        await _context.SaveChangesAsync();

        var userNames = await GetUserNamesAsync(new[] { slip.UserId });
        return MapSalarySlip(slip, userNames);
    }

    /// <summary>
    /// Retrieves mentor meeting requests for OperationsService.
    /// </summary>
    public async Task<List<MeetingRequestDto>> GetMentorMeetingRequestsAsync(
        Guid mentorUserId)
    {
        var requests = await _context.MeetingRequests
            .Include(x => x.Student)
            .Include(x => x.Batch)
            .Where(x => x.MentorUserId == mentorUserId)
            .OrderByDescending(x => x.ScheduledAt)
            .ToListAsync();

        return await MapMeetingRequestsAsync(requests);
    }

    /// <summary>
    /// Retrieves student meeting requests for OperationsService.
    /// </summary>
    public async Task<List<MeetingRequestDto>> GetStudentMeetingRequestsAsync(
        Guid studentUserId)
    {
        var student = await _context.Students
            .FirstOrDefaultAsync(x => x.UserId == studentUserId);

        if (student == null)
        {
            return new List<MeetingRequestDto>();
        }

        var requests = await _context.MeetingRequests
            .Include(x => x.Student)
            .Include(x => x.Batch)
            .Where(x => x.StudentId == student.Id)
            .OrderByDescending(x => x.ScheduledAt)
            .ToListAsync();

        return await MapMeetingRequestsAsync(requests);
    }

    /// <summary>
    /// Creates meeting request for OperationsService.
    /// </summary>
    public async Task<MeetingRequestDto?> CreateMeetingRequestAsync(
        Guid mentorUserId,
        CreateMeetingRequestDto dto)
    {
        var batchIds = await GetMentorBatchIdsAsync(mentorUserId);
        var student = await _context.Students
            .FirstOrDefaultAsync(x =>
                x.Id == dto.StudentId &&
                x.BatchId.HasValue &&
                batchIds.Contains(x.BatchId.Value));

        if (student == null || string.IsNullOrWhiteSpace(dto.Reason))
        {
            return null;
        }

        var batchId = student.BatchId.GetValueOrDefault();

        var request = new MeetingRequest
        {
            MentorUserId = mentorUserId,
            StudentId = student.Id,
            BatchId = batchId,
            ScheduledAt = DateTime.SpecifyKind(dto.ScheduledAt, DateTimeKind.Utc),
            MeetingLink = dto.MeetingLink.Trim(),
            Reason = dto.Reason.Trim(),
            Status = MeetingRequestStatus.Pending
        };

        _context.MeetingRequests.Add(request);
        _context.StudentNotifications.Add(new StudentNotification
        {
            StudentId = student.Id,
            Title = "Meeting request",
            Message = dto.Reason.Trim(),
            Type = "MeetingRequest"
        });

        await _context.SaveChangesAsync();

        return await GetMeetingRequestAsync(request.Id);
    }

    /// <summary>
    /// Performs the respond to meeting request operation for OperationsService.
    /// </summary>
    public async Task<MeetingRequestDto?> RespondToMeetingRequestAsync(
        Guid studentUserId,
        Guid meetingRequestId,
        RespondMeetingRequestDto dto)
    {
        var student = await _context.Students
            .FirstOrDefaultAsync(x => x.UserId == studentUserId);

        if (student == null)
        {
            return null;
        }

        var request = await _context.MeetingRequests
            .FirstOrDefaultAsync(x =>
                x.Id == meetingRequestId &&
                x.StudentId == student.Id);

        if (request == null)
        {
            return null;
        }

        request.Status = dto.Status;
        request.StudentResponseNote = dto.StudentResponseNote.Trim();
        request.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return await GetMeetingRequestAsync(request.Id);
    }

    /// <summary>
    /// Updates meeting follow up for OperationsService.
    /// </summary>
    public async Task<MeetingRequestDto?> UpdateMeetingFollowUpAsync(
        Guid mentorUserId,
        Guid meetingRequestId,
        UpdateMeetingFollowUpDto dto)
    {
        var request = await _context.MeetingRequests
            .FirstOrDefaultAsync(x =>
                x.Id == meetingRequestId &&
                x.MentorUserId == mentorUserId);

        if (request == null)
        {
            return null;
        }

        request.Status = dto.Status;
        request.MentorFollowUpNote = dto.MentorFollowUpNote.Trim();
        request.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return await GetMeetingRequestAsync(request.Id);
    }

    /// <summary>
    /// Retrieves student attendance discrepancies for OperationsService.
    /// </summary>
    public async Task<List<AttendanceDiscrepancyDto>>
        GetStudentAttendanceDiscrepanciesAsync(Guid studentUserId)
    {
        var student = await _context.Students
            .FirstOrDefaultAsync(x => x.UserId == studentUserId);

        if (student == null)
        {
            return new List<AttendanceDiscrepancyDto>();
        }

        return await _context.AttendanceDiscrepancies
            .Include(x => x.Student)
            .Include(x => x.Session)
            .Where(x => x.StudentId == student.Id)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => MapAttendanceDiscrepancy(x))
            .ToListAsync();
    }

    /// <summary>
    /// Retrieves mentor attendance discrepancies for OperationsService.
    /// </summary>
    public async Task<List<AttendanceDiscrepancyDto>>
        GetMentorAttendanceDiscrepanciesAsync(Guid mentorUserId)
    {
        var batchIds = await GetMentorBatchIdsAsync(mentorUserId);

        return await _context.AttendanceDiscrepancies
            .Include(x => x.Student)
            .Include(x => x.Session)
            .Where(x =>
                x.Student.BatchId.HasValue &&
                batchIds.Contains(x.Student.BatchId.Value))
            .OrderBy(x => x.Status == AttendanceDiscrepancyStatus.Approved ||
                x.Status == AttendanceDiscrepancyStatus.Rejected)
            .ThenByDescending(x => x.CreatedAt)
            .Select(x => MapAttendanceDiscrepancy(x))
            .ToListAsync();
    }

    /// <summary>
    /// Creates attendance discrepancy for OperationsService.
    /// </summary>
    public async Task<AttendanceDiscrepancyDto?> CreateAttendanceDiscrepancyAsync(
        Guid studentUserId,
        CreateAttendanceDiscrepancyDto dto)
    {
        var student = await _context.Students
            .FirstOrDefaultAsync(x => x.UserId == studentUserId);

        if (student == null)
        {
            return null;
        }

        var session = await _context.Sessions
            .FirstOrDefaultAsync(x =>
                x.Id == dto.SessionId &&
                x.BatchId == student.BatchId);

        if (session == null || string.IsNullOrWhiteSpace(dto.Reason))
        {
            return null;
        }

        var attendance = await _context.Attendances
            .FirstOrDefaultAsync(x =>
                x.SessionId == session.Id &&
                x.StudentId == student.Id);

        var discrepancy = new AttendanceDiscrepancy
        {
            StudentId = student.Id,
            SessionId = session.Id,
            CurrentStatus = attendance?.Status,
            RequestedStatus = dto.RequestedStatus,
            Reason = dto.Reason.Trim(),
            Status = AttendanceDiscrepancyStatus.Open
        };

        _context.AttendanceDiscrepancies.Add(discrepancy);
        await _context.SaveChangesAsync();

        return await GetAttendanceDiscrepancyAsync(discrepancy.Id);
    }

    /// <summary>
    /// Reviews attendance discrepancy for OperationsService.
    /// </summary>
    public async Task<AttendanceDiscrepancyDto?> ReviewAttendanceDiscrepancyAsync(
        Guid mentorUserId,
        Guid discrepancyId,
        ReviewAttendanceDiscrepancyDto dto)
    {
        var batchIds = await GetMentorBatchIdsAsync(mentorUserId);
        var discrepancy = await _context.AttendanceDiscrepancies
            .Include(x => x.Student)
            .FirstOrDefaultAsync(x =>
                x.Id == discrepancyId &&
                x.Student.BatchId.HasValue &&
                batchIds.Contains(x.Student.BatchId.Value));

        if (discrepancy == null)
        {
            return null;
        }

        discrepancy.Status = dto.Status;
        discrepancy.ResolutionNote = dto.ResolutionNote.Trim();
        discrepancy.ReviewedByUserId = mentorUserId;
        discrepancy.UpdatedAt = DateTime.UtcNow;

        if (dto.Status == AttendanceDiscrepancyStatus.Approved)
        {
            var attendance = await _context.Attendances
                .FirstOrDefaultAsync(x =>
                    x.SessionId == discrepancy.SessionId &&
                    x.StudentId == discrepancy.StudentId);

            if (attendance == null)
            {
                attendance = new Attendance
                {
                    SessionId = discrepancy.SessionId,
                    StudentId = discrepancy.StudentId
                };

                _context.Attendances.Add(attendance);
            }

            attendance.Status = discrepancy.RequestedStatus;
            attendance.UpdatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();

        return await GetAttendanceDiscrepancyAsync(discrepancy.Id);
    }

    /// <summary>
    /// Retrieves meeting request for OperationsService.
    /// </summary>
    private async Task<MeetingRequestDto?> GetMeetingRequestAsync(Guid id)
    {
        var request = await _context.MeetingRequests
            .Include(x => x.Student)
            .Include(x => x.Batch)
            .Where(x => x.Id == id)
            .FirstOrDefaultAsync();

        if (request == null)
        {
            return null;
        }

        var mapped = await MapMeetingRequestsAsync(new[] { request });
        return mapped.FirstOrDefault();
    }

    /// <summary>
    /// Retrieves attendance discrepancy for OperationsService.
    /// </summary>
    private async Task<AttendanceDiscrepancyDto?> GetAttendanceDiscrepancyAsync(
        Guid id)
    {
        return await _context.AttendanceDiscrepancies
            .Include(x => x.Student)
            .Include(x => x.Session)
            .Where(x => x.Id == id)
            .Select(x => MapAttendanceDiscrepancy(x))
            .FirstOrDefaultAsync();
    }

    /// <summary>
    /// Retrieves mentor batch ids for OperationsService.
    /// </summary>
    private async Task<List<Guid>> GetMentorBatchIdsAsync(Guid mentorUserId)
    {
        return await _context.Batches
            .Where(x =>
                x.IsActive &&
                (x.MentorId == mentorUserId ||
                 x.AssistantMentorId == mentorUserId))
            .Select(x => x.Id)
            .ToListAsync();
    }

    /// <summary>
    /// Maps salary slip for OperationsService.
    /// </summary>
    private static SalarySlipDto MapSalarySlip(
        SalarySlip slip,
        IReadOnlyDictionary<Guid, string> userNames)
    {
        return new SalarySlipDto
        {
            Id = slip.Id,
            UserId = slip.UserId,
            UserName = userNames.TryGetValue(slip.UserId, out var userName)
                ? userName
                : string.Empty,
            Month = slip.Month,
            Year = slip.Year,
            GrossAmount = slip.GrossAmount,
            NetAmount = slip.NetAmount,
            FileUrl = slip.FileUrl
        };
    }

    /// <summary>
    /// Maps meeting request for OperationsService.
    /// </summary>
    private static MeetingRequestDto MapMeetingRequest(
        MeetingRequest request,
        IReadOnlyDictionary<Guid, string> userNames)
    {
        return new MeetingRequestDto
        {
            Id = request.Id,
            StudentId = request.StudentId,
            StudentName = request.Student.FullName,
            StudentPhoneNumber = request.Student.PhoneNumber,
            MentorUserId = request.MentorUserId,
            MentorName = userNames.TryGetValue(request.MentorUserId, out var mentorName)
                ? mentorName
                : string.Empty,
            BatchName = request.Batch.Name,
            ScheduledAt = request.ScheduledAt,
            MeetingLink = request.MeetingLink,
            Reason = request.Reason,
            Status = request.Status,
            StudentResponseNote = request.StudentResponseNote,
            MentorFollowUpNote = request.MentorFollowUpNote
        };
    }

    /// <summary>
    /// Maps meeting requests for OperationsService.
    /// </summary>
    private async Task<List<MeetingRequestDto>> MapMeetingRequestsAsync(
        IEnumerable<MeetingRequest> requests)
    {
        var requestList = requests.ToList();
        var userNames = await GetUserNamesAsync(requestList.Select(x => x.MentorUserId));

        return requestList
            .Select(x => MapMeetingRequest(x, userNames))
            .ToList();
    }

    /// <summary>
    /// Retrieves user names for OperationsService.
    /// </summary>
    private async Task<Dictionary<Guid, string>> GetUserNamesAsync(
        IEnumerable<Guid> userIds)
    {
        var idSet = userIds.ToHashSet();

        if (idSet.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        return await _axiCoreContext.Users
            .Where(x => idSet.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.FullName);
    }

    /// <summary>
    /// Retrieves primary role name for OperationsService.
    /// </summary>
    private async Task<string> GetPrimaryRoleNameAsync(Guid userId)
    {
        var roles = await _axiCoreContext.UserRoles
            .Include(x => x.Role)
            .Where(x => x.UserId == userId)
            .Select(x => x.Role.Name)
            .ToListAsync();

        return AxiPlusRolePriority.FirstOrDefault(roles.Contains) ??
            roles.FirstOrDefault() ??
            string.Empty;
    }

    private static readonly string[] AxiPlusRolePriority =
    {
        "SuperAdmin",
        "Admin",
        "MainMentor",
        "AssistantMentor",
        "Student",
        "CollegeCoordinator"
    };

    /// <summary>
    /// Maps attendance discrepancy for OperationsService.
    /// </summary>
    private static AttendanceDiscrepancyDto MapAttendanceDiscrepancy(
        AttendanceDiscrepancy discrepancy)
    {
        return new AttendanceDiscrepancyDto
        {
            Id = discrepancy.Id,
            StudentId = discrepancy.StudentId,
            StudentName = discrepancy.Student.FullName,
            SessionId = discrepancy.SessionId,
            SessionTitle = discrepancy.Session.Title,
            CurrentStatus = discrepancy.CurrentStatus,
            RequestedStatus = discrepancy.RequestedStatus,
            Reason = discrepancy.Reason,
            Status = discrepancy.Status,
            ResolutionNote = discrepancy.ResolutionNote
        };
    }
}
