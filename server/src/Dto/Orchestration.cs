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

public class CreatePromptResponseDto {
    Dictionary<string
}

public class 

public class PromptResponse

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

        execution.ExecutionSteps.ForEach(e => {
            dto.Steps[e.Name] = e.ToDto();
        });

        return dto;
    }

    public static ExecutionStepDto ToDto(this ExecutionStep step) {
        var dto = new ExecutionStepDto {
            Id = step.Id,
            Name = step.Name,
            OrgId = step.OrgId,
            Status = step.Status,
            StartedAt = step.StartedAt,
            FinishedAt = step.FinishedAt
        };

        step.Prompts.ForEach(p => {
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
