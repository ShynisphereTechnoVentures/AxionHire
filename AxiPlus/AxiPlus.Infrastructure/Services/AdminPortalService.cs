using AxiPlus.Application.DTOs.AdminPortal;
using AxiPlus.Application.Interfaces;
using AxiCore.Identity;
using AxiCore.Persistence;
using AxiPlus.Domain.Entities;
using AxiPlus.Domain.Enums;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AxiPlus.Infrastructure.Services;

public class AdminPortalService : IAdminPortalService
{
    private readonly AppDbContext _context;
    private readonly AxiCoreDbContext _axiCoreContext;

    /// <summary>
    /// Initializes a new instance of AdminPortalService.
    /// </summary>
    public AdminPortalService(
        AppDbContext context,
        AxiCoreDbContext axiCoreContext)
    {
        _context = context;
        _axiCoreContext = axiCoreContext;
    }

    /// <summary>
    /// Retrieves dashboard for AdminPortalService.
    /// </summary>
    public async Task<AdminDashboardDto> GetDashboardAsync()
    {
        var attendanceRecords = await _context.Attendances
            .ToListAsync();

        var attended = attendanceRecords.Count(x =>
            x.Status == AttendanceStatus.Present ||
            x.Status == AttendanceStatus.Late);

        var attendancePercentage = attendanceRecords.Count == 0
            ? 0
            : Math.Round(attended * 100m / attendanceRecords.Count, 2);

        return new AdminDashboardDto
        {
            UserCount = await _axiCoreContext.Users.CountAsync(),
            ActiveUserCount = await _axiCoreContext.Users.CountAsync(x => x.IsActive),
            StudentCount = await _context.Students.CountAsync(),
            MentorCount = await CountUsersInRolesAsync("MainMentor", "AssistantMentor"),
            BatchCount = await _context.Batches.CountAsync(),
            TrackCount = await _context.Tracks.CountAsync(),
            ModuleCount = await _context.Modules.CountAsync(),
            OpenSupportTicketCount = await _context.SupportTickets.CountAsync(x =>
                x.Status != SupportTicketStatus.Resolved),
            PendingSubmissionCount = await _context.AssignmentSubmissions
                .CountAsync(x => x.Status == AssignmentSubmissionStatus.Submitted),
            OpenAttendanceIssueCount = await _context.AttendanceDiscrepancies
                .CountAsync(x =>
                    x.Status == AttendanceDiscrepancyStatus.Open ||
                    x.Status == AttendanceDiscrepancyStatus.InReview),
            PaymentDueCount = await _context.StudentBillingAccounts
                .CountAsync(x =>
                    x.Status == BillingStatus.PaymentDue ||
                    x.Status == BillingStatus.GracePeriod),
            LockedStudentCount = await _context.StudentBillingAccounts
                .CountAsync(x => x.Status == BillingStatus.Locked),
            AttendancePercentage = attendancePercentage
        };
    }

    /// <summary>
    /// Retrieves roles for AdminPortalService.
    /// </summary>
    public async Task<List<AdminRoleDto>> GetRolesAsync()
    {
        await EnsureKnownRolesAsync();

        var knownRoleNames = AxiPlusRoles
            .Select(x => x.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var roles = await _axiCoreContext.Roles
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync();

        return roles
            .Where(x => x.AxiPlusLegacyId.HasValue || knownRoleNames.Contains(x.Name))
            .Select(x => new AdminRoleDto
            {
                Id = x.AxiPlusLegacyId ?? LegacyRoleIdFromName(x.Name),
                Name = x.Name
            })
            .Where(x => x.Id > 0)
            .OrderBy(x => x.Id)
            .ToList();
    }

    /// <summary>
    /// Retrieves users for AdminPortalService.
    /// </summary>
    public async Task<List<AdminUserDto>> GetUsersAsync()
    {
        var users = await _axiCoreContext.Users
            .OrderBy(x => x.FullName)
            .ToListAsync();

        var roles = await GetUserRoleNamesAsync(users.Select(x => x.Id));

        return users
            .Where(x =>
                !roles.TryGetValue(x.Id, out var roleNames) ||
                !roleNames.Contains("Student"))
            .Select(x => MapUser(x, GetPrimaryRoleName(roles, x.Id)))
            .OrderBy(x => x.RoleId)
            .ThenBy(x => x.FullName)
            .ToList();
    }

    /// <summary>
    /// Creates user for AdminPortalService.
    /// </summary>
    public async Task<AdminUserDto?> CreateUserAsync(CreateAdminUserDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();

        if (await _axiCoreContext.Users.AnyAsync(x => x.Email.ToLower() == email))
        {
            return null;
        }

        var roleName = RoleNameFromLegacyId(dto.RoleId);

        if (roleName == "Student")
        {
            return null;
        }

        var role = await EnsureRoleAsync(roleName, LegacyRoleIdFromName(roleName));

        var user = new AxiCoreUser
        {
            Id = Guid.NewGuid(),
            FullName = dto.FullName.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _axiCoreContext.Users.Add(user);
        _axiCoreContext.UserRoles.Add(new AxiCoreUserRole
        {
            UserId = user.Id,
            RoleId = role.Id
        });

        await _axiCoreContext.SaveChangesAsync();

        return MapUser(user, roleName);
    }

    /// <summary>
    /// Updates user status for AdminPortalService.
    /// </summary>
    public async Task<AdminUserDto?> UpdateUserStatusAsync(
        Guid userId,
        UpdateUserStatusDto dto)
    {
        var user = await _axiCoreContext.Users
            .FirstOrDefaultAsync(x => x.Id == userId);

        if (user == null)
        {
            return null;
        }

        user.IsActive = dto.IsActive;
        user.LastLoginAt = dto.IsActive ? user.LastLoginAt : user.LastLoginAt;

        await _axiCoreContext.SaveChangesAsync();

        var roles = await GetUserRoleNamesAsync(new[] { user.Id });
        return MapUser(user, GetPrimaryRoleName(roles, user.Id));
    }

    /// <summary>
    /// Retrieves tracks for AdminPortalService.
    /// </summary>
    public async Task<List<AdminTrackDto>> GetTracksAsync()
    {
        return await _context.Tracks
            .OrderBy(x => x.Priority == 0 ? int.MaxValue : x.Priority)
            .ThenBy(x => x.Name)
            .Select(x => new AdminTrackDto
            {
                Id = x.Id,
                Name = x.Name,
                Level = x.Level,
                Priority = x.Priority,
                TargetJobRoles = x.TargetJobRoles,
                CourseDuration = x.CourseDuration,
                BatchPrefix = x.BatchPrefix,
                IsActive = x.IsActive,
                ModuleCount = x.TrackModules.Count
            })
            .ToListAsync();
    }

    /// <summary>
    /// Creates track for AdminPortalService.
    /// </summary>
    public async Task<AdminTrackDto?> CreateTrackAsync(CreateAdminTrackDto dto)
    {
        var name = dto.Name.Trim();

        if (await _context.Tracks.AnyAsync(x => x.Name.ToLower() == name.ToLower()))
        {
            return null;
        }

        var track = new Track
        {
            Name = name,
            Level = dto.Level.Trim(),
            Priority = dto.Priority,
            TargetJobRoles = dto.TargetJobRoles.Trim(),
            CourseDuration = dto.CourseDuration.Trim(),
            BatchPrefix = dto.BatchPrefix.Trim().ToUpperInvariant(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Tracks.Add(track);

        await _context.SaveChangesAsync();

        return (await GetTracksAsync()).FirstOrDefault(x => x.Id == track.Id);
    }

    /// <summary>
    /// Retrieves batches for AdminPortalService.
    /// </summary>
    public async Task<List<AdminBatchDto>> GetBatchesAsync()
    {
        var batches = await _context.Batches
            .Include(x => x.Track)
            .OrderBy(x => x.Name)
            .ToListAsync();

        var names = await GetUserNamesAsync(
            batches
                .SelectMany(x => new[] { x.MentorId, x.AssistantMentorId })
                .Where(x => x.HasValue)
                .Select(x => x!.Value));

        return batches
            .Select(x => MapBatch(x, names))
            .ToList();
    }

    /// <summary>
    /// Creates batch for AdminPortalService.
    /// </summary>
    public async Task<AdminBatchDto?> CreateBatchAsync(CreateAdminBatchDto dto)
    {
        var track = await _context.Tracks
            .FirstOrDefaultAsync(x => x.Id == dto.TrackId);

        if (track == null)
        {
            return null;
        }

        if (dto.MentorId.HasValue &&
            !await UserHasRoleAsync(dto.MentorId.Value, "MainMentor"))
        {
            return null;
        }

        if (dto.AssistantMentorId.HasValue &&
            !await UserHasRoleAsync(dto.AssistantMentorId.Value, "AssistantMentor"))
        {
            return null;
        }

        var batch = new Batch
        {
            Id = Guid.NewGuid(),
            Name = dto.Name.Trim(),
            BatchNumber = await GetNextBatchNumberAsync(track.Id),
            TrackId = track.Id,
            Level = track.Level,
            Capacity = Math.Max(dto.Capacity, 1),
            CurrentStrength = 0,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            MentorId = dto.MentorId,
            AssistantMentorId = dto.AssistantMentorId
        };

        _context.Batches.Add(batch);

        await _context.SaveChangesAsync();

        return (await GetBatchesAsync()).FirstOrDefault(x => x.Id == batch.Id);
    }

    /// <summary>
    /// Updates batch mentors for AdminPortalService.
    /// </summary>
    public async Task<AdminBatchDto?> UpdateBatchMentorsAsync(
        Guid batchId,
        UpdateAdminBatchMentorsDto dto)
    {
        var batch = await _context.Batches
            .FirstOrDefaultAsync(x => x.Id == batchId);

        if (batch == null)
        {
            return null;
        }

        if (dto.MentorId.HasValue &&
            !await UserHasRoleAsync(dto.MentorId.Value, "MainMentor"))
        {
            return null;
        }

        if (dto.AssistantMentorId.HasValue &&
            !await UserHasRoleAsync(dto.AssistantMentorId.Value, "AssistantMentor"))
        {
            return null;
        }

        batch.MentorId = dto.MentorId;
        batch.AssistantMentorId = dto.AssistantMentorId;

        await _context.SaveChangesAsync();

        return (await GetBatchesAsync()).FirstOrDefault(x => x.Id == batch.Id);
    }

    /// <summary>
    /// Retrieves students for AdminPortalService.
    /// </summary>
    public async Task<List<AdminStudentDto>> GetStudentsAsync()
    {
        var students = await _context.Students
            .Include(x => x.Batch)
            .Include(x => x.Track)
            .Include(x => x.BillingAccount)
            .OrderBy(x => x.Batch == null ? "Pending upgrade" : x.Batch.Name)
            .ThenBy(x => x.FullName)
            .ToListAsync();

        var studentUserIds = students
            .Select(x => x.UserId)
            .ToHashSet();

        var accessRows = await _axiCoreContext.UserProductAccess
            .Where(x =>
                studentUserIds.Contains(x.UserId) &&
                (x.ProductCode == AxiCoreProductCodes.AxiPlus ||
                    x.ProductCode == AxiCoreProductCodes.AxiForge))
            .ToListAsync();

        var result = new List<AdminStudentDto>();

        foreach (var student in students)
        {
            var progress = await _context.StudentModules
                .Where(x => x.StudentId == student.Id)
                .AverageAsync(x => (decimal?)x.ProgressPercentage) ?? 0;

            result.Add(new AdminStudentDto
            {
                Id = student.Id,
                UserId = student.UserId,
                BatchId = student.BatchId ?? Guid.Empty,
                FullName = student.FullName,
                Email = student.Email,
                PhoneNumber = student.PhoneNumber,
                CollegeName = student.CollegeName,
                BatchName = student.Batch?.Name ?? "Pending upgrade",
                TrackName = student.Track.Name,
                JoinedDate = student.JoinedDate,
                ProgressPercentage = Math.Round(progress, 2),
                AttendancePercentage =
                    await GetAttendancePercentageAsync(student.Id),
                BillingStatus = student.BillingAccount?.Status
                    ?? BillingStatus.Trial,
                MonthlyFee = student.BillingAccount?.MonthlyFee ?? 0,
                NextDueDate = student.BillingAccount?.NextDueDate,
                GraceEndsAt = student.BillingAccount?.GraceEndsAt,
                AutoPayEnabled = student.BillingAccount?.AutoPayEnabled ?? false,
                AxiPlusAccessStatus = GetProductAccessStatus(
                    accessRows,
                    student.UserId,
                    AxiCoreProductCodes.AxiPlus),
                AxiForgeAccessStatus = GetProductAccessStatus(
                    accessRows,
                    student.UserId,
                    AxiCoreProductCodes.AxiForge)
            });
        }

        return result;
    }

    /// <summary>
    /// Updates student billing status for AdminPortalService.
    /// </summary>
    public async Task<AdminStudentDto?> UpdateStudentBillingStatusAsync(
        Guid studentId,
        UpdateAdminStudentBillingStatusDto dto)
    {
        var student = await _context.Students
            .Include(x => x.BillingAccount)
            .FirstOrDefaultAsync(x => x.Id == studentId);

        if (student == null)
        {
            return null;
        }

        if (student.BillingAccount == null)
        {
            student.BillingAccount = new StudentBillingAccount
            {
                Id = Guid.NewGuid(),
                StudentId = student.Id,
                MonthlyFee = 0,
                Currency = "INR",
                NextDueDate = DateTime.UtcNow.AddDays(15),
                GraceEndsAt = DateTime.UtcNow.AddDays(30),
                Status = dto.Status,
                CreatedAt = DateTime.UtcNow
            };

            _context.StudentBillingAccounts.Add(student.BillingAccount);
        }
        else
        {
            student.BillingAccount.Status = dto.Status;
            student.BillingAccount.UpdatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();

        return (await GetStudentsAsync()).FirstOrDefault(x => x.Id == studentId);
    }

    /// <summary>
    /// Updates student product access for AdminPortalService.
    /// </summary>
    public async Task<AdminStudentDto?> UpdateStudentProductAccessAsync(
        Guid studentId,
        UpdateAdminStudentProductAccessDto dto)
    {
        var student = await _context.Students
            .Include(x => x.Track)
            .Include(x => x.BillingAccount)
            .FirstOrDefaultAsync(x => x.Id == studentId);

        if (student == null)
        {
            return null;
        }

        await SetProductAccessStatusAsync(
            student.UserId,
            AxiCoreProductCodes.AxiPlus,
            dto.AxiPlusActive);
        await SetProductAccessStatusAsync(
            student.UserId,
            AxiCoreProductCodes.AxiForge,
            dto.AxiForgeActive);

        if (dto.AxiPlusActive)
        {
            await EnsureStudentBatchAsync(student);
            await EnsureStudentTrackModulesAsync(student);
        }
        else
        {
            await LockStudentTrainingModulesAsync(student.Id);
        }

        await _axiCoreContext.SaveChangesAsync();
        await _context.SaveChangesAsync();

        return (await GetStudentsAsync()).FirstOrDefault(x => x.Id == studentId);
    }

    /// <summary>
    /// Retrieves modules for AdminPortalService.
    /// </summary>
    public async Task<List<AdminModuleDto>> GetModulesAsync()
    {
        return await _context.Modules
            .OrderBy(x => x.Order)
            .Select(x => new AdminModuleDto
            {
                Id = x.Id,
                Title = x.Title,
                Description = x.Description,
                Order = x.Order,
                IsActive = x.IsActive,
                IsPublished = x.IsPublished,
                LessonCount = x.Lessons.Count
            })
            .ToListAsync();
    }

    /// <summary>
    /// Creates module for AdminPortalService.
    /// </summary>
    public async Task<AdminModuleDto?> CreateModuleAsync(
        CreateAdminModuleDto dto)
    {
        var module = new Module
        {
            Title = dto.Title.Trim(),
            Description = dto.Description.Trim(),
            Order = dto.Order,
            IsActive = true,
            IsPublished = dto.IsPublished,
            CreatedAt = DateTime.UtcNow
        };

        _context.Modules.Add(module);

        await _context.SaveChangesAsync();

        return (await GetModulesAsync()).FirstOrDefault(x => x.Id == module.Id);
    }

    /// <summary>
    /// Retrieves support tickets for AdminPortalService.
    /// </summary>
    public async Task<List<AdminSupportTicketDto>> GetSupportTicketsAsync()
    {
        return await _context.SupportTickets
            .Include(x => x.Student)
                .ThenInclude(x => x.Batch)
            .OrderBy(x => x.Status == SupportTicketStatus.Resolved)
            .ThenByDescending(x => x.CreatedAt)
            .Select(x => new AdminSupportTicketDto
            {
                Id = x.Id,
                StudentName = x.Student.FullName,
                StudentEmail = x.Student.Email,
                BatchName = x.Student.Batch != null ? x.Student.Batch.Name : string.Empty,
                Subject = x.Subject,
                Message = x.Message,
                Status = x.Status,
                MentorResponse = x.MentorResponse,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync();
    }

    /// <summary>
    /// Retrieves assignment submissions for AdminPortalService.
    /// </summary>
    public async Task<List<AdminAssignmentSubmissionDto>>
        GetAssignmentSubmissionsAsync()
    {
        return await _context.AssignmentSubmissions
            .Include(x => x.Assignment)
                .ThenInclude(x => x.Batch)
            .Include(x => x.Student)
            .OrderBy(x => x.Status == AssignmentSubmissionStatus.Reviewed)
            .ThenByDescending(x => x.SubmittedAt)
            .Select(x => new AdminAssignmentSubmissionDto
            {
                Id = x.Id,
                AssignmentTitle = x.Assignment.Title,
                StudentName = x.Student.FullName,
                StudentEmail = x.Student.Email,
                BatchName = x.Assignment.Batch != null ? x.Assignment.Batch.Name : string.Empty,
                SubmissionLink = x.SubmissionLink,
                Notes = x.Notes,
                Status = x.Status,
                SubmittedAt = x.SubmittedAt,
                Feedback = x.Feedback
            })
            .ToListAsync();
    }

    /// <summary>
    /// Retrieves attendance discrepancies for AdminPortalService.
    /// </summary>
    public async Task<List<AdminAttendanceDiscrepancyDto>>
        GetAttendanceDiscrepanciesAsync()
    {
        return await _context.AttendanceDiscrepancies
            .Include(x => x.Student)
                .ThenInclude(x => x.Batch)
            .Include(x => x.Session)
            .OrderBy(x =>
                x.Status == AttendanceDiscrepancyStatus.Approved ||
                x.Status == AttendanceDiscrepancyStatus.Rejected)
            .ThenByDescending(x => x.CreatedAt)
            .Select(x => new AdminAttendanceDiscrepancyDto
            {
                Id = x.Id,
                StudentName = x.Student.FullName,
                StudentEmail = x.Student.Email,
                BatchName = x.Student.Batch != null ? x.Student.Batch.Name : string.Empty,
                SessionTitle = x.Session.Title,
                CurrentStatus = x.CurrentStatus,
                RequestedStatus = x.RequestedStatus,
                Reason = x.Reason,
                Status = x.Status,
                ResolutionNote = x.ResolutionNote,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync();
    }

    /// <summary>
    /// Retrieves payments for AdminPortalService.
    /// </summary>
    public async Task<List<AdminPaymentDto>> GetPaymentsAsync()
    {
        return await _context.StudentPayments
            .Include(x => x.Student)
                .ThenInclude(x => x.Batch)
            .OrderBy(x => x.Status == PaymentStatus.Paid)
            .ThenBy(x => x.DueDate)
            .Select(x => new AdminPaymentDto
            {
                Id = x.Id,
                StudentName = x.Student.FullName,
                StudentEmail = x.Student.Email,
                BatchName = x.Student.Batch != null ? x.Student.Batch.Name : string.Empty,
                Amount = x.Amount,
                Currency = x.Currency,
                Status = x.Status,
                Method = x.Method,
                ProviderReference = x.ProviderReference,
                DueDate = x.DueDate,
                GraceEndsAt = x.GraceEndsAt,
                PaidAt = x.PaidAt
            })
            .ToListAsync();
    }

    /// <summary>
    /// Retrieves batch billing for AdminPortalService.
    /// </summary>
    public async Task<List<AdminBatchBillingDto>> GetBatchBillingAsync()
    {
        var batches = await _context.Batches
            .Include(x => x.Track)
            .OrderBy(x => x.Name)
            .ToListAsync();

        var students = await _context.Students
            .Include(x => x.BillingAccount)
            .ToListAsync();

        var result = new List<AdminBatchBillingDto>();

        foreach (var batch in batches)
        {
            var batchStudents = students
                .Where(x => x.BatchId == batch.Id)
                .OrderBy(x => x.FullName)
                .ToList();

            var unpaidStudents = batchStudents
                .Where(x => IsUnpaidBillingStatus(x.BillingAccount?.Status))
                .Select(x => new AdminBatchBillingStudentDto
                {
                    StudentId = x.Id,
                    FullName = x.FullName,
                    Email = x.Email,
                    PhoneNumber = x.PhoneNumber,
                    BillingStatus = x.BillingAccount?.Status
                        ?? BillingStatus.PaymentDue,
                    MonthlyFee = x.BillingAccount?.MonthlyFee ?? 0,
                    NextDueDate = x.BillingAccount?.NextDueDate,
                    GraceEndsAt = x.BillingAccount?.GraceEndsAt,
                    AutoPayEnabled = x.BillingAccount?.AutoPayEnabled ?? false
                })
                .ToList();

            result.Add(new AdminBatchBillingDto
            {
                BatchId = batch.Id,
                BatchName = batch.Name,
                TrackName = batch.Track.Name,
                TotalStudents = batchStudents.Count,
                PaidStudentCount = batchStudents.Count - unpaidStudents.Count,
                UnpaidStudentCount = unpaidStudents.Count,
                PendingAmount = unpaidStudents.Sum(x => x.MonthlyFee),
                UnpaidStudents = unpaidStudents
            });
        }

        return result;
    }

    /// <summary>
    /// Retrieves a batch timetable in Monday-first weekly order.
    /// </summary>
    public async Task<List<AdminBatchTimetableEntryDto>> GetBatchTimetableAsync(
        Guid batchId)
    {
        var entries = await _context.BatchTimetableEntries
            .Where(x => x.BatchId == batchId)
            .Select(x => new AdminBatchTimetableEntryDto
            {
                Id = x.Id,
                BatchId = x.BatchId,
                BatchName = x.Batch.Name,
                DayOfWeek = x.DayOfWeek,
                StartTime = x.StartTime,
                EndTime = x.EndTime,
                Title = x.Title,
                ActivityType = x.ActivityType,
                Format = x.Format,
                Purpose = x.Purpose,
                Location = x.Location,
                MeetingLink = x.MeetingLink
            })
            .ToListAsync();

        return entries
            .OrderBy(x => ((int)x.DayOfWeek + 6) % 7)
            .ThenBy(x => x.StartTime)
            .ToList();
    }

    /// <summary>
    /// Creates a validated timetable entry for one batch.
    /// </summary>
    public Task<BatchTimetableMutationResultDto> CreateBatchTimetableEntryAsync(
        Guid batchId,
        SaveAdminBatchTimetableEntryDto dto)
    {
        return SaveBatchTimetableEntryAsync(batchId, null, dto);
    }

    /// <summary>
    /// Updates an existing timetable entry owned by one batch.
    /// </summary>
    public async Task<BatchTimetableMutationResultDto> UpdateBatchTimetableEntryAsync(
        Guid batchId,
        Guid entryId,
        SaveAdminBatchTimetableEntryDto dto)
    {
        var entry = await _context.BatchTimetableEntries
            .FirstOrDefaultAsync(x => x.Id == entryId && x.BatchId == batchId);

        if (entry == null)
        {
            return new BatchTimetableMutationResultDto
            {
                Error = "Timetable entry was not found for this batch."
            };
        }

        return await SaveBatchTimetableEntryAsync(batchId, entry, dto);
    }

    /// <summary>
    /// Deletes an existing timetable entry owned by one batch.
    /// </summary>
    public async Task<bool> DeleteBatchTimetableEntryAsync(
        Guid batchId,
        Guid entryId)
    {
        var entry = await _context.BatchTimetableEntries
            .FirstOrDefaultAsync(x => x.Id == entryId && x.BatchId == batchId);

        if (entry == null)
        {
            return false;
        }

        _context.BatchTimetableEntries.Remove(entry);
        await _context.SaveChangesAsync();
        return true;
    }

    /// <summary>
    /// Retrieves administrator notifications with newest items first.
    /// </summary>
    public async Task<List<AdminNotificationDto>> GetNotificationsAsync(
        bool unreadOnly)
    {
        var query = _context.AdminNotifications.AsQueryable();

        if (unreadOnly)
        {
            query = query.Where(x => !x.IsRead);
        }

        return await query
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new AdminNotificationDto
            {
                Id = x.Id,
                Title = x.Title,
                Message = x.Message,
                Type = x.Type,
                RelatedBatchId = x.RelatedBatchId,
                RelatedBatchName = x.RelatedBatch == null
                    ? string.Empty
                    : x.RelatedBatch.Name,
                IsRead = x.IsRead,
                CreatedAt = x.CreatedAt,
                ReadAt = x.ReadAt
            })
            .ToListAsync();
    }

    /// <summary>
    /// Marks one administrator notification as read.
    /// </summary>
    public async Task<bool> MarkNotificationReadAsync(Guid notificationId)
    {
        var notification = await _context.AdminNotifications
            .FirstOrDefaultAsync(x => x.Id == notificationId);

        if (notification == null)
        {
            return false;
        }

        notification.IsRead = true;
        notification.ReadAt ??= DateTime.UtcNow;
        notification.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return true;
    }

    /// <summary>
    /// Marks all unread administrator notifications as read.
    /// </summary>
    public async Task<int> MarkAllNotificationsReadAsync()
    {
        var notifications = await _context.AdminNotifications
            .Where(x => !x.IsRead)
            .ToListAsync();
        var now = DateTime.UtcNow;

        foreach (var notification in notifications)
        {
            notification.IsRead = true;
            notification.ReadAt = now;
            notification.UpdatedAt = now;
        }

        await _context.SaveChangesAsync();
        return notifications.Count;
    }

    /// <summary>
    /// Validates and persists a timetable entry without duplicating create/update rules.
    /// </summary>
    private async Task<BatchTimetableMutationResultDto> SaveBatchTimetableEntryAsync(
        Guid batchId,
        BatchTimetableEntry? entry,
        SaveAdminBatchTimetableEntryDto dto)
    {
        if (!Enum.IsDefined(typeof(DayOfWeek), dto.DayOfWeek) ||
            !Enum.IsDefined(dto.ActivityType) ||
            string.IsNullOrWhiteSpace(dto.Title) ||
            dto.StartTime >= dto.EndTime)
        {
            return new BatchTimetableMutationResultDto
            {
                Error = "Day, title, and a valid start/end time are required."
            };
        }

        var batch = await _context.Batches.FirstOrDefaultAsync(x => x.Id == batchId);
        if (batch == null)
        {
            return new BatchTimetableMutationResultDto
            {
                Error = "Batch was not found."
            };
        }

        var entryId = entry?.Id ?? Guid.Empty;
        var overlaps = await _context.BatchTimetableEntries.AnyAsync(x =>
            x.BatchId == batchId &&
            x.DayOfWeek == dto.DayOfWeek &&
            x.Id != entryId &&
            x.StartTime < dto.EndTime &&
            dto.StartTime < x.EndTime);

        if (overlaps)
        {
            return new BatchTimetableMutationResultDto
            {
                Error = "This time overlaps another timetable entry for the batch."
            };
        }

        entry ??= new BatchTimetableEntry { BatchId = batchId };
        entry.DayOfWeek = dto.DayOfWeek;
        entry.StartTime = dto.StartTime;
        entry.EndTime = dto.EndTime;
        entry.Title = dto.Title.Trim();
        entry.ActivityType = dto.ActivityType;
        entry.Format = dto.Format.Trim();
        entry.Purpose = dto.Purpose.Trim();
        entry.Location = dto.Location.Trim();
        entry.MeetingLink = dto.MeetingLink.Trim();
        entry.UpdatedAt = DateTime.UtcNow;

        if (_context.Entry(entry).State == EntityState.Detached)
        {
            _context.BatchTimetableEntries.Add(entry);
        }

        await _context.SaveChangesAsync();
        return new BatchTimetableMutationResultDto
        {
            Entry = MapTimetableEntry(entry, batch.Name)
        };
    }

    /// <summary>
    /// Maps a timetable entity to the admin response contract.
    /// </summary>
    private static AdminBatchTimetableEntryDto MapTimetableEntry(
        BatchTimetableEntry entry,
        string batchName)
    {
        return new AdminBatchTimetableEntryDto
        {
            Id = entry.Id,
            BatchId = entry.BatchId,
            BatchName = batchName,
            DayOfWeek = entry.DayOfWeek,
            StartTime = entry.StartTime,
            EndTime = entry.EndTime,
            Title = entry.Title,
            ActivityType = entry.ActivityType,
            Format = entry.Format,
            Purpose = entry.Purpose,
            Location = entry.Location,
            MeetingLink = entry.MeetingLink
        };
    }

    /// <summary>
    /// Sets product access status for AdminPortalService.
    /// </summary>
    private async Task SetProductAccessStatusAsync(
        Guid userId,
        string productCode,
        bool isActive)
    {
        var access = await _axiCoreContext.UserProductAccess
            .FirstOrDefaultAsync(x =>
                x.UserId == userId &&
                x.ProductCode == productCode);

        var status = isActive
            ? AxiCoreProductAccessStatuses.Active
            : AxiCoreProductAccessStatuses.Inactive;

        if (access == null)
        {
            _axiCoreContext.UserProductAccess.Add(new AxiCoreProductAccess
            {
                UserId = userId,
                ProductCode = productCode,
                Status = status,
                GrantedAt = DateTime.UtcNow
            });
            return;
        }

        access.Status = status;
        access.ExpiresAt = null;

        if (isActive)
        {
            access.GrantedAt = DateTime.UtcNow;
        }
    }

    /// <summary>
    /// Ensures student batch for AdminPortalService.
    /// </summary>
    private async Task EnsureStudentBatchAsync(Student student)
    {
        if (student.BatchId.HasValue)
        {
            return;
        }

        var track = student.Track ??
            await _context.Tracks.FirstAsync(x => x.Id == student.TrackId);

        var batch = await _context.Batches
            .Where(x =>
                x.TrackId == track.Id &&
                x.IsActive &&
                x.CurrentStrength < x.Capacity)
            .OrderBy(x => x.BatchNumber)
            .FirstOrDefaultAsync();

        if (batch == null)
        {
            var nextBatchNumber = await GetNextBatchNumberAsync(track.Id);

            batch = new Batch
            {
                Id = Guid.NewGuid(),
                TrackId = track.Id,
                BatchNumber = nextBatchNumber,
                Name = $"{track.BatchPrefix}{nextBatchNumber}",
                Level = track.Level,
                Capacity = 15,
                CurrentStrength = 1,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.Batches.Add(batch);
            _context.AdminNotifications.Add(new AdminNotification
            {
                Title = "Automatic batch created",
                Message = $"{batch.Name} was created automatically for {track.Name} while activating student access because no active batch had capacity. Assign mentors and publish its timetable.",
                Type = "BatchCreated",
                RelatedBatch = batch
            });

        }
        else
        {
            batch.CurrentStrength++;
        }

        student.BatchId = batch.Id;
    }

    /// <summary>
    /// Retrieves next batch number for AdminPortalService.
    /// </summary>
    private async Task<int> GetNextBatchNumberAsync(int trackId)
    {
        return (await _context.Batches
            .Where(x => x.TrackId == trackId)
            .MaxAsync(x => (int?)x.BatchNumber) ?? 0) + 1;
    }

    /// <summary>
    /// Ensures student track modules for AdminPortalService.
    /// </summary>
    private async Task EnsureStudentTrackModulesAsync(Student student)
    {
        var moduleIds = await _context.TrackModules
            .Where(x => x.TrackId == student.TrackId)
            .OrderBy(x => x.Order)
            .Select(x => x.ModuleId)
            .ToListAsync();

        var existingModules = await _context.StudentModules
            .Where(x => x.StudentId == student.Id)
            .ToListAsync();

        for (var index = 0; index < moduleIds.Count; index++)
        {
            var moduleId = moduleIds[index];
            var existing = existingModules.FirstOrDefault(x => x.ModuleId == moduleId);
            var shouldUnlock = index == 0;

            if (existing == null)
            {
                _context.StudentModules.Add(new StudentModule
                {
                    Id = Guid.NewGuid(),
                    StudentId = student.Id,
                    ModuleId = moduleId,
                    IsUnlocked = shouldUnlock,
                    IsCompleted = false,
                    ExamPassed = false,
                    ExamAttempts = 0,
                    ProgressPercentage = 0,
                    Status = shouldUnlock
                        ? ModuleStatus.Active
                        : ModuleStatus.Locked,
                    AssignedAt = DateTime.UtcNow
                });

                await EnsureLessonProgressForStudentModuleAsync(
                    student.Id,
                    moduleId);
                continue;
            }

            if (shouldUnlock && !existing.IsCompleted)
            {
                existing.IsUnlocked = true;
                existing.Status = ModuleStatus.Active;
                existing.AssignedAt = DateTime.UtcNow;
            }

            await EnsureLessonProgressForStudentModuleAsync(
                student.Id,
                moduleId);
        }
    }

    /// <summary>
    /// Performs the lock student training modules operation for AdminPortalService.
    /// </summary>
    private async Task LockStudentTrainingModulesAsync(Guid studentId)
    {
        var modules = await _context.StudentModules
            .Where(x => x.StudentId == studentId)
            .ToListAsync();

        foreach (var module in modules.Where(x => !x.IsCompleted))
        {
            module.IsUnlocked = false;
            module.Status = ModuleStatus.Locked;
        }
    }

    /// <summary>
    /// Ensures lesson progress for student module for AdminPortalService.
    /// </summary>
    private async Task EnsureLessonProgressForStudentModuleAsync(
        Guid studentId,
        int moduleId)
    {
        var lessonIds = await _context.Lessons
            .Where(x => x.ModuleId == moduleId)
            .Select(x => x.Id)
            .ToListAsync();

        if (lessonIds.Count == 0)
        {
            return;
        }

        var existingLessonIds = await _context.StudentLessonProgresses
            .Where(x =>
                x.StudentId == studentId &&
                lessonIds.Contains(x.LessonId))
            .Select(x => x.LessonId)
            .ToListAsync();

        foreach (var lessonId in lessonIds.Except(existingLessonIds))
        {
            _context.StudentLessonProgresses.Add(new StudentLessonProgress
            {
                Id = Guid.NewGuid(),
                StudentId = studentId,
                LessonId = lessonId,
                Status = LessonStatus.Pending,
                IsCompleted = false,
                CreatedAt = DateTime.UtcNow
            });
        }
    }

    /// <summary>
    /// Retrieves product access status for AdminPortalService.
    /// </summary>
    private static string GetProductAccessStatus(
        IReadOnlyCollection<AxiCoreProductAccess> accessRows,
        Guid userId,
        string productCode)
    {
        return accessRows.FirstOrDefault(x =>
                x.UserId == userId &&
                x.ProductCode == productCode)
            ?.Status ?? AxiCoreProductAccessStatuses.Inactive;
    }

    /// <summary>
    /// Maps user for AdminPortalService.
    /// </summary>
    private static AdminUserDto MapUser(
        AxiCoreUser user,
        string roleName)
    {
        return new AdminUserDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            RoleId = LegacyRoleIdFromName(roleName),
            Role = roleName,
            IsActive = user.IsActive
        };
    }

    /// <summary>
    /// Maps batch for AdminPortalService.
    /// </summary>
    private static AdminBatchDto MapBatch(
        Batch batch,
        IReadOnlyDictionary<Guid, string> userNames)
    {
        return new AdminBatchDto
        {
            Id = batch.Id,
            Name = batch.Name,
            BatchNumber = batch.BatchNumber,
            TrackId = batch.TrackId,
            TrackName = batch.Track.Name,
            Level = batch.Level,
            Capacity = batch.Capacity,
            CurrentStrength = batch.CurrentStrength,
            IsActive = batch.IsActive,
            MentorId = batch.MentorId,
            MentorName = batch.MentorId.HasValue &&
                userNames.TryGetValue(batch.MentorId.Value, out var mentorName)
                    ? mentorName
                    : "Not Assigned",
            AssistantMentorId = batch.AssistantMentorId,
            AssistantMentorName = batch.AssistantMentorId.HasValue &&
                userNames.TryGetValue(batch.AssistantMentorId.Value, out var assistantName)
                    ? assistantName
                    : "Not Assigned"
        };
    }

    /// <summary>
    /// Performs the user has role operation for AdminPortalService.
    /// </summary>
    private async Task<bool> UserHasRoleAsync(Guid userId, string roleName)
    {
        return await _axiCoreContext.Users
            .Where(x => x.Id == userId && x.IsActive)
            .Join(
                _axiCoreContext.UserRoles,
                user => user.Id,
                userRole => userRole.UserId,
                (user, userRole) => userRole)
            .Join(
                _axiCoreContext.Roles,
                userRole => userRole.RoleId,
                role => role.Id,
                (userRole, role) => role.Name)
            .AnyAsync(x =>
                x == roleName);
    }

    /// <summary>
    /// Performs the count users in roles operation for AdminPortalService.
    /// </summary>
    private async Task<int> CountUsersInRolesAsync(params string[] roleNames)
    {
        return await _axiCoreContext.Users
            .Where(x => x.IsActive)
            .Join(
                _axiCoreContext.UserRoles,
                user => user.Id,
                userRole => userRole.UserId,
                (user, userRole) => userRole)
            .Join(
                _axiCoreContext.Roles,
                userRole => userRole.RoleId,
                role => role.Id,
                (userRole, role) => role.Name)
            .CountAsync(roleName => roleNames.Contains(roleName));
    }

    /// <summary>
    /// Retrieves user role names for AdminPortalService.
    /// </summary>
    private async Task<Dictionary<Guid, List<string>>> GetUserRoleNamesAsync(
        IEnumerable<Guid> userIds)
    {
        var idSet = userIds.ToHashSet();

        return await _axiCoreContext.UserRoles
            .Include(x => x.Role)
            .Where(x => idSet.Contains(x.UserId))
            .GroupBy(x => x.UserId)
            .ToDictionaryAsync(
                x => x.Key,
                x => x.Select(role => role.Role.Name).ToList());
    }

    /// <summary>
    /// Retrieves user names for AdminPortalService.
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
    /// Ensures known roles for AdminPortalService.
    /// </summary>
    private async Task EnsureKnownRolesAsync()
    {
        foreach (var role in AxiPlusRoles)
        {
            await EnsureRoleAsync(role.Name, role.Id);
        }

        await _axiCoreContext.SaveChangesAsync();
    }

    /// <summary>
    /// Ensures role for AdminPortalService.
    /// </summary>
    private async Task<AxiCoreRole> EnsureRoleAsync(
        string roleName,
        int? axiPlusLegacyId = null)
    {
        var role = await _axiCoreContext.Roles
            .FirstOrDefaultAsync(x => x.Name == roleName);

        if (role != null)
        {
            if (axiPlusLegacyId.HasValue)
            {
                role.AxiPlusLegacyId = axiPlusLegacyId;
            }

            return role;
        }

        role = new AxiCoreRole
        {
            Name = roleName,
            AxiPlusLegacyId = axiPlusLegacyId
        };
        _axiCoreContext.Roles.Add(role);
        return role;
    }

    /// <summary>
    /// Retrieves primary role name for AdminPortalService.
    /// </summary>
    private static string GetPrimaryRoleName(
        IReadOnlyDictionary<Guid, List<string>> roles,
        Guid userId)
    {
        if (!roles.TryGetValue(userId, out var roleNames))
        {
            return string.Empty;
        }

        return AxiPlusRoles
            .Select(x => x.Name)
            .FirstOrDefault(roleNames.Contains) ??
            roleNames.FirstOrDefault() ??
            string.Empty;
    }

    /// <summary>
    /// Performs the role name from legacy id operation for AdminPortalService.
    /// </summary>
    private static string RoleNameFromLegacyId(int roleId) =>
        AxiPlusRoles.FirstOrDefault(x => x.Id == roleId).Name ??
        "Student";

    /// <summary>
    /// Performs the legacy role id from name operation for AdminPortalService.
    /// </summary>
    private static int LegacyRoleIdFromName(string roleName) =>
        AxiPlusRoles.FirstOrDefault(x => x.Name == roleName).Id;

    private static readonly (int Id, string Name)[] AxiPlusRoles =
    {
        (1, "SuperAdmin"),
        (2, "Admin"),
        (3, "MainMentor"),
        (4, "AssistantMentor"),
        (5, "Student"),
        (6, "CollegeCoordinator"),
        (7, "Guardian")
    };

    /// <summary>
    /// Retrieves attendance percentage for AdminPortalService.
    /// </summary>
    private async Task<decimal> GetAttendancePercentageAsync(Guid studentId)
    {
        var records = await _context.Attendances
            .Where(x => x.StudentId == studentId)
            .ToListAsync();

        if (records.Count == 0)
        {
            return 0;
        }

        var attended = records.Count(x =>
            x.Status == AttendanceStatus.Present ||
            x.Status == AttendanceStatus.Late);

        return Math.Round(attended * 100m / records.Count, 2);
    }

    /// <summary>
    /// Determines whether is unpaid billing status for AdminPortalService.
    /// </summary>
    private static bool IsUnpaidBillingStatus(BillingStatus? status)
    {
        return status is null ||
            status == BillingStatus.PaymentDue ||
            status == BillingStatus.GracePeriod ||
            status == BillingStatus.Locked;
    }
}
