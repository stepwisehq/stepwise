using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;
using StepWise.Orchestration;

namespace StepWise.Server.Data.Extensions;

public static class NpgsqlDbContextOptionsBuilderExtensions {
    public static NpgsqlDbContextOptionsBuilder MapStepWiseEnums(this NpgsqlDbContextOptionsBuilder options) =>
        options
            .MapEnum<InputType>()
            .MapEnum<RunStatus>()
            .MapEnum<StepStatus>()
            .MapEnum<StepType>();
}