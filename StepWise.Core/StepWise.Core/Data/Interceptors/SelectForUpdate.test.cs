using Npgsql;
using Xunit;

namespace StepWise.Data.Interceptors;

public class SelectForUpdateTests {
    [Theory]
    [InlineData("ForUpdate", "\n", " FOR UPDATE")]
    [InlineData("ForUpdate", "\r\n", " FOR UPDATE")]
    [InlineData("ForUpdateSkipLocked", "\n", " FOR UPDATE SKIP LOCKED")]
    [InlineData("ForUpdateSkipLocked", "\r\n", " FOR UPDATE SKIP LOCKED")]
    public void ReaderExecuting_TaggedQuery_AppliesOneLockClauseAcrossLineEndings(string tag, string newline, string clause) {
        var sql = $"-- {tag}{newline}SELECT id FROM jobs";
        using var command = new NpgsqlCommand(sql);

        new SelectForUpdateCommandInterceptor().ReaderExecuting(command, null!, default);

        Assert.Equal(sql + clause, command.CommandText);
    }
}
