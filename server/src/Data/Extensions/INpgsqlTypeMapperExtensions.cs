using Npgsql.TypeMapping;
using StepWise.Orchestration;

namespace StepWise.Server.Data.Extensions;


public static class INpgsqlTypeMapperExtensions {
    public static INpgsqlTypeMapper MapStepWiseEnums(this INpgsqlTypeMapper mapper) {
        mapper
            .MapEnum<PromptType>()
            .MapEnum<ExecutionStatus>()
            .MapEnum<StepStatus>()
            .MapEnum<StepType>();
        return mapper;
    }
}