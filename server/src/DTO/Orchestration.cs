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
            authorId = att.UserId,
            CreatedAt = att.CreatedAt,
            UpdatedAt = att.UpdatedAt,
            File = new FileInfoDto() {
                Id = att.FileId,
                MediaType = att.File.MediaType,
                FileName = att.File.FileName,
                Length = att.File.Length,
                Url = downloadUrl
            }
        };
    }
}

public static class EntityDtoExtensions {
    public static WorkflowDto ToDto(this Workflow entity) {
        return new WorkflowDto {
            Id = entity.Id,
            OrgId = entity.OrgId,
            Revision = entity.Revision,
            Name = entity.Name,
            Definition = entity.Definition.ToJson()
        };
    }

    public static ExecutionDto ToDto(this Execution execution) {
        var dto = new ExecutionDto {
            Id = execution.Id,
            OrgId = execution.OrgId,
            Status = execution.Status,
            Workflow = new WorkflowRef { Id = execution.Workflow.Id, Revision = execution.Workflow.Revision },
            CurrentStep = execution.CurrentStep?.Name,
            StartedAt = execution.StartedAt,
            FinishedAt = execution.FinishedAt
        };

        execution.ExecutionSteps.ForEach(e => {
            dto.States[e.Name] = e.ToDto();
        });

        return dto;
    }

    public static ExecutionStateDto ToDto(this ExecutionStep state) {
        var dto = new ExecutionStateDto {
            Id = state.Id,
            Name = state.Name,
            OrgId = state.OrgId,
            Status = state.Status,
            StartedAt = state.StartedAt,
            FinishedAt = state.FinishedAt
        };

        state.Prompts.ForEach(p => {
            dto.Prompts[p.Name] = p.ToDto();
        });

        return dto;
    }

    public static ExecutionPromptDto ToDto(this ExecutionPrompt entity) {
        var dto = new ExecutionPromptDto {
            Id = entity.Id,
            Name = entity.Name,
            Type = entity.Type,
            IsSatisfied = entity.IsSatisfied,
            Value = entity.GetValue()
        };

        return dto;
    }
}