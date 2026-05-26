using lab09.DTOs;
using lab09.Services;
using Microsoft.AspNetCore.Mvc;

namespace lab09.Controllers;

[ApiController]
[Route("api/submissions")]
public class SubmissionsController : ControllerBase
{
    private readonly SubmissionService _submissionService;

    public SubmissionsController(SubmissionService submissionService)
    {
        _submissionService = submissionService;
    }

    [HttpPost]
    public async Task<IActionResult> CreateSubmission(CreateSubmissionDto dto)
    {
        var result = await _submissionService.CreateSubmissionAsync(dto);

        if (!result.Success)
            return StatusCode(result.StatusCode, result.Error);

        return Created(
            $"/api/submissions/{result.Data!.SubmissionId}",
            result.Data);
    }

    [HttpPut("{idSubmission}/grade")]
    public async Task<IActionResult> GradeSubmission(
        int idSubmission,
        GradeSubmissionDto dto)
    {
        var result = await _submissionService
            .GradeSubmissionAsync(idSubmission, dto);

        if (!result.Success)
            return StatusCode(result.StatusCode, result.Error);

        return Ok("Submission graded successfully.");
    }

    [HttpDelete("{idSubmission}")]
    public async Task<IActionResult> DeleteSubmission(int idSubmission)
    {
        var result = await _submissionService
            .DeleteSubmissionAsync(idSubmission);

        if (!result.Success)
            return StatusCode(result.StatusCode, result.Error);

        return NoContent();
    }
}