using Npgsql.TypeMapping;
using StepWise.KeyValueStorage;
using StepWise.Orchestration;

namespace StepWise.Server.Data.Extensions;


public static class INpgsqlTypeMapperExtensions {
    public static INpgsqlTypeMapper MapStepWiseEnums(this INpgsqlTypeMapper mapper) {
        mapper
            .MapEnum<InputType>()
            .MapEnum<RunStatus>()
            .MapEnum<StepStatus>()
            .MapEnum<StepType>()
            .MapEnum<KeyValueType>();
        return mapper;
    }
}