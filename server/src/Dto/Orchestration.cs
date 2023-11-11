using System.ComponentModel.DataAnnotations;
using StepWise.Data.Models;
using StepWise.Orchestration;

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

public static class EntityDtoExtensions {
    public static WorkflowDto ToDto(this WorkflowRevision entity) {
        return new WorkflowDto {
            Ref = new() {
                Id = entity.WorkflowId,
                Revision = entity.Revision
            },
            OrgId = entity.OrgId,
            Name = entity.Name,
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
            StartedAt = execution.StartedAt,
            FinishedAt = execution.FinishedAt
        };

        execution.Steps.ForEach(e => {
            dto.Steps[e.Key] = e.ToDto();
        });

        return dto;
    }

    public static ExecutionStepDto ToDto(this Step step) {
        var dto = new ExecutionStepDto {
            Id = step.Id,
            Key = step.Key,
            Name = step.Name,
            OrgId = step.OrgId,
            Status = step.Status,
            StartedAt = step.StartedAt,
            FinishedAt = step.FinishedAt
        };

        step.Prompts.ForEach(p => {
            dto.Prompts[p.Key] = p.ToDto();
        });

        return dto;
    }

    public static ExecutionPromptDto ToDto(this Prompt entity) {
        var dto = new ExecutionPromptDto {
            Id = entity.Id,
            Key = entity.Key,
            Name = entity.Name,
            Type = entity.Type,
            IsSatisfied = entity.IsSatisfied,
            // Value = entity.GetValue()
        };

        return dto;
    }

    public static List<Response> ToResponses(this BulkResponseCreateDto dto, Guid authorId) {
        var responses = new List<Response>();

        foreach (var prompt in dto.Prompts) {
            Response response = prompt switch {
                AckResponseDto ackResp => ackResp.ToResponse(authorId, dto.Step, prompt.Key),
                ApprovalResponseDto approval => approval.ToResponse(authorId, dto.Step, prompt.Key),
                _ => throw new Exception("Uknown type")
            };
            responses.Add(response);
        }

        return responses;
    }

    public static AckResponse ToResponse(this AckResponseDto dto, Guid authorId, string stepKey, string promptKey) {
        return new AckResponse(authorId, stepKey, promptKey);
    }

    public static ApprovalResponse ToResponse(this ApprovalResponseDto dto, Guid authorId, string stepKey, string promptKey) {
        return new ApprovalResponse(authorId, stepKey, promptKey, dto.Value!.Value);
    }
}
