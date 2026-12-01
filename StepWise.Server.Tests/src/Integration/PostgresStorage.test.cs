extern alias AppHost;

using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using AppHostProgram = AppHost::Program;

namespace StepWise.Server.Tests;

public class PostgresStorageTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AppHost_PostgresStorage_UsesPostgres18Layout(bool randomizePorts)
    {
        await using var builder = await DistributedApplicationTestingBuilder.CreateAsync<AppHostProgram>(
            [
                $"DcpPublisher:RandomizePorts={randomizePorts}",
                "Parameters:pgusername=postgres",
                "Parameters:pgpassword=storage-test-password",
            ]);

        var postgres = Assert.Single(builder.Resources.OfType<PostgresServerResource>());
        var mounts = postgres.Annotations.OfType<ContainerMountAnnotation>().ToArray();

        if (randomizePorts)
        {
            Assert.Empty(mounts);
            return;
        }

        var mount = Assert.Single(mounts);
        Assert.Equal("/var/lib/postgresql", mount.Target);
        Assert.Equal(ContainerMountType.Volume, mount.Type);
        Assert.Equal(VolumeNameGenerator.Generate(builder.CreateResourceBuilder(postgres), "data"), mount.Source);
        Assert.False(mount.IsReadOnly);
    }
}
