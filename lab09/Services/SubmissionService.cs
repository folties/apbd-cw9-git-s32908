using lab09.Data;
using lab09.DTOs;
using lab09.Models;
using Microsoft.EntityFrameworkCore;

namespace lab09.Services;

public class SubmissionService
{
    private readonly UniversityTasksDbContext _context;

    public SubmissionService(UniversityTasksDbContext context)
    {
        _context = context;
    }

    public async Task<(bool Success, string? Error, int StatusCode, SubmissionDto? Data)> CreateSubmissionAsync(CreateSubmissionDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.RepositoryUrl))
            return (false, "Repository URL cannot be blank.", 400, null);

        if (!dto.RepositoryUrl.StartsWith("https://"))
            return (false, "Repository URL must start with https://.", 400, null);

        var student = await _context.Students
            .FirstOrDefaultAsync(s => s.StudentId == dto.StudentId);

        if (student == null)
            return (false, "Student not found.", 404, null);

        if (!student.IsActive)
            return (false, "Student is not active.", 400, null);

        var assignment = await _context.Assignments
            .Include(a => a.Course)
            .FirstOrDefaultAsync(a => a.AssignmentId == dto.AssignmentId);

        if (assignment == null)
            return (false, "Assignment not found.", 404, null);

        if (!assignment.IsPublished)
            return (false, "Assignment is not published.", 400, null);

        var isEnrolled = await _context.Enrollments.AnyAsync(e =>
            e.StudentId == dto.StudentId &&
            e.CourseId == assignment.CourseId &&
            (e.Status == "Active" || e.Status == "Completed"));

        if (!isEnrolled)
            return (false, "Student is not enrolled in this course.", 400, null);

        var alreadySubmitted = await _context.Submissions.AnyAsync(s =>
            s.StudentId == dto.StudentId &&
            s.AssignmentId == dto.AssignmentId);

        if (alreadySubmitted)
            return (false, "Student already submitted this assignment.", 409, null);

        var now = DateTime.Now;

        var submission = new Submission
        {
            AssignmentId = dto.AssignmentId,
            StudentId = dto.StudentId,
            RepositoryUrl = dto.RepositoryUrl,
            SubmittedAt = now,
            Status = assignment.IsOverdue(now)
                ? "Late"
                : "Submitted"
        };

        _context.Submissions.Add(submission);
        await _context.SaveChangesAsync();

        var result = await _context.Submissions
            .AsNoTracking()
            .Where(s => s.SubmissionId == submission.SubmissionId)
            .Select(s => new SubmissionDto
            {
                SubmissionId = s.SubmissionId,
                Student = s.Student.FirstName + " " + s.Student.LastName,
                Assignment = s.Assignment.Title,
                RepositoryUrl = s.RepositoryUrl,
                Status = s.Status,
                Score = s.Score,
                Feedback = s.Feedback
            })
            .FirstAsync();

        return (true, null, 201, result);
    }

    public async Task<(bool Success, string? Error, int StatusCode)> GradeSubmissionAsync(
        int idSubmission,
        GradeSubmissionDto dto)
    {
        if (dto.Score < 0)
            return (false, "Score cannot be lower than 0.", 400);

        var submission = await _context.Submissions
            .Include(s => s.Assignment)
            .FirstOrDefaultAsync(s => s.SubmissionId == idSubmission);

        if (submission == null)
            return (false, "Submission not found.", 404);

        if (dto.Score > submission.Assignment.MaxPoints)
            return (false, "Score cannot be higher than assignment max points.", 400);

        submission.Score = dto.Score;
        submission.Feedback = dto.Feedback;
        submission.Status = "Graded";

        await _context.SaveChangesAsync();

        return (true, null, 200);
    }

    public async Task<(bool Success, string? Error, int StatusCode)> DeleteSubmissionAsync(int idSubmission)
    {
        var submission = await _context.Submissions
            .FirstOrDefaultAsync(s => s.SubmissionId == idSubmission);

        if (submission == null)
            return (false, "Submission not found.", 404);

        if (submission.Status == "Graded")
            return (false, "Graded submission cannot be deleted.", 400);

        _context.Submissions.Remove(submission);
        await _context.SaveChangesAsync();

        return (true, null, 204);
    }
}