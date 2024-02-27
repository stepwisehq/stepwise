using System.ComponentModel.DataAnnotations;
using System.Text.Json.Nodes;
using DotNext.Collections.Generic;
using StepWise.Data.Models;
using StepWise.Json.Extensions;
using StepWise.Orchestration;
using StepWise.Orchestration.Dto;

namespace StepWise.Dto;

public record ExecutionAttachmentDto : AttachmentDto {
    [Required]public required Guid
    ExecutionId { get; init; }
    [Required]public required Guid?
    StepId { get; init; }

    public static ExecutionAttachmentDto FromEntity(ExecutionAttachment att, string downloadUrl) {
        return new ExecutionAttachmentDto {
            Id = att.Id,
            OrgId = att.OrgId,
            ExecutionId = att.ExecutionId,
            StepId = att.StepId,
            authorId = att.AuthorId,
            CreatedAt = att.CreatedAt,
            UpdatedAt = att.UpdatedAt,
            File = new FileInfoDto() {
                Id = att.FileId,
                MediaType = att.File.MediaType,
                Name = att.File.Name,
                Size = att.File.Size,
                Url = downloadUrl
            }
        };
    }
}

public record ExecutionReportDto {
    public required Guid Id { get; init; }
    public required ExecutionStatus Status { get; init; }
    public DateTime? StartedAt { get; init; }
    public DateTime? FinishedAt { get; init; }
    public double? Duration;
    public List<StepReportDto> Steps { get; init; } = [];
}

public record StepReportDto {
    public required string Key { get; init; }
    public required StepStatus Status { get; init; }
    public DateTime? StartedAt { get; init; }
    public DateTime? FinishedAt { get; init; }
    public double? Duration { get; init; }
}

public record StepActivityDto : ExecutionStepDto {
    [Required] public required Guid RunbookExecutionId { get; init; }
    [Required] public required string RunbookName { get; init; }
}

public static partial class ExecutionExtensions {
    public static ExecutionReportDto ToReport(this Execution e) {
        var steps = e.Steps.Select(s => s.ToReport()).ToList();
        var report = new ExecutionReportDto {
            Id = e.Id,
            Status = e.Status,
            StartedAt = e.StartedAt,
            FinishedAt = e.FinishedAt,
            Duration = e.Duration?.TotalMilliseconds,
            Steps = steps
        };
        return report;
    }

    public static StepReportDto ToReport(this Step s) {
        var report = new StepReportDto {
            Key = s.Key,
            Status = s.Status,
            StartedAt = s.StartedAt,
            FinishedAt = s.FinishedAt,
            Duration = s.Duration?.TotalMilliseconds,
        };
        return report;
    }
}

public static class EntityDtoExtensions {
    public static WorkflowDto ToDto(this WorkflowRevision entity) {
        return new WorkflowDto {
            Ref = new() {
                Id = entity.WorkflowId,
                Revision = entity.Revision
            },
            OrgId = entity.OrgId,
            Name = entity.Name!,
            Definition = entity.Definition.ToJson()
        };
    }

    public static ExecutionDto ToDto(this Execution execution) {
        var dto = new ExecutionDto {
            Id = execution.Id,
            OrgId = execution.OrgId,
            Status = execution.Status,
            Workflow = new WorkflowRef { Id = execution.Workflow.WorkflowId, Revision = execution.Workflow.Revision },
            CurrentStep = execution.CurrentStep?.Name,
            Author = execution.Author!.ToAuthorDto(),
            CreatedAt = execution.CreatedAt,
            StartedAt = execution.StartedAt,
            FinishedAt = execution.FinishedAt
        };

        execution.Steps.ForEach(e => {
            var output = execution.Data.Find(d => d.OutputStepId == e.Id);
            dto.Steps[e.Key] = e.ToDto(output?.Data.ToJsonNode());
        });

        return dto;
    }

    public static ExecutionStepDto ToDto(this Step step, JsonNode? output) {
        var dto = new ExecutionStepDto {
            Id = step.Id,
            Key = step.Key,
            Name = step.Name,
            Type = step.Type,
            OrgId = step.OrgId,
            Status = step.Status,
            Error = step.Error,
            ErrorCause = step.ErrorCause,
            End = step.IsTerminal,
            StartedAt = step.StartedAt,
            FinishedAt = step.FinishedAt,
            Output = output
        };

        if (step is InputStep input) {
            dto.SubmittedAt = input.SubmittedAt;
            dto.Submitter = input.Submitter?.ToAuthorDto();
            dto.Review = new() {
                Approved = input.Approved,
                ReviewedAt = input.ReviewedAt,
                Reviewer = input.Reviewer?.ToAuthorDto()
            };
        }

        step.Inputs.ForEach(p => {
            dto.Inputs[p.Key] = p.ToDto();
        });

        return dto;
    }

    public static ExecutionInputDto ToDto(this Input entity) {
        var dto = new ExecutionInputDto {
            Id = entity.Id,
            Key = entity.Key,
            Name = entity.Name,
            Type = entity.Type,
            IsSatisfied = entity.IsSatisfied,
        };

        return dto;
    }

    public static StepActivityDto ToStepActivityDto(this Step step, Guid runbookExecutionId, string runbookName) {
        var dto = new StepActivityDto {
            RunbookName = runbookName,
            RunbookExecutionId = runbookExecutionId,
            Id = step.Id,
            Key = step.Key,
            Name = step.Name,
            Type = step.Type,
            OrgId = step.OrgId,
            Status = step.Status,
            End = step.IsTerminal,
            StartedAt = step.StartedAt,
            FinishedAt = step.FinishedAt
        };

        step.Inputs.ForEach(p => {
            dto.Inputs[p.Key] = p.ToDto();
        });

        return dto;
    }

    public static Response ToResponses(this BulkResponseCreateDto dto, Guid authorId) {
        var response = new Response(authorId, dto.Step, new());
        return response;
    }

    public static Review ToReview(this ReviewCreateDto dto, Guid authorId) {
        return new() {
            AuthorId = authorId,
            StepKey = dto.StepKey,
            Decision = dto.Decision
        };
    }
}
